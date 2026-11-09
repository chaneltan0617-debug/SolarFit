using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SolarFit.Models
{
    // An optional electricity bill, used to warn when the encoded load profile differs
    // from actual consumption by more than BillDeviationThreshold.
    [Index(nameof(AssessmentId), nameof(MonthYear), IsUnique = true)]
    public class BillRecord
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public Assessment? Assessment { get; set; }

        // Stored as the first day of the billing month.
        [DataType(DataType.Date)]
        [Display(Name = "Billing Month")]
        public DateTime MonthYear { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "kWh Consumed")]
        public double KwhConsumed { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        [Display(Name = "Amount Paid")]
        public decimal AmountPaid { get; set; }
    }
}
