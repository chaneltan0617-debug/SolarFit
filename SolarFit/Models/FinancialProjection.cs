using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SolarFit.Models
{
    // One year of the financial projection for a sizing result.
    // Linked to SizingResult (not Assessment) so each configuration has its own projection.
    public class FinancialProjection
    {
        public int Id { get; set; }

        public int SizingResultId { get; set; }
        public SizingResult? SizingResult { get; set; }

        public int Year { get; set; }

        [Display(Name = "Generation (kWh)")]
        public double GenerationKwh { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Savings { get; set; }

        // Maintenance plus any component replacement that falls in this year.
        [Column(TypeName = "decimal(18,2)")]
        public decimal Costs { get; set; }

        // Cumulative savings minus total cost so far; payback is the first year this is above 0.
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Cumulative Position")]
        public decimal CumulativePosition { get; set; }
    }
}
