using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SolarFit.Models
{
    // Every price a component has had, so old results can be explained after a price change.
    public class PriceHistory
    {
        public int Id { get; set; }

        public int ComponentId { get; set; }
        public Component? Component { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Unit Price")]
        public decimal UnitPrice { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Effective Date")]
        public DateTime EffectiveDate { get; set; }
    }
}
