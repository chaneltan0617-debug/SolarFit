using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SolarFit.Models
{
    public static class EnumExtensions
    {
        // Returns the [Display(Name = ...)] text of an enum value, e.g. GridTied -> "Grid-tied".
        public static string GetDisplayName(this Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
        }
    }
}
