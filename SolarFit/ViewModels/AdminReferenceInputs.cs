using System.ComponentModel.DataAnnotations;

namespace SolarFit.ViewModels
{
    public class ComponentPriceInput
    {
        [Required]
        [Range(typeof(decimal), "0", "9999999999999999.99")]
        [Display(Name = "Unit price (₱)")]
        public decimal? UnitPrice { get; set; }

        [StringLength(120)]
        [Display(Name = "Supplier")]
        public string? SupplierName { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Quote date")]
        public DateTime? QuoteDate { get; set; }

        [StringLength(500)]
        [Display(Name = "Quote reference or listing URL")]
        public string? SourceReference { get; set; }

        [Display(Name = "Available for new selections")]
        public bool IsActive { get; set; }
    }

    public class ElectricityRateInput
    {
        [Required]
        [Range(typeof(decimal), "0", "99999999999999.9999")]
        [Display(Name = "Retail rate (₱/kWh)")]
        public decimal? RetailRate { get; set; }

        [Required]
        [Range(typeof(decimal), "0", "99999999999999.9999")]
        [Display(Name = "Export credit (₱/kWh)")]
        public decimal? ExportCredit { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Effective date")]
        public DateTime? EffectiveDate { get; set; }
    }

    public class ParameterInput
    {
        [Required]
        [Range(typeof(decimal), "0", "999999.999999")]
        public decimal? Value { get; set; }

        [StringLength(300)]
        [Display(Name = "Explanation and source")]
        public string? Description { get; set; }
    }

    public class ApplianceReferenceInput
    {
        [Required]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [Range(0.1, 1000000)]
        [Display(Name = "Typical power (W)")]
        public double? TypicalWatts { get; set; }

        [Display(Name = "Has a motor or compressor")]
        public bool IsMotorLoad { get; set; }
    }
}
