using RoyaClinic.Website.Services;
using System.Collections.Generic;

namespace RoyaClinic.Website.Models
{
    public class EmployeeProductivityViewModel
    {
        public List<EmployeeProductivityData> Employees { get; set; } = new List<EmployeeProductivityData>();
        public decimal AverageCompletionRate => Employees.Any() ? Employees.Average(x => x.CompletionRate) : 0;
        public decimal TotalRevenue => Employees.Sum(x => x.ServiceRevenue);
    }
}
