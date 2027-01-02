using Microsoft.AspNetCore.Mvc.Rendering;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models
{
    public sealed record InsurerRow(long Id, string Name, int Patients, decimal? Percent);

    public class InsuranceRulesViewModel
    {
        public List<InsurerRow> Basic { get; init; } = new();
        public List<InsurerRow> Supplementary { get; init; } = new();
        /// <summary>Rules for single services.</summary>
        public List<InsuranceRule> Exceptions { get; init; } = new();
        public List<SelectListItem> Services { get; init; } = new();
    }
}
