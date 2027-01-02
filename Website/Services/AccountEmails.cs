using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    /// <summary>
    /// Asks the owner of an address to confirm it. Only a confirmed address can be used to reset a password, because the
    /// owner of a mistyped address could otherwise open somebody's medical records.
    /// </summary>
    public class AccountEmails
    {
        private readonly UserManager<AspNetUser> _users;
        private readonly IEmailService _email;
        private readonly ILogger<AccountEmails> _logger;

        public AccountEmails(UserManager<AspNetUser> users, IEmailService email, ILogger<AccountEmails> logger)
        {
            _users = users;
            _email = email;
            _logger = logger;
        }

        public bool CanSend => _email.IsConfigured;

        public async Task<bool> SendConfirmation(AspNetUser user, IUrlHelper url, string scheme)
        {
            if (!CanSend)
            {
                return false;
            }
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await _users.GenerateEmailConfirmationTokenAsync(user)));
            var link = HtmlEncoder.Default.Encode(url.Action("ConfirmEmail", "Account", new { userId = user.Id, code }, scheme) ?? "");
            try
            {
                await _email.SendEmailAsync(user.Email!, "تأیید ایمیل در نکسو کلینیک",
                    $"<div dir='rtl' style='font-family: Tahoma, Arial, sans-serif'><p>برای تأیید ایمیل خود این نشانی را باز کنید:</p><p><a href='{link}'>تأیید ایمیل</a></p><p>اگر شما حسابی نساخته‌اید، این پیام را نادیده بگیرید.</p></div>");
                return true;
            }
            catch (EmailException ex)
            {
                _logger.LogError("A confirmation email was not sent: {Reason}", ex.Message);
                return false;
            }
        }
    }
}
