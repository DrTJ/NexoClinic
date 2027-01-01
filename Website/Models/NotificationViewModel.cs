using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class NotificationTemplateViewModel
    {
        public int TemplateId { get; set; }

        [Required(ErrorMessage = "نام قالب الزامی است.")]
        [StringLength(100, ErrorMessage = "نام قالب نمی‌تواند بیش از 100 کاراکتر باشد.")]
        [Display(Name = "نام قالب")]
        public string TemplateName { get; set; } = string.Empty;

        [Required(ErrorMessage = "عنوان الزامی است.")]
        [StringLength(200, ErrorMessage = "عنوان نمی‌تواند بیش از 200 کاراکتر باشد.")]
        [Display(Name = "عنوان")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "متن پیام الزامی است.")]
        [Display(Name = "متن پیام")]
        public string Body { get; set; } = string.Empty;

        [Required(ErrorMessage = "نوع اعلان الزامی است.")]
        [Display(Name = "نوع اعلان")]
        public string NotificationType { get; set; } = "Email"; // Email, SMS, Push

        [Required(ErrorMessage = "زبان الزامی است.")]
        [StringLength(10, ErrorMessage = "زبان نمی‌تواند بیش از 10 کاراکتر باشد.")]
        [Display(Name = "زبان")]
        public string Language { get; set; } = "fa";

        [Display(Name = "فعال")]
        public bool IsActive { get; set; } = true;
    }

    public class NotificationLogsViewModel
    {
        public List<RoyaClinic.DAL.Models.NotificationLog> Logs { get; set; } = new List<RoyaClinic.DAL.Models.NotificationLog>();

        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

        // Filters
        [Display(Name = "نام بیمار")]
        public string? PatientNameFilter { get; set; }

        [Display(Name = "نوع اعلان")]
        public string? NotificationTypeFilter { get; set; }

        [Display(Name = "وضعیت")]
        public string? StatusFilter { get; set; }

        [Display(Name = "از تاریخ")]
        [DataType(DataType.Date)]
        public DateTime? StartDateFilter { get; set; }

        [Display(Name = "تا تاریخ")]
        [DataType(DataType.Date)]
        public DateTime? EndDateFilter { get; set; }
    }
}
