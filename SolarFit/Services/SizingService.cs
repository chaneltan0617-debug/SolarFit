using SolarFit.Models;

namespace SolarFit.Services
{
    // The sizing contract used by the rest of the application (registered for dependency injection).
    public interface ISizingService
    {
        List<string> ValidateLoads(IReadOnlyCollection<ApplianceEntry> appliances);
        SizingOutcome Size(SizingRequest request);
        BillComparison CompareWithBill(double dailyEnergyWh, BillRecord bill, decimal thresholdPercent);
    }

    // All sizing formulas. This class never touches the database: it receives the appliances,
    // the parameter values, and the catalog, and returns numbers. That is what makes every
    // formula unit-testable against hand calculations (see SolarFit.Tests).
    public class SizingService : ISizingService
    {
        // Unit conversions, not engineering assumptions.
        private const double WattHoursPerKilowattHour = 1000;
        private const double Percent = 100;

        // Ceiling with a tiny tolerance, so 7.0000000001 (a floating-point artefact) rounds to 7, not 8.
        private static int CeilingCount(double value) => checked((int)Math.Ceiling(value - 1e-9));

        private static double Watts(ApplianceEntry e) => e.Watts ?? 0;
        private static double Hours(ApplianceEntry e) => e.HoursPerDay ?? 0;

        // ---------- Validation ----------

        // "An assessment cannot compute with zero appliances, or any appliance missing Watts or
        // HoursPerDay", and HoursPerDay must be between 0 and 24.
        public List<string> ValidateLoads(IReadOnlyCollection<ApplianceEntry> appliances)
        {
            var errors = new List<string>();
            if (appliances.Count == 0)
            {
                errors.Add("Add at least one appliance before sizing the system.");
                return errors;
            }

            var incomplete = appliances.Where(e => e.Watts == null || e.HoursPerDay == null).Select(e => e.Name).ToList();
            if (incomplete.Count > 0)
            {
                errors.Add("Fill in the watts and hours per day for: " + string.Join(", ", incomplete) + ".");
            }

            var outOfRange = appliances.Where(e => e.HoursPerDay is double hours &&
                (!double.IsFinite(hours) || hours < 0 || hours > 24)).Select(e => e.Name).ToList();
            if (outOfRange.Count > 0)
            {
                errors.Add("Hours per day must be between 0 and 24 for: " + string.Join(", ", outOfRange) + ".");
            }

            var invalidLoad = appliances.Where(e => e.Quantity < 1 ||
                (e.Watts is double watts && (!double.IsFinite(watts) || watts <= 0))).Select(e => e.Name).ToList();
            if (invalidLoad.Count > 0)
            {
                errors.Add("Enter positive watts and quantities for: " + string.Join(", ", invalidLoad) + ".");
            }

            return errors;
        }

        // ---------- Load profile ----------

        // DailyEnergyWh = Σ (Watts × Quantity × HoursPerDay)
        public double DailyEnergyWh(IEnumerable<ApplianceEntry> appliances)
        {
            return appliances.Sum(e => Watts(e) * e.Quantity * Hours(e));
        }

        // NightEnergyWh = the same sum for Nighttime and Continuous entries
        public double NightEnergyWh(IEnumerable<ApplianceEntry> appliances)
        {
            return DailyEnergyWh(appliances.Where(e =>
                e.UsagePeriod == UsagePeriod.Nighttime || e.UsagePeriod == UsagePeriod.Continuous));
        }

        // Σ (Watts × Quantity): everything switched on at once
        public double ConnectedLoadW(IEnumerable<ApplianceEntry> appliances)
        {
            return appliances.Sum(e => Watts(e) * e.Quantity);
        }

        // PeakDemandW = Σ (Watts × Quantity) × SimultaneityFactor
        public double PeakDemandW(IEnumerable<ApplianceEntry> appliances, SizingParameters p)
        {
            return ConnectedLoadW(appliances) * p.SimultaneityFactor;
        }

        // The running watts of the single largest motor (each motor starts on its own).
        public double LargestMotorW(IEnumerable<ApplianceEntry> appliances)
        {
            return appliances.Where(e => e.IsMotorLoad).Select(Watts).DefaultIfEmpty(0).Max();
        }

        // ---------- Panels ----------

        // ArrayWp = DailyEnergyWh / (PeakSunHours × PerformanceRatio)
        public double ArrayWp(double dailyEnergyWh, SizingParameters p)
        {
            return dailyEnergyWh / (p.PeakSunHours * p.PerformanceRatio);
        }

        // PanelCount = ceil(ArrayWp / selected panel rating)
        public int PanelCount(double arrayWp, double panelRatingWp)
        {
            return CeilingCount(arrayWp / panelRatingWp);
        }

        // ---------- Battery ----------

        // Energy the battery must supply off-grid: the night load for DaysOfAutonomy days.
        public double OffGridBatteryEnergyWh(double nightEnergyWh, SizingParameters p)
        {
            return nightEnergyWh * p.DaysOfAutonomy;
        }

