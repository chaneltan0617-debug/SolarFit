using SolarFit.Models;

namespace SolarFit.Services
{
    public interface IFinancialService
    {
        decimal EquipmentCost(FinancialRequest request);
        FinancialOutcome Project(FinancialRequest request);
        string? BatteryNotJustifiedReason(SetupSummary setup, int? gridTiedPaybackYear, bool hasGridConnection, int systemLifeYears);
        Recommendation Recommend(bool hasGridConnection, BrownoutFrequency? brownouts, IReadOnlyList<SetupSummary> setups);
    }

    // Cost, savings, and payback formulas. Like SizingService it never touches the database,
    // so every formula is unit-tested against hand calculations (see SolarFit.Tests).
    public class FinancialService : IFinancialService
    {
        // Calendar and unit facts, not engineering assumptions.
        private const double DaysPerYear = 365;
        private const double WattsPerKilowatt = 1000;
        private const double Percent = 100;

        private static double Watts(ApplianceEntry e) => e.Watts ?? 0;
        private static double Hours(ApplianceEntry e) => e.HoursPerDay ?? 0;
        private static double EnergyWh(IEnumerable<ApplianceEntry> a) => a.Sum(e => Watts(e) * e.Quantity * Hours(e));

        // ---------- Energy ----------

        // AnnualGenerationKwh = ArrayWp/1000 × PeakSunHours × 365 × PerformanceRatio
        // (using the installed array: the panels actually bought).
        public double AnnualGenerationKwh(double arrayWp, FinancialParameters p)
        {
            return arrayWp / WattsPerKilowatt * p.PeakSunHours * DaysPerYear * p.PerformanceRatio;
        }

        // Wh per day used while the sun is up: daytime appliances, plus ContinuousDaytimeShare
        // of the "day and night" ones.
        public double DaytimeEnergyWh(IEnumerable<ApplianceEntry> appliances, FinancialParameters p)
        {
            var list = appliances.ToList();
            return EnergyWh(list.Where(e => e.UsagePeriod == UsagePeriod.Daytime))
                + EnergyWh(list.Where(e => e.UsagePeriod == UsagePeriod.Continuous)) * p.ContinuousDaytimeShare;
        }

        public double DailyEnergyWh(IEnumerable<ApplianceEntry> appliances) => EnergyWh(appliances);

        // Wh per day -> kWh per year.
        public double AnnualKwh(double whPerDay) => whPerDay * DaysPerYear / WattsPerKilowatt;

        // How much a hybrid battery can hand back each day: its usable share, after losses.
        public double BatteryUsableKwhPerDay(double installedBatteryWh, double depthOfDischarge, FinancialParameters p)
        {
            return installedBatteryWh / WattsPerKilowatt * depthOfDischarge * p.BatteryEfficiency * p.InverterEfficiency;
        }

        // Splits a year's generation into energy used at home and energy exported:
        // - Grid-tied: solar used at home is capped at the daytime load; the rest is exported.
        // - Hybrid: as grid-tied, plus what the battery stores from the surplus for the night
        //   (limited by the night load and the battery's daily capacity, after losses).
        // - Off-grid: everything up to the whole load is used at home; nothing is exported.
        public EnergySplit Split(ConfigurationType configuration, double generationKwh, double daytimeLoadKwh,
            double nightLoadKwh, double batteryUsableKwhPerDay, FinancialParameters p)
        {
            if (configuration == ConfigurationType.OffGrid)
            {
                return new EnergySplit(Math.Min(generationKwh, daytimeLoadKwh + nightLoadKwh), 0);
            }

            var direct = Math.Min(generationKwh, daytimeLoadKwh);
            var surplus = generationKwh - direct;
            if (configuration == ConfigurationType.GridTied)
            {
                return new EnergySplit(direct, surplus);
            }

            var efficiency = p.BatteryEfficiency * p.InverterEfficiency;
            var shifted = Math.Min(Math.Min(surplus * efficiency, nightLoadKwh), batteryUsableKwhPerDay * DaysPerYear);
            var intoBattery = efficiency > 0 ? shifted / efficiency : 0;
            return new EnergySplit(direct + shifted, Math.Max(0, surplus - intoBattery));
        }

