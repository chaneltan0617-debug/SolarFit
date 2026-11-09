using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SolarFit.Models
{
    // An engineering or financial constant (peak sun hours, depth of discharge, ...).
    // No such number is written in code; the services read these rows at computation time.
    [Index(nameof(Key), IsUnique = true)]
    public class SystemParameter
    {
        public int Id { get; set; }

        // One of the names in ParameterKeys.
        [Required]
        [StringLength(50)]
        public string Key { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,6)")]
        public decimal Value { get; set; }

        [StringLength(20)]
        public string Unit { get; set; } = string.Empty;

        [StringLength(300)]
        public string Description { get; set; } = string.Empty;
    }
}
