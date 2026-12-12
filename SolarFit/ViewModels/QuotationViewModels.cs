using System.ComponentModel.DataAnnotations;
using SolarFit.Models;

namespace SolarFit.ViewModels;

public sealed class QuotationPageViewModel
{
    public int AssessmentId { get; init; }
    public string AssessmentName { get; init; } = string.Empty;
    public bool CanSubmit { get; init; }
    public QuotationInput Quote { get; init; } = new();
    public IReadOnlyList<Quotation> Quotations { get; init; } = Array.Empty<Quotation>();
}

public sealed class QuotationInput
{
    [Required, EnumDataType(typeof(ConfigurationType))]
    public ConfigurationType? Configuration { get; set; }

    [Required, Range(0.01, double.MaxValue)]
    [Display(Name = "Solar array size (kWp)")]
    public double? ArrayKwp { get; set; }

    [Range(0.01, double.MaxValue)]
    [Display(Name = "Battery capacity (kWh)")]
    public double? BatteryKwh { get; set; }

    [Required, Range(0.01, double.MaxValue)]
    [Display(Name = "Inverter rating (kW)")]
    public double? InverterKw { get; set; }

    [Required, Range(typeof(decimal), "0.01", "9999999999999999.99")]
    [Display(Name = "Total price (₱)")]
    public decimal? TotalPrice { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Valid until")]
    public DateTime? ValidUntil { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}
