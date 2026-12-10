using System.Diagnostics;
using SolarFit.Models;
using SolarFit.Services;

namespace SolarFit.Tests
{
    // Unit tests for every SizingService formula (SRS-NFR-02). Each expected value is worked out
    // by hand in the comment beside it, using the sample house and the seeded parameter values.
    public class SizingServiceTests
    {
        private readonly SizingService _sizing = new SizingService();

        // The seeded sample parameter values (Data/SeedData.cs).
        private static readonly SizingParameters P = new SizingParameters
        {
            PeakSunHours = 4.5,
            PerformanceRatio = 0.78,
            SimultaneityFactor = 0.75,
            InverterSafetyMargin = 1.25,
            SurgeFactor = 3,
            DaysOfAutonomy = 1,
            DoDLeadAcid = 0.5,
            DoDLiFePO4 = 0.8,
            BatteryEfficiency = 0.9,
            InverterEfficiency = 0.95,
            SystemVoltage = 48,
            SystemLifeYears = 25
        };

        // Sample house. Daily Wh per line (W × qty × h):
        //   LED bulb      9 × 6 × 5  =   270   night,      essential
        //   Ceiling fan  75 × 3 × 8  = 1,800   night,      essential, motor
        //   Refrigerator 120 × 1 × 24 = 2,880  continuous, essential, motor
        //   LED TV       80 × 1 × 4  =   320   night
        //   Rice cooker 600 × 1 × 1  =   600   daytime
        //   Aircon     1200 × 1 × 6  = 7,200   night,      motor
        private static List<ApplianceEntry> House() => new List<ApplianceEntry>
        {
            Entry("LED bulb", 9, 6, 5, UsagePeriod.Nighttime, essential: true),
            Entry("Ceiling fan", 75, 3, 8, UsagePeriod.Nighttime, essential: true, motor: true),
            Entry("Refrigerator", 120, 1, 24, UsagePeriod.Continuous, essential: true, motor: true),
            Entry("LED TV", 80, 1, 4, UsagePeriod.Nighttime),
            Entry("Rice cooker", 600, 1, 1, UsagePeriod.Daytime),
            Entry("Aircon", 1200, 1, 6, UsagePeriod.Nighttime, motor: true)
        };

        // The seeded sample catalog (Data/SeedData.cs).
        private static readonly Component Jinko580 = Item(1, ComponentType.Panel, "Jinko 580", 580, 7500m, 25);
        private static readonly Component Longi550 = Item(2, ComponentType.Panel, "LONGi 550", 550, 7000m, 25);
        private static readonly Component Trina450 = Item(3, ComponentType.Panel, "Trina 450", 450, 6200m, 25);
        private static readonly Component Pylontech = Item(4, ComponentType.Battery, "Pylontech 4.8 kWh", 4800, 68000m, 10, BatteryChemistry.LiFePO4, 48);
        private static readonly Component Deye5120 = Item(5, ComponentType.Battery, "Deye 5.12 kWh", 5120, 72000m, 10, BatteryChemistry.LiFePO4, 48);
        private static readonly Component LeadAcid = Item(6, ComponentType.Battery, "AGM 12 V 200 Ah", 2400, 16000m, 4, BatteryChemistry.LeadAcid, 12);
        private static readonly Component GridTie3k = Item(7, ComponentType.Inverter, "MIN 3000", 3000, 28000m, 10, configuration: ConfigurationType.GridTied);
        private static readonly Component GridTie5k = Item(8, ComponentType.Inverter, "MIN 5000", 5000, 36000m, 10, configuration: ConfigurationType.GridTied);
        private static readonly Component OffGrid5k = Item(9, ComponentType.Inverter, "SPF 5000", 5000, 40000m, 10, configuration: ConfigurationType.OffGrid);
        private static readonly Component OffGrid6k = Item(10, ComponentType.Inverter, "SPF 6000", 6000, 48000m, 10, configuration: ConfigurationType.OffGrid);
        private static readonly Component Hybrid5k = Item(11, ComponentType.Inverter, "SUN-5K", 5000, 62000m, 10, configuration: ConfigurationType.Hybrid);
        private static readonly Component Hybrid8k = Item(12, ComponentType.Inverter, "SUN-8K", 8000, 88000m, 10, configuration: ConfigurationType.Hybrid);

