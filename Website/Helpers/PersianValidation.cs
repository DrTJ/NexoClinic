using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace RoyaClinic.Website.Helpers
{
    /// <summary>Gives the standard form checks a Persian message where the model has none of its own.</summary>
    public class PersianValidation : IValidationMetadataProvider
    {
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            // The browser check for numbers and dates is otherwise made later, with an English message.
            var type = context.Key.ModelType;
            if (context.Key.MetadataKind == ModelMetadataKind.Property && type.IsValueType && type != typeof(bool) && Nullable.GetUnderlyingType(type) == null
                && !context.ValidationMetadata.ValidatorMetadata.OfType<RequiredAttribute>().Any())
            {
                context.ValidationMetadata.ValidatorMetadata.Add(new RequiredAttribute());
            }
            foreach (var check in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
            {
                if (check.ErrorMessage != null || check.ErrorMessageResourceName != null)
                {
                    continue;
                }
                check.ErrorMessage = check switch
                {
                    RequiredAttribute => "این قسمت را پر کنید",
                    StringLengthAttribute => "حداکثر {1} نویسه بنویسید",
                    EmailAddressAttribute => "ایمیل درست نیست",
                    _ => null
                };
            }
        }

        public static void Translate(DefaultModelBindingMessageProvider messages)
        {
            messages.SetValueMustNotBeNullAccessor(_ => "این قسمت را پر کنید");
            messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"«{value}» درست نیست");
            messages.SetValueIsInvalidAccessor(value => $"«{value}» درست نیست");
            messages.SetValueMustBeANumberAccessor(_ => "عدد وارد کنید");
        }
    }
}
