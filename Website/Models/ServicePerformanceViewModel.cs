using RoyaClinic.Website.Services;
using System.Collections.Generic;

namespace RoyaClinic.Website.Models
{
    public class ServicePerformanceViewModel
    {
        public List<ServicePerformanceData> Services { get; set; } = new List<ServicePerformanceData>();
        public decimal TotalRevenue => Services.Sum(x => x.ActualRevenue);
        public decimal AverageUtilizationRate => Services.Any() ? Services.Average(x => x.UtilizationRate) : 0;
    }
}