        // ---------- Load profile formulas ----------

        [Fact]
        public void ValidateLoads_RejectsNonFiniteWattsAndInvalidQuantities()
        {
            var appliances = new List<ApplianceEntry>
            {
                Entry("Invalid watts", double.PositiveInfinity, 1, 4, UsagePeriod.Daytime),
                Entry("Invalid quantity", 100, 0, 4, UsagePeriod.Daytime)
            };

            var error = Assert.Single(_sizing.ValidateLoads(appliances));
            Assert.Contains("Invalid watts", error);
            Assert.Contains("Invalid quantity", error);
        }

        [Fact]
        public void PanelCount_WhenCountExceedsIntegerRange_ReportsOverflow()
        {
            Assert.Throws<OverflowException>(() => _sizing.PanelCount(2_200_000_000d * 550, 550));
        }

        [Fact]
        public void ReadSnapshot_LeavesLegacyBlanksReadableAndReportsInvalidJson()
        {
            Assert.Empty(SizingRunService.ReadSnapshot("")!);
            Assert.Null(SizingRunService.ReadSnapshot("{"));
        }

        [Fact]
        public void ResultRequiresAnInverterAndABatteryForHybrid()
        {
            var result = new SizingResult { ConfigurationType = ConfigurationType.Hybrid, PanelComponentId = 1 };
            Assert.False(result.HasRequiredComponents());
            result.InverterComponentId = 2;
            Assert.False(result.HasRequiredComponents());
            result.BatteryComponentId = 3;
            Assert.True(result.HasRequiredComponents());
        }

        [Fact]
        public void DailyEnergyWh_SumsWattsTimesQuantityTimesHours()
        {
            // 270 + 1,800 + 2,880 + 320 + 600 + 7,200 = 13,070 Wh
            Assert.Equal(13070, _sizing.DailyEnergyWh(House()), 6);
        }

        [Fact]
        public void NightEnergyWh_CountsOnlyNighttimeAndContinuousEntries()
        {
            // Everything except the daytime rice cooker: 13,070 - 600 = 12,470 Wh
            Assert.Equal(12470, _sizing.NightEnergyWh(House()), 6);
        }

        [Fact]
        public void PeakDemandW_IsConnectedLoadTimesSimultaneityFactor()
        {
            // Connected: 54 + 225 + 120 + 80 + 600 + 1,200 = 2,279 W; × 0.75 = 1,709.25 W
            Assert.Equal(2279, _sizing.ConnectedLoadW(House()), 6);
            Assert.Equal(1709.25, _sizing.PeakDemandW(House(), P), 6);
        }

        [Fact]
        public void LargestMotorW_IsTheBiggestSingleMotor()
        {
            // Motors: fan 75 W, refrigerator 120 W, aircon 1,200 W -> 1,200 W
            Assert.Equal(1200, _sizing.LargestMotorW(House()), 6);
        }

        [Fact]
        public void LargestMotorW_IsZeroWithoutMotors()
        {
            var noMotors = new List<ApplianceEntry> { Entry("LED bulb", 9, 6, 5, UsagePeriod.Nighttime) };
            Assert.Equal(0, _sizing.LargestMotorW(noMotors), 6);
        }

        // ---------- Panel formulas ----------

        [Fact]
        public void ArrayWp_IsDailyEnergyOverPeakSunHoursTimesPerformanceRatio()
        {
            // 13,070 / (4.5 × 0.78) = 13,070 / 3.51 = 3,723.6467 Wp
            Assert.Equal(3723.6467, _sizing.ArrayWp(13070, P), 4);
        }

        [Fact]
        public void PanelCount_RoundsUpToWholePanels()
        {
            // 3,723.6467 / 580 = 6.42 -> 7 panels
            Assert.Equal(7, _sizing.PanelCount(3723.6467, 580));
        }

