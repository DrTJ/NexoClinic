using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Models
{
    public class BillSummaryViewModel
    {
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string PatientPhone { get; set; } = string.Empty;
        public string PatientCode { get; set; } = string.Empty;

        // Financial summary
        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public int BillsCount { get; set; }
        public int PaidBillsCount { get; set; }
        public int PendingBillsCount { get; set; }
        public int OverdueBillsCount { get; set; }
        public int CancelledBillsCount { get; set; }

        // Recent bills (last 5)
        public List<RecentBillViewModel> RecentBills { get; set; } = new();

        // Payment statistics
        public decimal AverageBillAmount { get; set; }
        public decimal LargestBillAmount { get; set; }
        public decimal SmallestBillAmount { get; set; }
        public int TotalPaymentsCount { get; set; }
        public decimal AveragePaymentAmount { get; set; }

        // Computed properties
        public decimal PaymentPercentage => BillsCount > 0 ? (PaidBillsCount * 100.0m / BillsCount) : 0;
        public bool HasOutstandingBalance => OutstandingBalance > 0;
        public bool HasOverdueBills => OverdueBillsCount > 0;
        public string PaymentStatusBadgeClass => OutstandingBalance == 0 ? "badge-success" :
                                                 OutstandingBalance > 0 && OverdueBillsCount == 0 ? "badge-warning" :
                                                 "badge-danger";

        public string PaymentStatusText => OutstandingBalance == 0 ? "پرداخت کامل" :
                                          OutstandingBalance > 0 && OverdueBillsCount == 0 ? "بدهی دارد" :
                                          "سررسید گذشته";

        public static BillSummaryViewModel FromBillSummary(BillSummary summary, long patientId, string patientName, string patientPhone, string patientCode)
        {
            return new BillSummaryViewModel
            {
                PatientId = patientId,
                PatientName = patientName,
                PatientPhone = patientPhone,
                PatientCode = patientCode,
                TotalBilled = summary.TotalBilled,
                TotalPaid = summary.TotalPaid,
                OutstandingBalance = summary.OutstandingBalance,
                BillsCount = summary.BillsCount,
                PaidBillsCount = summary.PaidBillsCount,
                OverdueBillsCount = summary.OverdueBillsCount,
                PendingBillsCount = Math.Max(0, summary.BillsCount - summary.PaidBillsCount - summary.OverdueBillsCount)
            };
        }

        public void CalculateStatistics()
        {
            AverageBillAmount = BillsCount > 0 ? TotalBilled / BillsCount : 0;
            LargestBillAmount = RecentBills.Any() ? RecentBills.Max(b => b.TotalCost) : 0;
            SmallestBillAmount = RecentBills.Any() ? RecentBills.Min(b => b.TotalCost) : 0;
            TotalPaymentsCount = RecentBills.Sum(b => b.PaymentCount);
            AveragePaymentAmount = TotalPaymentsCount > 0 ? TotalPaid / TotalPaymentsCount : 0;
        }
    }

    public class RecentBillViewModel
    {
        public long BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public decimal TotalCost { get; set; }
        public decimal OutstandingBalance { get; set; }
        public bool IsPaid { get; set; }
        public bool IsOverdue { get; set; }
        public int DaysOverdue { get; set; }
        public int PaymentCount { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string BillStatusName { get; set; } = string.Empty;

        public string StatusBadgeClass => IsPaid ? "badge-success" :
                                         IsOverdue ? "badge-danger" :
                                         OutstandingBalance > 0 ? "badge-warning" : "badge-info";

        public string CreatedAtFormatted => CreatedAt.ToString("yyyy/MM/dd");
        public string TotalCostFormatted => TotalCost.ToString("N0") + " تومان";
        public string OutstandingBalanceFormatted => OutstandingBalance.ToString("N0") + " تومان";
    }

    public class BillStatisticsViewModel
    {
        // Time-based statistics
        public decimal ThisMonthBilled { get; set; }
        public decimal ThisMonthPaid { get; set; }
        public decimal LastMonthBilled { get; set; }
        public decimal LastMonthPaid { get; set; }
        public decimal ThisYearBilled { get; set; }
        public decimal ThisYearPaid { get; set; }

        // Growth indicators
        public decimal MonthlyGrowthPercentage => LastMonthBilled > 0 ?
            ((ThisMonthBilled - LastMonthBilled) * 100 / LastMonthBilled) : 0;

        public decimal PaymentRateThisMonth => ThisMonthBilled > 0 ?
            (ThisMonthPaid * 100 / ThisMonthBilled) : 0;

        public decimal PaymentRateThisYear => ThisYearBilled > 0 ?
            (ThisYearPaid * 100 / ThisYearBilled) : 0;

        // Trends
        public bool IsGrowing => MonthlyGrowthPercentage > 0;
        public string GrowthIndicator => IsGrowing ? "fas fa-arrow-up text-success" : "fas fa-arrow-down text-danger";
        public string GrowthText => $"{Math.Abs(MonthlyGrowthPercentage):F1}% {(IsGrowing ? "افزایش" : "کاهش")} نسبت به ماه گذشته";

        // Payment status
        public string PaymentRateText => $"نرخ پرداخت: {PaymentRateThisMonth:F1}%";
        public string PaymentRateBadgeClass => PaymentRateThisMonth >= 80 ? "badge-success" :
                                              PaymentRateThisMonth >= 60 ? "badge-warning" : "badge-danger";

        public static BillStatisticsViewModel CreateSample()
        {
            return new BillStatisticsViewModel
            {
                ThisMonthBilled = 12500000,
                ThisMonthPaid = 11250000,
                LastMonthBilled = 11800000,
                LastMonthPaid = 10600000,
                ThisYearBilled = 142000000,
                ThisYearPaid = 128000000
            };
        }
    }

    public class BillsOverviewViewModel
    {
        public int TotalBills { get; set; }
        public int PaidBills { get; set; }
        public int PendingBills { get; set; }
        public int OverdueBills { get; set; }
        public int CancelledBills { get; set; }

        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal OverdueAmount { get; set; }

        // Percentages
        public double PaidPercentage => TotalBills > 0 ? (double)PaidBills / TotalBills * 100 : 0;
        public double PendingPercentage => TotalBills > 0 ? (double)PendingBills / TotalBills * 100 : 0;
        public double OverduePercentage => TotalBills > 0 ? (double)OverdueBills / TotalBills * 100 : 0;

        // Chart data for frontend
        public List<ChartDataPoint> StatusChartData => new List<ChartDataPoint>
        {
            new ChartDataPoint { Label = "پرداخت شده", Value = PaidBills, Color = "#28a745" },
            new ChartDataPoint { Label = "در انتظار", Value = PendingBills, Color = "#ffc107" },
            new ChartDataPoint { Label = "سررسید گذشته", Value = OverdueBills, Color = "#dc3545" },
            new ChartDataPoint { Label = "لغو شده", Value = CancelledBills, Color = "#6c757d" }
        };

        public List<ChartDataPoint> AmountChartData => new List<ChartDataPoint>
        {
            new ChartDataPoint { Label = "پرداخت شده", Value = PaidAmount, Color = "#28a745" },
            new ChartDataPoint { Label = "در انتظار", Value = PendingAmount, Color = "#ffc107" },
            new ChartDataPoint { Label = "سررسید گذشته", Value = OverdueAmount, Color = "#dc3545" }
        };
    }
}
