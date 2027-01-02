using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Where the payment company sends the payer back to.</summary>
    [AllowAnonymous]
    [AllowWithoutSubscription]
    public class OnlinePaymentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly GatewayService _gateways;
        private readonly ClinicScope _scope;

        public OnlinePaymentController(ClinicDataContext context, GatewayService gateways, ClinicScope scope)
        {
            _scope = scope;
            _context = context;
            _gateways = gateways;
        }

        // GET: OnlinePayment/Return/5?Authority=...
        // The sign-in may have ended while paying, and the payment must still be recorded. Knowing
        // the company's reference stands in for it, and only the company's answer counts.
        public async Task<IActionResult> Return(long id)
        {
            // The payer may belong to any clinic. Only the payment and its subscription are touched.
            _scope.UseAllClinics();
            var payment = await _context.OnlinePayments.FindAsync(id);
            if (payment?.Reference == null || _gateways.Find(payment.Provider) is not IPaymentGateway gateway
                || Request.Query[gateway.ReferenceParameter] != payment.Reference)
            {
                return NotFound();
            }
            try
            {
                payment = await _gateways.CheckPayment(payment);
            }
            catch (GatewayException)
            {
                ViewBag.Unknown = true;
            }
            Response.Headers.CacheControl = "no-store";
            return View(payment);
        }
    }
}