        [Fact]
        public void PanelCount_DoesNotAddAPanelForAFloatingPointArtefact()
        {
            // Exactly 3 panels' worth, plus a rounding error far below one watt -> still 3
            Assert.Equal(3, _sizing.PanelCount(1740.0000000001, 580));
        }

        // ---------- Battery formulas ----------

        [Fact]
        public void DepthOfDischarge_IsChosenByChemistry()
        {
            Assert.Equal(0.8, P.DepthOfDischargeFor(BatteryChemistry.LiFePO4));
            Assert.Equal(0.5, P.DepthOfDischargeFor(BatteryChemistry.LeadAcid));
            // Unknown chemistry uses the more cautious lead-acid value
            Assert.Equal(0.5, P.DepthOfDischargeFor(null));
        }

        [Fact]
        public void BatteryWh_OffGrid_UsesNightEnergyTimesDaysOfAutonomy()
        {
            // Energy: 12,470 × 1 day = 12,470 Wh
            // LiFePO4: 12,470 / (0.8 × 0.9 × 0.95) = 12,470 / 0.684 = 18,230.9942 Wh
            var energy = _sizing.OffGridBatteryEnergyWh(12470, P);
            Assert.Equal(12470, energy, 6);
            Assert.Equal(18230.9942, _sizing.BatteryWh(energy, 0.8, P), 4);
        }

        [Fact]
        public void BatteryWh_LeadAcid_NeedsMoreCapacityBecauseOfLowerDoD()
        {
            // 12,470 / (0.5 × 0.9 × 0.95) = 12,470 / 0.4275 = 29,169.5906 Wh
            Assert.Equal(29169.5906, _sizing.BatteryWh(12470, 0.5, P), 4);
        }

        [Fact]
        public void BatteryWh_Hybrid_CoversEssentialLoadForBackupHours()
        {
            // Essential: bulbs 54 + fans 225 + refrigerator 120 = 399 W; × 0.75 = 299.25 W
            // Energy for 4 h: 299.25 × 4 = 1,197 Wh; battery: 1,197 / 0.684 = 1,750 Wh
            var essential = _sizing.EssentialLoadW(House(), P);
            Assert.Equal(299.25, essential, 6);
            var energy = _sizing.HybridBatteryEnergyWh(essential, 4);
            Assert.Equal(1197, energy, 6);
            Assert.Equal(1750, _sizing.BatteryWh(energy, 0.8, P), 4);
        }

        [Fact]
        public void BatteryAh_IsBatteryWhOverSystemVoltage()
        {
            // 18,230.9942 / 48 = 379.8124 Ah
            Assert.Equal(379.8124, _sizing.BatteryAh(18230.9942, P), 4);
        }

        [Fact]
        public void BatteryUnitsInSeries_MatchesTheSystemVoltage()
        {
            // 48 V system: four 12 V units in series, one 48 V unit
            Assert.Equal(4, _sizing.BatteryUnitsInSeries(LeadAcid, P));
            Assert.Equal(1, _sizing.BatteryUnitsInSeries(Pylontech, P));
        }

        [Fact]
        public void BatteryCount_RoundsUpToWholeSeriesStrings()
        {
            // Pylontech: 18,230.99 / 4,800 = 3.80 -> 4 units
            Assert.Equal(4, _sizing.BatteryCount(18230.9942, Pylontech, P));
            // Lead-acid: a string is 4 × 2,400 = 9,600 Wh; 29,169.59 / 9,600 = 3.04 -> 4 strings = 16 units
            Assert.Equal(16, _sizing.BatteryCount(29169.5906, LeadAcid, P));
            // No energy needed -> no batteries
            Assert.Equal(0, _sizing.BatteryCount(0, Pylontech, P));
        }

        // ---------- Inverter formula ----------

        [Fact]
        public void InverterW_UsesMotorSurgeWhenItIsLarger()
        {
            // Demand: 1,709.25 × 1.25 = 2,136.5625 W; surge: 1,200 × 3 = 3,600 W -> 3,600 W
            Assert.Equal(3600, _sizing.InverterW(1709.25, 1200, P), 6);
        }

