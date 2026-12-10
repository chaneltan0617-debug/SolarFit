using SolarFit.Models;
using SolarFit.Services;

namespace SolarFit.Tests
{
    // Unit tests for every FinancialService formula (SRS-NFR-02), checked against hand
    // calculations written beside each expected value.
    public class FinancialServiceTests
    {
        private readonly FinancialService _finance = new FinancialService();

        // The seeded sample parameter values (Data/SeedData.cs).
        private static readonly FinancialParameters P = new FinancialParameters
        {
            PeakSunHours = 4.5,
            PerformanceRatio = 0.78,
            AnnualDegradationPercent = 0.5,
            RateEscalationPercent = 3,
            MaintenancePercent = 1,
            InstallationCostPercent = 20,
            SystemLifeYears = 25,
            ContinuousDaytimeShare = 0.5,
            BatteryEfficiency = 0.9,
            InverterEfficiency = 0.95
        };

        // Round numbers for whole-projection tests: 5 sun hours × 0.8 = 1,460 kWh per kWp a year,
        // and no degradation, escalation, maintenance, or installation cost.
        private static readonly FinancialParameters Flat = new FinancialParameters
        {
            PeakSunHours = 5,
            PerformanceRatio = 0.8,
            AnnualDegradationPercent = 0,
            RateEscalationPercent = 0,
            MaintenancePercent = 0,
            InstallationCostPercent = 0,
            SystemLifeYears = 25,
            ContinuousDaytimeShare = 0.5,
            BatteryEfficiency = 0.9,
            InverterEfficiency = 0.95
        };

        // The same sample house as SizingServiceTests: 13,070 Wh a day.
        private static List<ApplianceEntry> House() => new List<ApplianceEntry>
        {
            Entry(9, 6, 5, UsagePeriod.Nighttime),
            Entry(75, 3, 8, UsagePeriod.Nighttime),
            Entry(120, 1, 24, UsagePeriod.Continuous),
            Entry(80, 1, 4, UsagePeriod.Nighttime),
            Entry(600, 1, 1, UsagePeriod.Daytime),
            Entry(1200, 1, 6, UsagePeriod.Nighttime)
        };

        private static readonly Component Longi550 = Item(ComponentType.Panel, 550, 7000m, 25);
        private static readonly Component GridTie5k = Item(ComponentType.Inverter, 5000, 36000m, 10);

        // ---------- Energy ----------

        [Theory]
        [InlineData(0)]
        [InlineData(3.5)]
        [InlineData(101)]
        public void FinancialParameters_RejectsInvalidServiceLife(double years)
        {
            var values = SolarFit.Data.SeedData.Parameters().ToDictionary(item => item.Key, item => item.Value);
            values[ParameterKeys.SystemLifeYears] = (decimal)years;

            Assert.Throws<InvalidOperationException>(() => FinancialParameters.FromValues(values));
        }

        [Fact]
        public void AnnualGenerationKwh_FollowsTheSpecFormula()
        {
            // 3,850 Wp / 1,000 × 4.5 × 365 × 0.78 = 3.85 × 4.5 × 365 × 0.78 = 4,932.4275 kWh
            Assert.Equal(4932.4275, _finance.AnnualGenerationKwh(3850, P), 4);
        }

        [Fact]
        public void DaytimeEnergyWh_CountsHalfOfDayAndNightAppliances()
        {
            // Daytime rice cooker 600 Wh + half of the 2,880 Wh refrigerator = 600 + 1,440 = 2,040 Wh
            Assert.Equal(2040, _finance.DaytimeEnergyWh(House(), P), 6);
        }

        [Fact]
        public void AnnualKwh_ConvertsWhPerDayToKwhPerYear()
        {
            // 2,040 Wh × 365 / 1,000 = 744.6 kWh
            Assert.Equal(744.6, _finance.AnnualKwh(2040), 6);
        }