        // AnnualSavings = SelfConsumedKwh × RetailRate + ExportedKwh × ExportCreditRate
        public decimal AnnualSavings(EnergySplit split, decimal retailRate, decimal exportCredit)
        {
            return (decimal)split.SelfConsumedKwh * retailRate + (decimal)split.ExportedKwh * exportCredit;
        }

        // ---------- Year-by-year changes ----------

        // Panels lose AnnualDegradation % of output each year after the first.
        public double GenerationInYear(double firstYearKwh, int year, FinancialParameters p)
        {
            return firstYearKwh * Math.Pow(1 - p.AnnualDegradationPercent / Percent, year - 1);
        }

        // Rates (retail and export credit) rise RateEscalation % each year after the first.
        public decimal RateInYear(decimal firstYearRate, int year, FinancialParameters p)
        {
            return firstYearRate * (decimal)Math.Pow(1 + p.RateEscalationPercent / Percent, year - 1);
        }

        // ---------- Costs ----------

        public decimal EquipmentCost(FinancialRequest r)
        {
            return (r.Panel?.UnitPrice ?? 0) * r.PanelCount
                + (r.Battery?.UnitPrice ?? 0) * r.BatteryCount
                + (r.Inverter?.UnitPrice ?? 0);
        }

        public decimal InstallationCost(decimal equipmentCost, FinancialParameters p)
        {
            return equipmentCost * (decimal)(p.InstallationCostPercent / Percent);
        }

        // MaintenancePercent of the initial total cost, every year.
        public decimal MaintenanceCost(decimal totalCost, FinancialParameters p)
        {
            return totalCost * (decimal)(p.MaintenancePercent / Percent);
        }

        // A part with a 10-year life is replaced at the start of years 11, 21, ...
        public bool IsReplacementYear(int year, int expectedLifeYears)
        {
            return expectedLifeYears > 0 && year > expectedLifeYears && (year - 1) % expectedLifeYears == 0;
        }

        // Replacements due this year, at today's catalog price.
        public decimal ReplacementCost(int year, FinancialRequest r)
        {
            decimal cost = 0;
            if (r.Panel != null && IsReplacementYear(year, r.Panel.ExpectedLifeYears))
            {
                cost += r.Panel.UnitPrice * r.PanelCount;
            }
            if (r.Battery != null && IsReplacementYear(year, r.Battery.ExpectedLifeYears))
            {
                cost += r.Battery.UnitPrice * r.BatteryCount;
            }
            if (r.Inverter != null && IsReplacementYear(year, r.Inverter.ExpectedLifeYears))
            {
                cost += r.Inverter.UnitPrice;
            }
            return cost;
        }

        // ---------- Payback ----------

        // "Payback = the first year cumulative savings exceed total cost", counting maintenance
        // and replacements (BRULE-02). Null means not reached within the expected service life.
        public int? PaybackYear(IEnumerable<YearProjection> years)
        {
            return years.FirstOrDefault(y => y.CumulativePosition > 0)?.Year;
        }

        // ---------- The full projection ----------

