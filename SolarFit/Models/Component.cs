using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SolarFit.Models
{
    // A catalog item: a panel, battery, or inverter model with its rating and price.
    public class Component
    {
        public int Id { get; set; }

        public ComponentType Type { get; set; }

        [Required]
        [StringLength(60)]
        public string Brand { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string Model { get; set; } = string.Empty;

        // Panel = watts-peak (Wp) per panel, Battery = watt-hours (Wh) per unit,
        // Inverter = continuous output in watts (W). See RatingUnit.
        [Range(0.01, double.MaxValue, ErrorMessage = "Rating must be greater than 0.")]
        [Display(Name = "Rating")]
        public double RatingValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Unit Price")]
        public decimal UnitPrice { get; set; }

        [Range(1, 50)]
        [Display(Name = "Expected Life (years)")]
        public int ExpectedLifeYears { get; set; }

        // Inactive items stay in old results but can't be chosen for new assessments.
        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Batteries only: chemistry selects DoD_LeadAcid or DoD_LiFePO4.
        public BatteryChemistry? Chemistry { get; set; }

        // Batteries only: e.g. 12 V units are wired in sets of four for a 48 V system.
        [Range(0.1, double.MaxValue)]
        [Display(Name = "Nominal Voltage")]
        public double? NominalVoltage { get; set; }

        // Inverters only: grid-tie, off-grid, and hybrid inverters are different products.
        [Display(Name = "Inverter For")]
        public ConfigurationType? SupportedConfiguration { get; set; }

        public ICollection<PriceHistory> PriceHistory { get; set; } = new List<PriceHistory>();

        [NotMapped]
        public string RatingUnit => Type switch
        {
            ComponentType.Panel => "Wp",
            ComponentType.Battery => "Wh",
            _ => "W"
        };
    }
}
