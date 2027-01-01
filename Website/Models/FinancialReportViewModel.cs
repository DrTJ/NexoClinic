using RoyaClinic.Website.Services;
using System.Collections.Generic;

namespace RoyaClinic.Website.Models
{
    public class FinancialReportViewModel
    {
        public List<FinancialSummaryData> Data { get; set; } = new List<FinancialSummaryData>();
        public decimal TotalRevenue => Data.Sum(x => x.TotalRevenue);
        public decimal TotalOutstanding => Data.Sum(x => x.OutstandingAmount);
        public int TotalBills => Data.Sum(x => x.TotalBills);
    }
}
