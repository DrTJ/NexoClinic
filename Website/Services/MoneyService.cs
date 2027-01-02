using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <summary>
    /// Converts between stored amounts (always Toman) and the currency the clinic works in now.
    /// Every amount that is shown, entered, exported or sent goes through here.
    /// </summary>
    public class MoneyService
    {
        private static readonly DateTime Beginning = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly ClinicDataContext _context;
        private readonly AuditService _auditService;
        private List<Currency>? _history;

        public MoneyService(ClinicDataContext context, AuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        /// <summary>All currencies, oldest first. Without any, the clinic works in Toman.</summary>
        public IReadOnlyList<Currency> History
        {
            get
            {
                if (_history == null)
                {
                    _history = _context.Currencies.AsNoTracking().OrderBy(c => c.StartsAt).ToList();
                    if (_history.Count == 0)
                        _history.Add(Toman());
                }
                return _history;
            }
        }

        public Currency Current => At(DateTime.UtcNow);

        /// <summary>A change that is planned but has not started, if there is one.</summary>
        public Currency? Scheduled => History.LastOrDefault(c => c.StartsAt > DateTime.UtcNow);

        public Currency At(DateTime utc) => History.LastOrDefault(c => c.StartsAt <= utc) ?? History[0];

        /// <summary>A stored amount, in the current (or given) currency.</summary>
        public decimal FromStored(decimal stored, Currency? currency = null)
        {
            currency ??= Current;
            return Math.Round(stored / currency.ValueInToman, currency.DecimalPlaces, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// An amount someone entered, ready to store.
        /// </summary>
        /// <param name="stored">
        /// The amount the person was looking at. If they left it as it was shown, this exact value is
        /// kept, so rounding on screen never changes a price or leaves a tiny unpaid balance.
        /// </param>
        /// <param name="currencyId">
        /// The currency the form was showing. A form opened before a currency change is still read
        /// in the old money.
        /// </param>
        public decimal ToStored(decimal entered, decimal? stored = null, int? currencyId = null)
        {
            var currency = currencyId.HasValue
                ? History.FirstOrDefault(c => c.CurrencyId == currencyId)
                    ?? throw new InvalidOperationException("The currency has changed. Reload the page and try again.")
                : Current;

            if (stored.HasValue && entered == FromStored(stored.Value, currency))
                return stored.Value;

            return Math.Round(entered * currency.ValueInToman, 2, MidpointRounding.AwayFromZero);
        }

        public string Format(decimal stored) => Format(stored, Current);

        public string Format(decimal stored, Currency currency) =>
            $"{FromStored(stored, currency).ToString(NumberFormat(currency), CultureInfo.InvariantCulture)} {currency.Title}";

        /// <summary>A stored amount as the value of a number input.</summary>
        public string Input(decimal stored) => FromStored(stored).ToString("0.######", CultureInfo.InvariantCulture);

        /// <summary>
        /// Starts a new currency in which <paramref name="oldAmount"/> of the present money
        /// equals <paramref name="newAmount"/> of the new money.
        /// </summary>
        public async Task<Currency> Change(
            string title, decimal oldAmount, decimal newAmount, int decimalPlaces, DateTime? startsAt, long userId)
        {
            if (oldAmount <= 0 || newAmount <= 0)
                throw new InvalidOperationException("Both amounts must be greater than zero");
            if (Scheduled != null)
                throw new InvalidOperationException("A currency change is already scheduled");

            var previous = Current;
            if (!await _context.Currencies.AnyAsync())
                _context.Currencies.Add(Toman());

            var currency = new Currency
            {
                Title = title.Trim(),
                ValueInToman = previous.ValueInToman * oldAmount / newAmount,
                DecimalPlaces = decimalPlaces,
                StartsAt = startsAt ?? DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId
            };
            _context.Currencies.Add(currency);
            await _context.SaveChangesAsync();
            _history = null;

            await _auditService.LogEntityChange("Currency", currency.CurrencyId.ToString(), "Create",
                previous.Title, $"{oldAmount} {previous.Title} = {newAmount} {currency.Title}, from {currency.StartsAt:u}", "Currencies");
            return currency;
        }

        /// <summary>Removes the newest currency change, active or scheduled. Stored amounts are unaffected.</summary>
        public async Task<Currency> UndoLastChange()
        {
            var all = await _context.Currencies.OrderBy(c => c.StartsAt).ToListAsync();
            if (all.Count < 2)
                throw new InvalidOperationException("There is no currency change to undo");

            var last = all[^1];
            _context.Currencies.Remove(last);
            await _context.SaveChangesAsync();
            _history = null;

            await _auditService.LogEntityChange("Currency", last.CurrencyId.ToString(), "Delete",
                $"{last.Title}, worth {last.ValueInToman} Toman, from {last.StartsAt:u}", all[^2].Title, "Currencies");
            return last;
        }

        private static Currency Toman() => new()
        {
            Title = "تومان", ValueInToman = 1, DecimalPlaces = 0, StartsAt = Beginning, CreatedAt = DateTime.UtcNow
        };

        // Optional decimals: 12 and 12.5 rather than 12.00, but never fewer than the value needs.
        private static string NumberFormat(Currency currency) =>
            currency.DecimalPlaces == 0 ? "#,0" : "#,0." + new string('#', currency.DecimalPlaces);
    }
}
