using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <param name="HasRule">False if the clinic has not said what this insurance pays. It then pays nothing.</param>
    public sealed record InsuranceShare(string Insurance, decimal Amount, bool HasRule);

    public sealed record InsuranceCoverage(decimal Amount, IReadOnlyList<InsuranceShare> Shares);

    /// <summary>
    /// Finds what a patient's insurances pay, by the percentages that the clinic has set. A rule for the service wins over the
    /// general one of that insurance. Supplementary insurance pays from what the basic one leaves.
    /// </summary>
    public class InsuranceService
    {
        private readonly ClinicDataContext _context;

        public InsuranceService(ClinicDataContext context) => _context = context;

        /// <param name="lines">What the patient got, in Toman. A line without a service follows the general rules.</param>
        public async Task<InsuranceCoverage> Calculate(long patientId, IEnumerable<(long? ServiceId, decimal Amount)> lines)
        {
            var patient = await _context.Patients.AsNoTracking().Include(p => p.Insurance).Include(p => p.ComplementaryInsurance)
                .FirstOrDefaultAsync(p => p.PatientId == patientId && !p.IsDeleted);
            if (patient == null || (patient.Insurance == null && patient.ComplementaryInsurance == null))
            {
                return new InsuranceCoverage(0, Array.Empty<InsuranceShare>());
            }
            var rules = await _context.InsuranceRules.AsNoTracking()
                .Where(r => r.ClinicId == patient.ClinicId && ((r.InsuranceId != null && r.InsuranceId == patient.InsuranceId)
                    || (r.ComplementaryInsuranceId != null && r.ComplementaryInsuranceId == patient.ComplementaryInsuranceId)))
                .OrderBy(r => r.InsuranceRuleId).ToListAsync();
            var basic = rules.Where(r => r.InsuranceId != null).ToList();
            var supplementary = rules.Where(r => r.ComplementaryInsuranceId != null).ToList();

            decimal fromBasic = 0, fromSupplementary = 0;
            foreach (var (service, amount) in lines)
            {
                var first = Share(amount, Percent(basic, service));
                fromBasic += first;
                fromSupplementary += Share(amount - first, Percent(supplementary, service));
            }
            var shares = new List<InsuranceShare>();
            if (patient.Insurance != null)
            {
                shares.Add(new(patient.Insurance.InsuranceName, fromBasic, basic.Count > 0));
            }
            if (patient.ComplementaryInsurance != null)
            {
                shares.Add(new(patient.ComplementaryInsurance.InsuranceName, fromSupplementary, supplementary.Count > 0));
            }
            return new InsuranceCoverage(fromBasic + fromSupplementary, shares);
        }

        private static decimal Percent(List<InsuranceRule> rules, long? service) =>
            (rules.LastOrDefault(r => r.ServiceId != null && r.ServiceId == service) ?? rules.LastOrDefault(r => r.ServiceId == null))?.Percent ?? 0;

        // In whole Toman, and never more than there is to pay.
        private static decimal Share(decimal amount, decimal percent) =>
            amount <= 0 ? 0 : Math.Min(amount, Math.Round(amount * percent / 100, 0, MidpointRounding.AwayFromZero));
    }
}