        [Fact]
        public void InverterW_UsesDemandTimesSafetyMarginWhenItIsLarger()
        {
            // Demand: 1,709.25 × 1.25 = 2,136.5625 W; small motor surge: 75 × 3 = 225 W -> 2,136.5625 W
            Assert.Equal(2136.5625, _sizing.InverterW(1709.25, 75, P), 6);
        }

        // ---------- Lifetime cost ----------

        [Fact]
        public void PurchasesOverLife_CountsReplacements()
        {
            // 25-year life: 10-year battery bought 3×, 4-year battery 7×, 25-year panel once
            Assert.Equal(3, _sizing.PurchasesOverLife(Pylontech, P));
            Assert.Equal(7, _sizing.PurchasesOverLife(LeadAcid, P));
            Assert.Equal(1, _sizing.PurchasesOverLife(Jinko580, P));
        }

        [Fact]
        public void LifetimeCost_IsPriceTimesCountTimesPurchases()
        {
            // 4 × ₱68,000 × 3 = ₱816,000
            Assert.Equal(816000m, _sizing.LifetimeCost(Pylontech, 4, P));
        }

        // ---------- Whole sizing per setup ----------

        [Fact]
        public void Size_OffGrid_PicksTheLowestLifetimeCostComponents()
        {
            var result = _sizing.Size(Request(ConfigurationType.OffGrid));

            // Panels for 3,723.65 Wp (all 25-year life, bought once):
            //   Jinko 580: 7 × 7,500 = 52,500; LONGi 550: 7 × 7,000 = 49,000; Trina 450: 9 × 6,200 = 55,800
            Assert.Same(Longi550, result.Panel);
            Assert.Equal(7, result.PanelCount);
            Assert.Equal(3850, result.InstalledArrayWp, 6); // 7 × 550

            // Batteries over 25 years:
            //   Pylontech: 4 × 68,000 × 3 = 816,000; Deye: 4 × 72,000 × 3 = 864,000;
            //   lead-acid: 16 × 16,000 × 7 = 1,792,000
            Assert.Same(Pylontech, result.Battery);
            Assert.Equal(4, result.BatteryCount);
            Assert.Equal(18230.9942, result.BatteryWh, 4);
            Assert.Equal(19200, result.InstalledBatteryWh, 6); // 4 × 4,800
            Assert.Equal(0.8, result.DepthOfDischarge);

            // Inverter needs 3,600 W: SPF 5000 (40,000 × 3) beats SPF 6000 (48,000 × 3)
            Assert.Same(OffGrid5k, result.Inverter);
            Assert.Empty(result.Warnings);
        }

        [Fact]
        public void Size_GridTied_HasNoBatteryAndSkipsTooSmallInverters()
        {
            var result = _sizing.Size(Request(ConfigurationType.GridTied));

            Assert.Null(result.Battery);
            Assert.Equal(0, result.BatteryCount);
            Assert.Equal(0, result.BatteryWh);
            // 3,000 W is below the 3,600 W needed, so the 5,000 W model is chosen
            Assert.Same(GridTie5k, result.Inverter);
        }

        [Fact]
        public void Size_Hybrid_SizesTheBatteryForEssentialAppliances()
        {
            var result = _sizing.Size(Request(ConfigurationType.Hybrid, backupHours: 4));

            // 1,750 Wh needed: one Pylontech (4,800 Wh) is the cheapest way to cover it
            Assert.True(result.IsApplicable);
            Assert.Equal(299.25, result.EssentialLoadW, 6);
            Assert.Equal(1750, result.BatteryWh, 4);
            Assert.Same(Pylontech, result.Battery);
            Assert.Equal(1, result.BatteryCount);
            Assert.Same(Hybrid5k, result.Inverter);
        }

        [Fact]
        public void Size_Hybrid_IsNotApplicableWhenBrownoutsAreRare()
        {
            var result = _sizing.Size(Request(ConfigurationType.Hybrid, backupHours: 0));

            Assert.False(result.IsApplicable);
            Assert.Contains("rare", result.NotApplicableReason);
        }

