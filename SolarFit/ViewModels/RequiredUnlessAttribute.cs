using System.ComponentModel.DataAnnotations;

namespace SolarFit.ViewModels
{
    // Like [Required], but skipped when another bool property on the same model is true.
    // Example: [RequiredUnless(nameof(NoGridConnection))] on UtilityName means "a provider is
    // required unless the owner ticked 'We have no electricity connection'".
    // It is a property attribute (not IValidatableObject.Validate), so its message appears
    // together with the other field errors instead of only after they are fixed.
    [AttributeUsage(AttributeTargets.Property)]
    public class RequiredUnlessAttribute : ValidationAttribute
    {
        private readonly string _otherProperty;

        public RequiredUnlessAttribute(string otherProperty)
        {
            _otherProperty = otherProperty;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var other = validationContext.ObjectType.GetProperty(_otherProperty)?
                .GetValue(validationContext.ObjectInstance);
            if (other is true)
            {
                return ValidationResult.Success;
            }

            var isMissing = value == null || (value is string text && string.IsNullOrWhiteSpace(text));
            return isMissing
                ? new ValidationResult(ErrorMessage, new[] { validationContext.MemberName! })
                : ValidationResult.Success;
        }
    }
}