        [Fact]
        public void Split_GridTied_CapsHomeUseAtTheDaytimeLoad()
        {
            // Generation 4,932.4275 kWh, daytime load 744.6 kWh -> 744.6 used, 4,187.8275 exported
            var split = _finance.Split(ConfigurationType.GridTied, 4932.4275, 744.6, 4025.95, 0, P);
            Assert.Equal(744.6, split.SelfConsumedKwh, 4);
            Assert.Equal(4187.8275, split.ExportedKwh, 4);
        }

        [Fact]
        public void Split_GridTied_SmallArrayIsAllUsedAtHome()
        {
            var split = _finance.Split(ConfigurationType.GridTied, 500, 744.6, 4025.95, 0, P);
            Assert.Equal(500, split.SelfConsumedKwh, 6);
            Assert.Equal(0, split.ExportedKwh, 6);
        }

        [Fact]
        public void BatteryUsableKwhPerDay_AppliesDoDAndLosses()
        {
            // 4,800 Wh / 1,000 × 0.8 × 0.9 × 0.95 = 4.8 × 0.684 = 3.2832 kWh
            Assert.Equal(3.2832, _finance.BatteryUsableKwhPerDay(4800, 0.8, P), 6);
        }

        [Fact]
        public void Split_Hybrid_AddsWhatTheBatteryStoresForTheNight()
        {
            // 1,000 kWh made, 400 used by day -> 600 surplus. Battery efficiency 0.9 × 0.95 = 0.855.
            // Night use from the battery = min(600 × 0.855 = 513, night load 500, 3.2832 × 365 = 1,198.4) = 500
            // Energy put into the battery = 500 / 0.855 = 584.7953; exported = 600 - 584.7953 = 15.2047
            var split = _finance.Split(ConfigurationType.Hybrid, 1000, 400, 500, 3.2832, P);
            Assert.Equal(900, split.SelfConsumedKwh, 4);
            Assert.Equal(15.2047, split.ExportedKwh, 4);
        }

        [Fact]
        public void Split_Hybrid_IsLimitedByTheBatterySize()
        {
            // A 1 kWh-a-day battery returns at most 365 kWh a year: 365 / 0.855 = 426.9006 kWh in,
            // exported = 600 - 426.9006 = 173.0994; used at home = 400 + 365 = 765
            var split = _finance.Split(ConfigurationType.Hybrid, 1000, 400, 500, 1, P);
            Assert.Equal(765, split.SelfConsumedKwh, 4);
            Assert.Equal(173.0994, split.ExportedKwh, 4);
        }

        [Fact]
        public void Split_OffGrid_CoversTheWholeLoadAndExportsNothing()
        {
            // Load 744.6 + 4,025.95 = 4,770.55 kWh; generation 4,932.43 is enough -> 4,770.55 used
            var split = _finance.Split(ConfigurationType.OffGrid, 4932.4275, 744.6, 4025.95, 0, P);
            Assert.Equal(4770.55, split.SelfConsumedKwh, 4);
            Assert.Equal(0, split.ExportedKwh, 6);
        }

        [Fact]
        public void AnnualSavings_IsHomeUseAtRetailPlusExportAtCredit()
        {
            // 744.6 × ₱12.50 + 4,187.8275 × ₱6.50 = 9,307.50 + 27,220.87875 = ₱36,528.37875
            var savings = _finance.AnnualSavings(new EnergySplit(744.6, 4187.8275), 12.50m, 6.50m);
            Assert.Equal(36528.37875, (double)savings, 4);
        }

        // ---------- Year-by-year changes ----------

        [Fact]
        public void GenerationInYear_AppliesDegradationAfterYearOne()
        {
            // 0.5 %/year: 1,000 -> 995 -> 990.025
            Assert.Equal(1000, _finance.GenerationInYear(1000, 1, P), 6);
            Assert.Equal(995, _finance.GenerationInYear(1000, 2, P), 6);
            Assert.Equal(990.025, _finance.GenerationInYear(1000, 3, P), 6);
        }