        // Hybrid: the essential appliances, at the simultaneity factor, for the backup hours.
        public double EssentialLoadW(IEnumerable<ApplianceEntry> appliances, SizingParameters p)
        {
            return ConnectedLoadW(appliances.Where(e => e.IsCritical)) * p.SimultaneityFactor;
        }

        public double HybridBatteryEnergyWh(double essentialLoadW, double backupHours)
        {
            return essentialLoadW * backupHours;
        }

        // BatteryWh = energy / (DoD × BatteryEfficiency × InverterEfficiency)
        public double BatteryWh(double energyWh, double depthOfDischarge, SizingParameters p)
        {
            return energyWh / (depthOfDischarge * p.BatteryEfficiency * p.InverterEfficiency);
        }

        // BatteryAh = BatteryWh / SystemVoltage
        public double BatteryAh(double batteryWh, SizingParameters p)
        {
            return batteryWh / p.SystemVoltage;
        }

        // Batteries wired in series to reach the system voltage, e.g. four 12 V units for 48 V.
        public int BatteryUnitsInSeries(Component battery, SizingParameters p)
        {
            if (battery.NominalVoltage is not > 0)
            {
                return 1;
            }
            return Math.Max(1, checked((int)Math.Round(p.SystemVoltage / battery.NominalVoltage.Value)));
        }

        // Whole series strings of the chosen battery that together hold at least the required Wh.
        public int BatteryCount(double requiredWh, Component battery, SizingParameters p)
        {
            if (requiredWh <= 0)
            {
                return 0;
            }
            var inSeries = BatteryUnitsInSeries(battery, p);
            var strings = CeilingCount(requiredWh / (battery.RatingValue * inSeries));
            return checked(strings * inSeries);
        }

        // ---------- Inverter ----------

        // InverterW = PeakDemandW × InverterSafetyMargin, and must also cover
        // largest motor load × SurgeFactor: the larger of the two.
        public double InverterW(double peakDemandW, double largestMotorW, SizingParameters p)
        {
            return Math.Max(peakDemandW * p.InverterSafetyMargin, largestMotorW * p.SurgeFactor);
        }

        // ---------- Component choice ----------

        // How many times a component is bought over the system life: e.g. a 10-year battery
        // in a 25-year projection is bought 3 times.
        public int PurchasesOverLife(Component component, SizingParameters p)
        {
            return Math.Max(1, CeilingCount(p.SystemLifeYears / component.ExpectedLifeYears));
        }

        // Purchase price of `count` units, including replacements over the system life.
        public decimal LifetimeCost(Component component, int count, SizingParameters p)
        {
            return component.UnitPrice * count * PurchasesOverLife(component, p);
        }

        // The setups that apply to a place: everything with a grid connection, off-grid only without one.
        public static IReadOnlyList<ConfigurationType> ApplicableConfigurations(bool hasGridConnection)
        {
            return hasGridConnection
                ? new[] { ConfigurationType.GridTied, ConfigurationType.Hybrid, ConfigurationType.OffGrid }
                : new[] { ConfigurationType.OffGrid };
        }

        // Why a hybrid system isn't sized, or null when it is.
        public static string? HybridNotApplicableReason(double backupHours, IEnumerable<ApplianceEntry> appliances)
        {
            if (backupHours <= 0)
            {
                return "Brownouts are rare at this place, so a battery for backup isn't needed.";
            }
            if (!appliances.Any(e => e.IsCritical))
            {
                return "No appliance is marked as essential, so there is nothing for a backup battery to keep running.";
            }
            return null;
        }

        // ---------- The full sizing of one setup ----------

