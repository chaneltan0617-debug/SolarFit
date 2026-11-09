namespace SolarFit.Models
{
    // The SystemParameter keys, as constants so code can't misspell them.
    // These are names only; the values live in the database.
    public static class ParameterKeys
    {
        public const string PeakSunHours = "PeakSunHours";
        public const string PerformanceRatio = "PerformanceRatio";
        public const string SimultaneityFactor = "SimultaneityFactor";
        public const string InverterSafetyMargin = "InverterSafetyMargin";
        public const string SurgeFactor = "SurgeFactor";
        public const string DaysOfAutonomy = "DaysOfAutonomy";
        public const string DoDLeadAcid = "DoD_LeadAcid";
        public const string DoDLiFePO4 = "DoD_LiFePO4";
        public const string BatteryEfficiency = "BatteryEfficiency";
        public const string InverterEfficiency = "InverterEfficiency";
        public const string SystemVoltage = "SystemVoltage";
        public const string AnnualDegradation = "AnnualDegradation";
        public const string RateEscalation = "RateEscalation";
        public const string MaintenancePercent = "MaintenancePercent";
        public const string InstallationCostPercent = "InstallationCostPercent";
        public const string BillDeviationThreshold = "BillDeviationThreshold";
        public const string SystemLifeYears = "SystemLifeYears";
        public const string BackupHoursSometimes = "BackupHoursSometimes";
        public const string BackupHoursOften = "BackupHoursOften";
        public const string ContinuousDaytimeShare = "ContinuousDaytimeShare";
    }
}