        [Fact]
        public void RateInYear_AppliesEscalationAfterYearOne()
        {
            // 3 %/year: ₱12.50 -> ₱12.875 -> ₱13.26125
            Assert.Equal(12.50m, _finance.RateInYear(12.50m, 1, P));
            Assert.Equal(12.875, (double)_finance.RateInYear(12.50m, 2, P), 6);
            Assert.Equal(13.26125, (double)_finance.RateInYear(12.50m, 3, P), 6);
        }

        // ---------- Costs ----------

        [Fact]
        public void Costs_EquipmentInstallationAndMaintenance()
        {
            // Equipment: 7 × ₱7,000 + ₱36,000 = ₱85,000; installation 20 % = ₱17,000;
            // total ₱102,000; maintenance 1 % = ₱1,020 a year
            var request = GridTiedHouse();
            var equipment = _finance.EquipmentCost(request);
            Assert.Equal(85000m, equipment);
            Assert.Equal(17000m, _finance.InstallationCost(equipment, P));
            Assert.Equal(1020m, _finance.MaintenanceCost(102000m, P));
        }

        [Fact]
        public void IsReplacementYear_FollowsExpectedLife()
        {
            // 10-year part: replaced in years 11 and 21 of 25
            Assert.True(_finance.IsReplacementYear(11, 10));
            Assert.True(_finance.IsReplacementYear(21, 10));
            Assert.False(_finance.IsReplacementYear(10, 10));
            Assert.False(_finance.IsReplacementYear(12, 10));
            Assert.False(_finance.IsReplacementYear(1, 10));
            // 4-year lead-acid battery: years 5, 9, 13, 17, 21, 25
            Assert.Equal(new[] { 5, 9, 13, 17, 21, 25 }, Enumerable.Range(1, 25).Where(y => _finance.IsReplacementYear(y, 4)));
        }

        [Fact]
        public void ReplacementCost_UsesTodaysCatalogPrice()
        {
            // Inverter (10-year life, ₱36,000) is replaced in year 11; panels last the full 25 years
            var request = GridTiedHouse();
            Assert.Equal(36000m, _finance.ReplacementCost(11, request));
            Assert.Equal(0m, _finance.ReplacementCost(12, request));
        }

        // ---------- Payback ----------

        [Fact]
        public void Project_PaybackIsTheFirstYearCumulativeSavingsExceedTotalCost()
        {
            // Flat parameters: 1,000 Wp -> 1,460 kWh a year. Daytime load 1,000 Wh × 365 = 365 kWh.
            // Savings: 365 × ₱10 + 1,095 × ₱5 = ₱9,125 a year. Cost: 2 × ₱10,000 + ₱5,000 = ₱25,000.
            // Cumulative: -15,875 (yr 1), -6,750 (yr 2), +2,375 (yr 3) -> payback in year 3
            var outcome = _finance.Project(SimpleRequest(10m, 5m));

            Assert.Equal(25000m, outcome.TotalCost);
            Assert.Equal(9125m, outcome.FirstYear.Savings);
            Assert.Equal(-15875m, outcome.Years[0].CumulativePosition);
            Assert.Equal(-6750m, outcome.Years[1].CumulativePosition);
            Assert.Equal(2375m, outcome.Years[2].CumulativePosition);
            Assert.Equal(3, outcome.PaybackYear);
            Assert.Equal(25, outcome.Years.Count);
        }

        [Fact]
        public void Project_PaybackNotReachedReturnsNull()
        {
            // Savings 365 × ₱0.50 + 1,095 × ₱0.25 = ₱456.25 a year × 25 = ₱11,406.25 < ₱25,000
            var outcome = _finance.Project(SimpleRequest(0.50m, 0.25m));
            Assert.Null(outcome.PaybackYear);
        }

        [Fact]
        public void Project_NoGridConnectionHasNoSavingsOrPayback()
        {
            var request = SimpleRequest(10m, 5m, hasGrid: false);
            var outcome = _finance.Project(request);

            Assert.False(outcome.HasSavings);
            Assert.Null(outcome.PaybackYear);
            Assert.All(outcome.Years, y => Assert.Equal(0m, y.Savings));
        }