        public FinancialOutcome Project(FinancialRequest r)
        {
            var p = r.Parameters;
            var equipment = EquipmentCost(r);
            var installation = InstallationCost(equipment, p);
            var total = equipment + installation;
            var maintenance = MaintenanceCost(total, p);
            var hasSavings = r.HasGridConnection && r.RetailRatePerKwh != null;

            var daytimeLoad = AnnualKwh(DaytimeEnergyWh(r.Appliances, p));
            var nightLoad = AnnualKwh(DailyEnergyWh(r.Appliances)) - daytimeLoad;
            var batteryPerDay = BatteryUsableKwhPerDay(r.InstalledBatteryWh, r.DepthOfDischarge, p);
            var firstYearGeneration = AnnualGenerationKwh(r.InstalledArrayWp, p);

            var years = new List<YearProjection>();
            var cumulative = -total;
            for (var year = 1; year <= p.SystemLifeYears; year++)
            {
                var generation = GenerationInYear(firstYearGeneration, year, p);
                var split = Split(r.Configuration, generation, daytimeLoad, nightLoad, batteryPerDay, p);
                var savings = hasSavings
                    ? AnnualSavings(split,
                        RateInYear(r.RetailRatePerKwh!.Value, year, p),
                        RateInYear(r.ExportCreditPerKwh ?? 0, year, p))
                    : 0;
                var costs = maintenance + ReplacementCost(year, r);
                cumulative += savings - costs;

                years.Add(new YearProjection
                {
                    Year = year,
                    GenerationKwh = generation,
                    SelfConsumedKwh = split.SelfConsumedKwh,
                    ExportedKwh = split.ExportedKwh,
                    Savings = savings,
                    Costs = costs,
                    CumulativePosition = cumulative
                });
            }

            return new FinancialOutcome
            {
                EquipmentCost = equipment,
                InstallationCost = installation,
                TotalCost = total,
                HasSavings = hasSavings,
                Years = years,
                PaybackYear = hasSavings ? PaybackYear(years) : null
            };
        }

        // ---------- BR-08 and the recommendation ----------

        // BR-08: a battery setup is "not financially justified" when it never pays back, or pays
        // back later than grid-tied. Returns the plain-language reason, or null when justified.
        public string? BatteryNotJustifiedReason(SetupSummary setup, int? gridTiedPaybackYear, bool hasGridConnection, int systemLifeYears)
        {
            if (setup.Configuration == ConfigurationType.GridTied || !hasGridConnection)
            {
                return null;
            }
            if (setup.PaybackYear == null)
            {
                return $"It doesn't pay for itself within the {systemLifeYears}-year service life.";
            }
            if (gridTiedPaybackYear != null && setup.PaybackYear > gridTiedPaybackYear)
            {
                return $"It pays for itself in year {setup.PaybackYear}, later than grid-tied (year {gridTiedPaybackYear}): " +
                    "the battery costs more than it saves.";
            }
            return null;
        }

        public Recommendation Recommend(bool hasGridConnection, BrownoutFrequency? brownouts, IReadOnlyList<SetupSummary> setups)
        {
            if (!hasGridConnection)
            {
                return new Recommendation(ConfigurationType.OffGrid,
                    "There is no electricity connection, so an off-grid system is the way to get solar power here.");
            }

            var gridTied = setups.FirstOrDefault(s => s.Configuration == ConfigurationType.GridTied);
            var hybrid = setups.FirstOrDefault(s => s.Configuration == ConfigurationType.Hybrid);

            // Frequent brownouts: hybrid, as long as its battery is financially justified (BR-08).
            if (hybrid != null && brownouts is BrownoutFrequency.Sometimes or BrownoutFrequency.Often &&
                hybrid.PaybackYear != null &&
                (gridTied?.PaybackYear == null || hybrid.PaybackYear <= gridTied.PaybackYear))
            {
                return new Recommendation(ConfigurationType.Hybrid,
                    "Brownouts affect you, and a hybrid system pays for itself while keeping your essential appliances running.");
            }

            // Otherwise the setup that pays for itself soonest (then the larger lifetime gain).
            var best = setups.Where(s => s.PaybackYear != null)
                .OrderBy(s => s.PaybackYear)
                .ThenByDescending(s => s.FinalPosition)
                .FirstOrDefault();
            if (best != null)
            {
                var reason = $"It pays for itself soonest, in year {best.PaybackYear}.";
                if (hybrid != null && brownouts is BrownoutFrequency.Sometimes or BrownoutFrequency.Often &&
                    best.Configuration != ConfigurationType.Hybrid)
                {
                    reason += " If keeping power during brownouts matters more to you than cost, consider hybrid.";
                }
                return new Recommendation(best.Configuration, reason);
            }

            // Nothing pays back: the lowest total cost.
            var cheapest = setups.OrderBy(s => s.TotalCost).First();
            return new Recommendation(cheapest.Configuration,
                "None of the setups pays for itself within the service life; this one costs the least.");
        }
    }
}
