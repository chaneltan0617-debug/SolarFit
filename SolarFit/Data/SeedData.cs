using SolarFit.Models;

namespace SolarFit.Data
{
    // Starting reference data inserted on first run. All values are SAMPLE Philippine values
    // for development and demonstration; the administrator replaces them with cited sources
    // and supplier quotes from the Admin pages, without changing code.
    public static class SeedData
    {
        private static readonly DateTime SeedDate = new DateTime(2026, 11, 1);

        private const string Sample = " Sample value; replace with a cited source.";

        public static List<SystemParameter> Parameters()
        {
            return new List<SystemParameter>
            {
                Param(ParameterKeys.PeakSunHours, 4.5m, "h/day",
                    "Average daily peak sun hours (kWh/m² per day) at the site, e.g. from the Global Solar Atlas or PAGASA." + Sample),
                Param(ParameterKeys.PerformanceRatio, 0.78m, "fraction",
                    "Share of rated panel output actually delivered after temperature, wiring, soiling, and inverter losses." + Sample),
                Param(ParameterKeys.SimultaneityFactor, 0.75m, "fraction",
                    "Share of the total connected load assumed to run at the same moment, used for peak demand." + Sample),
                Param(ParameterKeys.InverterSafetyMargin, 1.25m, "×",
                    "Multiplier on peak demand when sizing the inverter's continuous rating." + Sample),
                Param(ParameterKeys.SurgeFactor, 3m, "×",
                    "Motor starting surge relative to running watts; the inverter must cover the largest motor load times this factor." + Sample),
                Param(ParameterKeys.DaysOfAutonomy, 1m, "days",
                    "Days the battery must supply the night load without solar recharge." + Sample),
                Param(ParameterKeys.DoDLeadAcid, 0.5m, "fraction",
                    "Usable depth of discharge for lead-acid batteries." + Sample),
                Param(ParameterKeys.DoDLiFePO4, 0.8m, "fraction",
                    "Usable depth of discharge for LiFePO4 batteries." + Sample),
                Param(ParameterKeys.BatteryEfficiency, 0.9m, "fraction",
                    "Battery round-trip efficiency." + Sample),
                Param(ParameterKeys.InverterEfficiency, 0.95m, "fraction",
                    "Inverter efficiency when supplying loads from the battery." + Sample),
                Param(ParameterKeys.SystemVoltage, 48m, "V",
                    "DC battery bank voltage, used to convert Wh to Ah." + Sample),
                Param(ParameterKeys.AnnualDegradation, 0.5m, "%/year",
                    "Yearly loss of panel output." + Sample),
                Param(ParameterKeys.RateEscalation, 3m, "%/year",
                    "Yearly increase in electricity rates applied in the financial projection." + Sample),
                Param(ParameterKeys.MaintenancePercent, 1m, "%/year",
                    "Yearly maintenance cost as a percent of the initial system cost." + Sample),
                Param(ParameterKeys.InstallationCostPercent, 20m, "%",
                    "Installation, mounting, wiring, and protection devices as a percent of equipment cost." + Sample),
                Param(ParameterKeys.BillDeviationThreshold, 20m, "%",
                    "Warn when computed monthly kWh differs from an entered bill by more than this percent." + Sample),
                Param(ParameterKeys.SystemLifeYears, 25m, "years",
                    "Number of years the financial projection covers." + Sample),
                Param(ParameterKeys.BackupHoursSometimes, 4m, "h",
                    "Battery backup for essential appliances when the owner says brownouts happen 'sometimes - a few hours'." + Sample),
                Param(ParameterKeys.BackupHoursOften, 12m, "h",
                    "Battery backup for essential appliances when the owner says brownouts happen 'often - half a day or longer'." + Sample),
                Param(ParameterKeys.ContinuousDaytimeShare, 0.5m, "fraction",
                    "Share of a 'day and night' appliance's energy used while the sun is up, for the savings estimate." + Sample)
            };
        }

        public static List<ApplianceReference> Appliances()
        {
            return new List<ApplianceReference>
            {
                Appliance("LED bulb", 9, "Lighting", false),
                Appliance("LED tube light (T8)", 18, "Lighting", false),
                Appliance("Electric fan (stand)", 55, "Cooling", true),
                Appliance("Ceiling fan", 75, "Cooling", true),
                Appliance("Window-type aircon (1 HP)", 900, "Cooling", true),
                Appliance("Split-type inverter aircon (1.5 HP)", 1200, "Cooling", true),
                Appliance("Refrigerator (inverter, 7-9 cu ft)", 120, "Kitchen", true),
                Appliance("Chest freezer", 150, "Kitchen", true),
                Appliance("Rice cooker", 600, "Kitchen", false),
                Appliance("Microwave oven", 1000, "Kitchen", false),
                Appliance("Electric kettle", 1500, "Kitchen", false),
                Appliance("Induction cooker", 2000, "Kitchen", false),
                Appliance("Water dispenser (hot and cold)", 500, "Kitchen", false),
                Appliance("LED TV (43 in)", 80, "Entertainment and office", false),
                Appliance("Wi-Fi router", 12, "Entertainment and office", false),
                Appliance("Desktop computer", 200, "Entertainment and office", false),
                Appliance("Laptop", 60, "Entertainment and office", false),
                Appliance("Phone charger", 10, "Entertainment and office", false),
                Appliance("Printer", 30, "Entertainment and office", false),
                Appliance("Washing machine", 500, "Laundry and cleaning", true),
                Appliance("Flat iron", 1000, "Laundry and cleaning", false),
                Appliance("Vacuum cleaner", 1200, "Laundry and cleaning", true),
                Appliance("Water pump (0.5 HP)", 400, "Water", true),
                Appliance("Electric shower heater", 3500, "Water", false),
                Appliance("Display chiller (sari-sari store)", 300, "Small business", true),
                Appliance("CCTV system (4 cameras)", 40, "Small business", false)
            };
        }

