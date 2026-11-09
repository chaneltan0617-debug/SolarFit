using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SolarFit.Models
{
    // A utility's retail rate and net-metering export credit from a given date.
    // The newest row (by EffectiveDate) for a utility is the one in force.
    public class ElectricityRate
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Utility")]
        public string UtilityName { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,4)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Retail Rate (per kWh)")]
        public decimal RetailRatePerKwh { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Export Credit (per kWh)")]
        public decimal ExportCreditPerKwh { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Effective Date")]
        public DateTime EffectiveDate { get; set; }
    }
}