        [Fact]
        public void Project_SampleHouseGridTied_PaysBackInYearThree()
        {
            // Year 1: savings ₱36,528.38 - maintenance ₱1,020 -> cumulative -102,000 + 35,508.38 = -66,491.62
            // Year 2: generation 4,932.4275 × 0.995 = 4,907.7654 kWh; exported 4,163.1654 kWh;
            //         rates × 1.03 = ₱12.875 / ₱6.695
            //         savings 744.6 × 12.875 + 4,163.1654 × 6.695 = 9,586.73 + 27,872.39 = ₱37,459.12
            //         net 37,459.12 - 1,020 = 36,439.12 -> cumulative -30,052.50
            // Year 3: savings 744.6 × 13.26125 + 4,138.6265 × 6.89585 = 9,874.33 + 28,539.35 = ₱38,413.67
            //         net 37,393.67 -> cumulative +7,341.17 -> payback in year 3
            var outcome = _finance.Project(GridTiedHouse());

            Assert.Equal(102000m, outcome.TotalCost);
            Assert.Equal(-66491.62, (double)outcome.Years[0].CumulativePosition, 2);
            Assert.Equal(-30052.50, (double)outcome.Years[1].CumulativePosition, 2);
            Assert.Equal(7341.17, (double)outcome.Years[2].CumulativePosition, 2);
            Assert.Equal(3, outcome.PaybackYear);
            // The year-11 inverter replacement shows up in that year's costs: 1,020 + 36,000
            Assert.Equal(37020m, outcome.Years[10].Costs);
        }

        // ---------- BR-08 ----------

        [Fact]
        public void BatteryNotJustified_WhenItNeverPaysBack()
        {
            var hybrid = new SetupSummary { Configuration = ConfigurationType.Hybrid, PaybackYear = null };
            Assert.Contains("doesn't pay for itself", _finance.BatteryNotJustifiedReason(hybrid, 4, true, 25));
        }

        [Fact]
        public void BatteryNotJustified_WhenItPaysBackLaterThanGridTied()
        {
            var hybrid = new SetupSummary { Configuration = ConfigurationType.Hybrid, PaybackYear = 9 };
            Assert.Contains("later than grid-tied", _finance.BatteryNotJustifiedReason(hybrid, 4, true, 25));
        }

        [Fact]
        public void BatteryJustified_WhenItPaysBackNoLaterThanGridTied()
        {
            var hybrid = new SetupSummary { Configuration = ConfigurationType.Hybrid, PaybackYear = 4 };
            Assert.Null(_finance.BatteryNotJustifiedReason(hybrid, 4, true, 25));
        }

        [Fact]
        public void BatteryNotJustified_DoesNotApplyToGridTiedOrWithoutAGrid()
        {
            var gridTied = new SetupSummary { Configuration = ConfigurationType.GridTied, PaybackYear = null };
            var offGrid = new SetupSummary { Configuration = ConfigurationType.OffGrid, PaybackYear = null };
            Assert.Null(_finance.BatteryNotJustifiedReason(gridTied, null, true, 25));
            Assert.Null(_finance.BatteryNotJustifiedReason(offGrid, null, false, 25));
        }

        // ---------- Recommendation ----------

        [Fact]
        public void Recommend_OffGridWithoutAGridConnection()
        {
            var setups = new[] { new SetupSummary { Configuration = ConfigurationType.OffGrid } };
            Assert.Equal(ConfigurationType.OffGrid, _finance.Recommend(false, null, setups).Configuration);
        }

        [Fact]
        public void Recommend_HybridWhenBrownoutsAndItPaysBackAsFast()
        {
            var setups = Summaries(gridTiedPayback: 4, hybridPayback: 4);
            Assert.Equal(ConfigurationType.Hybrid, _finance.Recommend(true, BrownoutFrequency.Often, setups).Configuration);
        }