        public static List<Component> Components()
        {
            return new List<Component>
            {
                Panel("Jinko Solar", "Tiger Neo 580 Wp", 580, 7500m),
                Panel("LONGi", "Hi-MO 6 550 Wp", 550, 7000m),
                Panel("Trina Solar", "Vertex S+ 450 Wp", 450, 6200m),

                Battery("Pylontech", "US5000 48 V 100 Ah", 4800, BatteryChemistry.LiFePO4, 48, 68000m, 10),
                Battery("Deye", "SE-G5.1 Pro 48 V 100 Ah", 5120, BatteryChemistry.LiFePO4, 48, 72000m, 10),
                Battery("Generic", "Deep-cycle AGM 12 V 200 Ah", 2400, BatteryChemistry.LeadAcid, 12, 16000m, 4),

                Inverter("Growatt", "MIN 3000TL-X", 3000, ConfigurationType.GridTied, 28000m),
                Inverter("Growatt", "MIN 5000TL-X", 5000, ConfigurationType.GridTied, 36000m),
                Inverter("Growatt", "SPF 5000 ES", 5000, ConfigurationType.OffGrid, 40000m),
                Inverter("Growatt", "SPF 6000 ES Plus", 6000, ConfigurationType.OffGrid, 48000m),
                Inverter("Deye", "SUN-5K-SG04LP1", 5000, ConfigurationType.Hybrid, 62000m),
                Inverter("Deye", "SUN-8K-SG01LP1", 8000, ConfigurationType.Hybrid, 88000m)
            };
        }

        // The example home shown on the landing page (the same house the unit tests use).
        // SolarFit sizes it live with the current catalog and parameters, so the example always
        // matches what the app would really produce.
        public const string SampleUtilityName = "Meralco";

        public static List<ApplianceEntry> SampleHome()
        {
            return new List<ApplianceEntry>
            {
                SampleAppliance("LED bulb", 9, 6, 5, UsagePeriod.Nighttime, essential: true, motor: false),
                SampleAppliance("Ceiling fan", 75, 3, 8, UsagePeriod.Nighttime, essential: true, motor: true),
                SampleAppliance("Refrigerator", 120, 1, 24, UsagePeriod.Continuous, essential: true, motor: true),
                SampleAppliance("LED TV", 80, 1, 4, UsagePeriod.Nighttime, essential: false, motor: false),
                SampleAppliance("Rice cooker", 600, 1, 1, UsagePeriod.Daytime, essential: false, motor: false),
                SampleAppliance("Aircon", 1200, 1, 6, UsagePeriod.Nighttime, essential: false, motor: true)
            };
        }

        private static ApplianceEntry SampleAppliance(string name, double watts, int quantity, double hours,
            UsagePeriod period, bool essential, bool motor)
        {
            return new ApplianceEntry
            {
                Name = name, Watts = watts, Quantity = quantity, HoursPerDay = hours,
                UsagePeriod = period, IsCritical = essential, IsMotorLoad = motor
            };
        }

        public static List<ElectricityRate> Rates()
        {
            return new List<ElectricityRate>
            {
                Rate("Meralco", 12.50m, 6.50m),
                Rate("Visayan Electric (VECO)", 11.20m, 6.10m),
                Rate("Davao Light", 10.40m, 5.60m)
            };
        }

        private static SystemParameter Param(string key, decimal value, string unit, string description)
        {
            return new SystemParameter { Key = key, Value = value, Unit = unit, Description = description };
        }

        private static ApplianceReference Appliance(string name, double watts, string category, bool isMotor)
        {
            return new ApplianceReference { Name = name, TypicalWatts = watts, Category = category, IsMotorLoad = isMotor };
        }

        private static Component Panel(string brand, string model, double wattsPeak, decimal price)
        {
            return WithPrice(new Component
            {
                Type = ComponentType.Panel, Brand = brand, Model = model,
                RatingValue = wattsPeak, UnitPrice = price, ExpectedLifeYears = 25
            });
        }

        private static Component Battery(string brand, string model, double wattHours, BatteryChemistry chemistry,
            double nominalVoltage, decimal price, int lifeYears)
        {
            return WithPrice(new Component
            {
                Type = ComponentType.Battery, Brand = brand, Model = model, RatingValue = wattHours,
                Chemistry = chemistry, NominalVoltage = nominalVoltage, UnitPrice = price, ExpectedLifeYears = lifeYears
            });
        }

        private static Component Inverter(string brand, string model, double watts, ConfigurationType configuration, decimal price)
        {
            return WithPrice(new Component
            {
                Type = ComponentType.Inverter, Brand = brand, Model = model, RatingValue = watts,
                SupportedConfiguration = configuration, UnitPrice = price, ExpectedLifeYears = 10
            });
        }

        // Each seeded component starts with one PriceHistory row matching its current price.
        private static Component WithPrice(Component component)
        {
            component.PriceHistory.Add(new PriceHistory { UnitPrice = component.UnitPrice, EffectiveDate = SeedDate });
            return component;
        }

        private static ElectricityRate Rate(string utility, decimal retail, decimal exportCredit)
        {
            return new ElectricityRate
            {
                UtilityName = utility, RetailRatePerKwh = retail, ExportCreditPerKwh = exportCredit, EffectiveDate = SeedDate
            };
        }
    }
}