        [Fact]
        public void Size_Hybrid_IsNotApplicableWithoutEssentialAppliances()
        {
            var appliances = House();
            appliances.ForEach(a => a.IsCritical = false);

            var result = _sizing.Size(Request(ConfigurationType.Hybrid, backupHours: 4, appliances: appliances));

            Assert.False(result.IsApplicable);
            Assert.Contains("essential", result.NotApplicableReason);
        }

        [Fact]
        public void Size_EachSetupProducesADistinctResult()
        {
            // SRS-FR-04: grid-tied, hybrid, and off-grid differ for the same load profile
            var gridTied = _sizing.Size(Request(ConfigurationType.GridTied));
            var hybrid = _sizing.Size(Request(ConfigurationType.Hybrid, backupHours: 4));
            var offGrid = _sizing.Size(Request(ConfigurationType.OffGrid));

            Assert.Equal(0, gridTied.BatteryWh);
            Assert.Equal(1750, hybrid.BatteryWh, 4);
            Assert.Equal(18230.9942, offGrid.BatteryWh, 4);
            Assert.NotSame(gridTied.Inverter, hybrid.Inverter);
            Assert.NotSame(hybrid.Inverter, offGrid.Inverter);
        }

        [Fact]
        public void Size_UsesTheOwnersPanelChoiceWhenGiven()
        {
            var result = _sizing.Size(Request(ConfigurationType.GridTied, preferredPanelId: Jinko580.Id));

            Assert.Same(Jinko580, result.Panel);
            Assert.Equal(7, result.PanelCount); // 3,723.65 / 580 = 6.42 -> 7
        }

        [Fact]
        public void Size_WarnsWhenNoInverterIsLargeEnough()
        {
            var bigLoad = House();
            bigLoad.Add(Entry("Water pump (3 HP)", 2500, 1, 1, UsagePeriod.Daytime, motor: true)); // surge 2,500 × 3 = 7,500 W

            var result = _sizing.Size(Request(ConfigurationType.OffGrid, appliances: bigLoad));

            Assert.Equal(7500, result.InverterW, 6);
            Assert.Null(result.Inverter); // the largest off-grid inverter is 6,000 W
            Assert.Contains(result.Warnings, w => w.Contains("large enough"));
        }

        [Fact]
        public void ApplicableConfigurations_OffGridOnlyWithoutAGridConnection()
        {
            Assert.Equal(new[] { ConfigurationType.OffGrid }, SizingService.ApplicableConfigurations(false));
            Assert.Equal(3, SizingService.ApplicableConfigurations(true).Count);
        }

        // ---------- Validation rules ----------

        [Fact]
        public void ValidateLoads_RejectsAnEmptyProfile()
        {
            var errors = _sizing.ValidateLoads(new List<ApplianceEntry>());
            Assert.Single(errors);
        }

        [Fact]
        public void ValidateLoads_NamesAppliancesMissingWattsOrHours()
        {
            var appliances = House();
            appliances.Add(new ApplianceEntry { Name = "Water dispenser", Quantity = 1, UsagePeriod = UsagePeriod.Continuous });

            var errors = _sizing.ValidateLoads(appliances);

            Assert.Single(errors);
            Assert.Contains("Water dispenser", errors[0]);
        }

        [Fact]
        public void ValidateLoads_AcceptsACompleteProfile()
        {
            Assert.Empty(_sizing.ValidateLoads(House()));
        }

        [Fact]
        public void ValidateLoads_RejectsHoursOutsideZeroTo24()
        {
            var appliances = new List<ApplianceEntry> { Entry("Fan", 75, 1, 25, UsagePeriod.Daytime) };
            Assert.Contains(_sizing.ValidateLoads(appliances), e => e.Contains("between 0 and 24"));
        }

        // ---------- Bill deviation ----------

