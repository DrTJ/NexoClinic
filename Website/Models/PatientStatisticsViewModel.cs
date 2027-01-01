using RoyaClinic.Website.Services;
using System.Collections.Generic;

namespace RoyaClinic.Website.Models
{
    public class PatientStatisticsViewModel
    {
        public List<PatientStatisticsData> Patients { get; set; } = new List<PatientStatisticsData>();
        public int TotalActivePatients => Patients.Count;
        public decimal TotalRevenue => Patients.Sum(x => x.TotalSpent);
        public double AverageVisitsPerPatient => Patients.Any() ? Patients.Average(x => x.TotalVisits) : 0;
    }
}