        [Fact]
        public void Recommend_GridTiedWhenHybridIsNotJustified_ButMentionsHybrid()
        {
            var setups = Summaries(gridTiedPayback: 4, hybridPayback: 9);
            var recommendation = _finance.Recommend(true, BrownoutFrequency.Often, setups);
            Assert.Equal(ConfigurationType.GridTied, recommendation.Configuration);
            Assert.Contains("consider hybrid", recommendation.Reason);
        }

        [Fact]
        public void Recommend_SoonestPaybackWhenBrownoutsAreRare()
        {
            var setups = Summaries(gridTiedPayback: 4, hybridPayback: 4);
            Assert.Equal(ConfigurationType.GridTied, _finance.Recommend(true, BrownoutFrequency.Rarely, setups).Configuration);
        }

        [Fact]
        public void Recommend_CheapestWhenNothingPaysBack()
        {
            var setups = new[]
            {
                new SetupSummary { Configuration = ConfigurationType.GridTied, PaybackYear = null, TotalCost = 100000m },
                new SetupSummary { Configuration = ConfigurationType.OffGrid, PaybackYear = null, TotalCost = 400000m }
            };
            Assert.Equal(ConfigurationType.GridTied, _finance.Recommend(true, BrownoutFrequency.Rarely, setups).Configuration);
        }

        // ---------- Parameters ----------

        [Fact]
        public void FinancialParameters_FromValues_ListsMissingKeys()
        {
            var values = FinancialParameters.RequiredKeys.ToDictionary(k => k, _ => 1m);
            values.Remove(ParameterKeys.RateEscalation);

            var ex = Assert.Throws<InvalidOperationException>(() => FinancialParameters.FromValues(values));
            Assert.Contains(ParameterKeys.RateEscalation, ex.Message);
        }

        // ---------- Helpers ----------

        private static FinancialRequest GridTiedHouse()
        {
            return new FinancialRequest
            {
                Configuration = ConfigurationType.GridTied,
                HasGridConnection = true,
                Appliances = House(),
                InstalledArrayWp = 3850,
                Panel = Longi550,
                PanelCount = 7,
                Inverter = GridTie5k,
                RetailRatePerKwh = 12.50m,
                ExportCreditPerKwh = 6.50m,
                Parameters = P
            };
        }

        private static FinancialRequest SimpleRequest(decimal retail, decimal export, bool hasGrid = true)
        {
            return new FinancialRequest
            {
                Configuration = ConfigurationType.GridTied,
                HasGridConnection = hasGrid,
                Appliances = new List<ApplianceEntry> { Entry(1000, 1, 1, UsagePeriod.Daytime) },
                InstalledArrayWp = 1000,
                Panel = Item(ComponentType.Panel, 500, 10000m, 25),
                PanelCount = 2,
                Inverter = Item(ComponentType.Inverter, 1000, 5000m, 30),
                RetailRatePerKwh = hasGrid ? retail : null,
                ExportCreditPerKwh = hasGrid ? export : null,
                Parameters = Flat
            };
        }

        private static SetupSummary[] Summaries(int? gridTiedPayback, int? hybridPayback)
        {
            return new[]
            {
                new SetupSummary { Configuration = ConfigurationType.GridTied, PaybackYear = gridTiedPayback, TotalCost = 100000m, FinalPosition = 500000m },
                new SetupSummary { Configuration = ConfigurationType.Hybrid, PaybackYear = hybridPayback, TotalCost = 200000m, FinalPosition = 400000m },
                new SetupSummary { Configuration = ConfigurationType.OffGrid, PaybackYear = null, TotalCost = 900000m, FinalPosition = -100000m }
            };
        }

        private static ApplianceEntry Entry(double watts, int quantity, double hours, UsagePeriod period)
        {
            return new ApplianceEntry { Name = "Test", Watts = watts, Quantity = quantity, HoursPerDay = hours, UsagePeriod = period };
        }

        private static Component Item(ComponentType type, double rating, decimal price, int life)
        {
            return new Component { Type = type, Brand = "Test", Model = "Test", RatingValue = rating, UnitPrice = price, ExpectedLifeYears = life };
        }
    }
}