        public SizingOutcome Size(SizingRequest request)
        {
            var p = request.Parameters;
            var appliances = request.Appliances;
            var warnings = new List<string>();

            if (request.Configuration == ConfigurationType.Hybrid)
            {
                var reason = HybridNotApplicableReason(request.BackupHours, appliances);
                if (reason != null)
                {
                    return new SizingOutcome { Configuration = request.Configuration, IsApplicable = false, NotApplicableReason = reason };
                }
            }

            var daily = DailyEnergyWh(appliances);
            var night = NightEnergyWh(appliances);
            var peak = PeakDemandW(appliances, p);
            var largestMotor = LargestMotorW(appliances);

            // Panels: the lowest lifetime cost for the array, unless the owner chose a model.
            var arrayWp = ArrayWp(daily, p);
            var panel = ChoosePanel(request, arrayWp);
            var panelCount = panel == null ? 0 : PanelCount(arrayWp, panel.RatingValue);
            if (panel == null)
            {
                warnings.Add("The catalog has no active solar panels, so no panel could be chosen.");
            }

            // Battery: none for grid-tied; otherwise sized per chemistry and chosen by lifetime cost.
            double essentialLoad = 0, energyWh = 0, dod = 0, batteryWh = 0;
            Component? battery = null;
            var batteryCount = 0;
            if (request.Configuration != ConfigurationType.GridTied)
            {
                if (request.Configuration == ConfigurationType.Hybrid)
                {
                    essentialLoad = EssentialLoadW(appliances, p);
                    energyWh = HybridBatteryEnergyWh(essentialLoad, request.BackupHours);
                }
                else
                {
                    energyWh = OffGridBatteryEnergyWh(night, p);
                }

                battery = ChooseBattery(request, energyWh);
                if (battery == null)
                {
                    warnings.Add("The catalog has no active batteries, so no battery could be chosen.");
                }
                else
                {
                    dod = p.DepthOfDischargeFor(battery.Chemistry);
                    batteryWh = BatteryWh(energyWh, dod, p);
                    batteryCount = BatteryCount(batteryWh, battery, p);
                }
            }

            // Inverter: the cheapest (over the system life) model of the right kind that is big enough.
            var inverterW = InverterW(peak, largestMotor, p);
            var inverter = ChooseInverter(request, inverterW, warnings);

            return new SizingOutcome
            {
                Configuration = request.Configuration,
                DailyEnergyWh = daily,
                NightEnergyWh = night,
                PeakDemandW = peak,
                LargestMotorW = largestMotor,
                ArrayWp = arrayWp,
                Panel = panel,
                PanelCount = panelCount,
                InstalledArrayWp = panel == null ? 0 : panelCount * panel.RatingValue,
                EssentialLoadW = essentialLoad,
                BackupHours = request.Configuration == ConfigurationType.Hybrid ? request.BackupHours : 0,
                DepthOfDischarge = dod,
                BatteryWh = batteryWh,
                BatteryAh = battery == null ? 0 : BatteryAh(batteryWh, p),
                Battery = battery,
                BatteryCount = batteryCount,
                InstalledBatteryWh = battery == null ? 0 : batteryCount * battery.RatingValue,
                InverterW = inverterW,
                Inverter = inverter,
                Warnings = warnings
            };
        }

        private Component? ChoosePanel(SizingRequest request, double arrayWp)
        {
            var preferred = request.Panels.FirstOrDefault(c => c.Id == request.PreferredPanelId);
            if (preferred != null)
            {
                return preferred;
            }

            // Lowest lifetime cost; on a tie, the higher-rated panel (fewer panels on the roof).
            return request.Panels
                .OrderBy(c => LifetimeCost(c, PanelCount(arrayWp, c.RatingValue), request.Parameters))
                .ThenByDescending(c => c.RatingValue)
                .FirstOrDefault();
        }

        private Component? ChooseBattery(SizingRequest request, double energyWh)
        {
            var p = request.Parameters;
            var preferred = request.Batteries.FirstOrDefault(c => c.Id == request.PreferredBatteryId);
            if (preferred != null)
            {
                return preferred;
            }

            // Each candidate needs a different capacity because DoD depends on its chemistry.
            return request.Batteries
                .OrderBy(c => LifetimeCost(c, BatteryCount(BatteryWh(energyWh, p.DepthOfDischargeFor(c.Chemistry), p), c, p), p))
                .ThenByDescending(c => c.RatingValue)
                .FirstOrDefault();
        }

        private Component? ChooseInverter(SizingRequest request, double requiredW, List<string> warnings)
        {
            var ofThisKind = request.Inverters.Where(c => c.SupportedConfiguration == request.Configuration).ToList();
            if (ofThisKind.Count == 0)
            {
                warnings.Add($"The catalog has no {request.Configuration.GetDisplayName().ToLowerInvariant()} inverters.");
                return null;
            }

            var bigEnough = ofThisKind.Where(c => c.RatingValue >= requiredW).ToList();
            if (bigEnough.Count == 0)
            {
                warnings.Add($"No single inverter in the catalog is large enough (at least {requiredW:N0} W is needed). " +
                    "An installer may combine units or offer a larger model.");
                return null;
            }

            return bigEnough
                .OrderBy(c => LifetimeCost(c, 1, request.Parameters))
                .ThenBy(c => c.RatingValue)
                .First();
        }

        // ---------- Bill check ----------

        // Compares the profile's monthly kWh with an actual bill. A deviation above
        // BillDeviationThreshold (a percent) is shown as a warning; sizing still goes ahead.
        public BillComparison CompareWithBill(double dailyEnergyWh, BillRecord bill, decimal thresholdPercent)
        {
            var days = DateTime.DaysInMonth(bill.MonthYear.Year, bill.MonthYear.Month);
            var computedKwh = dailyEnergyWh / WattHoursPerKilowattHour * days;
            var deviation = bill.KwhConsumed > 0
                ? Math.Abs(computedKwh - bill.KwhConsumed) / bill.KwhConsumed * Percent
                : 0;

            return new BillComparison
            {
                Month = bill.MonthYear,
                BilledKwh = bill.KwhConsumed,
                ComputedKwh = computedKwh,
                DeviationPercent = deviation,
                ExceedsThreshold = deviation > (double)thresholdPercent
            };
        }
    }
}