        [Fact]
        public void CompareWithBill_WarnsWhenDeviationExceedsThreshold()
        {
            // October 2026 has 31 days: 13,070 Wh × 31 / 1,000 = 405.17 kWh
            // Bill 300 kWh: |405.17 - 300| / 300 = 35.06 % > 20 % -> warning
            var bill = new BillRecord { MonthYear = new DateTime(2026, 10, 1), KwhConsumed = 300 };

            var comparison = _sizing.CompareWithBill(13070, bill, 20m);

            Assert.Equal(405.17, comparison.ComputedKwh, 2);
            Assert.Equal(35.06, comparison.DeviationPercent, 2);
            Assert.True(comparison.ExceedsThreshold);
        }

        [Fact]
        public void CompareWithBill_NoWarningWithinThreshold()
        {
            // |405.17 - 400| / 400 = 1.29 % <= 20 %
            var bill = new BillRecord { MonthYear = new DateTime(2026, 10, 1), KwhConsumed = 400 };
            Assert.False(_sizing.CompareWithBill(13070, bill, 20m).ExceedsThreshold);
        }

        // ---------- Parameters ----------

        [Fact]
        public void SizingParameters_FromValues_ListsMissingKeys()
        {
            var values = SizingParameters.RequiredKeys.ToDictionary(k => k, _ => 1m);
            values.Remove(ParameterKeys.PeakSunHours);

            var ex = Assert.Throws<InvalidOperationException>(() => SizingParameters.FromValues(values));
            Assert.Contains(ParameterKeys.PeakSunHours, ex.Message);
        }

        [Fact]
        public void SizingParameters_FromValues_ReadsEachKey()
        {
            var values = SizingParameters.RequiredKeys.ToDictionary(k => k, _ => 1m);
            values[ParameterKeys.PeakSunHours] = 4.5m;

            Assert.Equal(4.5, SizingParameters.FromValues(values).PeakSunHours);
        }

        // ---------- Performance (SRS-NFR-01) ----------

        [Fact]
        public void Size_FiftyAppliancesFinishesWellUnderThreeSeconds()
        {
            var many = Enumerable.Range(1, 50)
                .Select(i => Entry($"Appliance {i}", 100 + i, 1, 4, (UsagePeriod)(i % 3), essential: i % 2 == 0, motor: i % 5 == 0))
                .ToList();

            var watch = Stopwatch.StartNew();
            foreach (var configuration in SizingService.ApplicableConfigurations(true))
            {
                _sizing.Size(Request(configuration, backupHours: 4, appliances: many));
            }
            watch.Stop();

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"Took {watch.Elapsed.TotalMilliseconds} ms");
        }

        // ---------- Helpers ----------

        private static SizingRequest Request(ConfigurationType configuration, double backupHours = 0,
            List<ApplianceEntry>? appliances = null, int? preferredPanelId = null)
        {
            return new SizingRequest
            {
                Configuration = configuration,
                Appliances = appliances ?? House(),
                BackupHours = backupHours,
                Parameters = P,
                Panels = new[] { Jinko580, Longi550, Trina450 },
                Batteries = new[] { Pylontech, Deye5120, LeadAcid },
                Inverters = new[] { GridTie3k, GridTie5k, OffGrid5k, OffGrid6k, Hybrid5k, Hybrid8k },
                PreferredPanelId = preferredPanelId
            };
        }

        private static ApplianceEntry Entry(string name, double watts, int quantity, double hours, UsagePeriod period,
            bool essential = false, bool motor = false)
        {
            return new ApplianceEntry
            {
                Name = name, Watts = watts, Quantity = quantity, HoursPerDay = hours,
                UsagePeriod = period, IsCritical = essential, IsMotorLoad = motor
            };
        }

        private static Component Item(int id, ComponentType type, string model, double rating, decimal price, int life,
            BatteryChemistry? chemistry = null, double? nominalVoltage = null, ConfigurationType? configuration = null)
        {
            return new Component
            {
                Id = id, Type = type, Brand = "Test", Model = model, RatingValue = rating, UnitPrice = price,
                ExpectedLifeYears = life, IsActive = true, Chemistry = chemistry, NominalVoltage = nominalVoltage,
                SupportedConfiguration = configuration
            };
        }
    }
}
