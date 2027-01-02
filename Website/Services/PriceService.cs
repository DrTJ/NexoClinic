using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <summary>
    /// Finds what a service costs for a given patient in a given clinic. The most specific active
    /// price wins: patient in this clinic, then patient, then clinic, then the standard price.
    /// </summary>
    public class PriceService
    {
        private readonly ClinicDataContext _context;

        public PriceService(ClinicDataContext context) => _context = context;

        public async Task<PriceList> Load(params long[] patientIds)
        {
            var ids = patientIds.Distinct().ToList();
            var prices = await _context.ServicePrices.AsNoTracking()
                .Where(p => p.IsActive && (p.PatientId == null || ids.Contains(p.PatientId.Value)))
                .ToListAsync();
            var clinics = prices.Any(p => p.ClinicId != null)
                ? await _context.ClinicBranches.ToDictionaryAsync(b => b.ClinicBranchId, b => b.ClinicId)
                : new Dictionary<int, int>();
            return new PriceList(prices, clinics);
        }
    }

    public class PriceList
    {
        private readonly ILookup<long, ServicePrice> _prices;
        private readonly Dictionary<int, int> _clinicOfBranch;

        public PriceList(IEnumerable<ServicePrice> prices, Dictionary<int, int> clinicOfBranch)
        {
            _prices = prices.ToLookup(p => p.ServiceId);
            _clinicOfBranch = clinicOfBranch;
        }

        public decimal Get(Service? service, long patientId, int branchId) =>
            service == null ? 0 : Get(service.ServiceId, service.Price, patientId, branchId);

        public decimal Get(long serviceId, decimal standardPrice, long patientId, int branchId)
        {
            int? clinicId = _clinicOfBranch.TryGetValue(branchId, out var id) ? id : null;
            return _prices[serviceId]
                .Where(p => (p.PatientId == null || p.PatientId == patientId) && (p.ClinicId == null || p.ClinicId == clinicId))
                .OrderByDescending(p => p.PatientId != null)
                .ThenByDescending(p => p.ClinicId != null)
                .FirstOrDefault()?.Price ?? standardPrice;
        }

        public decimal Total(Visit visit) =>
            visit.PatientVisitServices.Sum(s => Get(s.Service, visit.PatientId, visit.ClinicBranchId));
    }
}
