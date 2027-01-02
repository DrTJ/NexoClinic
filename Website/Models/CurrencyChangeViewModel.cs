using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class CurrencyChangeViewModel
    {
        [Required(ErrorMessage = "نام پول جدید را وارد کنید")]
        [StringLength(50)]
        public string Title { get; set; } = "";

        [Range(0.000001, 1000000000, ErrorMessage = "مقدار باید بیشتر از صفر باشد")]
        public decimal OldAmount { get; set; } = 1;

        [Range(0.000001, 1000000000, ErrorMessage = "مقدار باید بیشتر از صفر باشد")]
        public decimal NewAmount { get; set; } = 1;

        [Range(0, 3, ErrorMessage = "تعداد رقم اعشار باید بین ۰ و ۳ باشد")]
        public int DecimalPlaces { get; set; } = 2;

        /// <summary>First day of the new currency. Empty means immediately.</summary>
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        /// <summary>The currency the administrator was looking at, so two people cannot apply it twice.</summary>
        public int FromCurrencyId { get; set; }

        public DateTime? StartsAtUtc => StartDate.HasValue
            ? DateTime.SpecifyKind(StartDate.Value.Date, DateTimeKind.Local).ToUniversalTime()
            : null;
    }
}
