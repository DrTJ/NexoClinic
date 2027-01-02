using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace RoyaClinic.Website.Services
{
    /// <summary>The email could not be sent. The message can be shown to staff.</summary>
    public class EmailException : Exception
    {
        public EmailException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }

    public interface IEmailService
    {
        bool IsConfigured { get; }

        /// <summary>Returns when the mail server has accepted the email. Throws <see cref="EmailException"/> if it has not.</summary>
        Task SendEmailAsync(string to, string subject, string htmlBody, string? fromName = null);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, IHostEnvironment environment, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_configuration["Email:SmtpHost"]) && !string.IsNullOrWhiteSpace(From);

        private string? From => _configuration["Email:FromEmail"] is { Length: > 0 } from ? from : _configuration["Email:SmtpUser"];

        public async Task SendEmailAsync(string to, string subject, string htmlBody, string? fromName = null)
        {
            if (!IsConfigured)
            {
                // Only for development: the text can hold a password reset link.
                if (_environment.IsDevelopment())
                {
                    _logger.LogInformation("Email to {To}, {Subject}: {Body}", to, subject, htmlBody);
                }
                throw new EmailException("ایمیل هنوز تنظیم نشده است");
            }
            if (!MailboxAddress.TryParse(to, out var recipient))
            {
                throw new EmailException("نشانی ایمیل درست نیست");
            }
            var message = new MimeMessage { Subject = subject, Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody() };
            message.From.Add(new MailboxAddress(fromName ?? _configuration["Email:FromName"] ?? "", From!.Trim()));
            message.To.Add(recipient);

            var port = _configuration.GetValue("Email:SmtpPort", 587);
            var security = !_configuration.GetValue("Email:EnableSsl", true) ? SecureSocketOptions.None
                : port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            try
            {
                using var client = new SmtpClient { Timeout = 20_000 };
                await client.ConnectAsync(_configuration["Email:SmtpHost"], port, security);
                if (_configuration["Email:SmtpUser"] is { Length: > 0 } user)
                {
                    await client.AuthenticateAsync(user, _configuration["Email:SmtpPassword"] ?? "");
                }
                await client.SendAsync(new SendRequest(message));
                // The email is accepted. A failure to say goodbye must not send it again.
                try { await client.DisconnectAsync(true); } catch (Exception ex) { _logger.LogDebug(ex, "The mail server closed the connection early"); }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An email could not be sent");
                throw new EmailException(ex switch
                {
                    AuthenticationException => "سرور ایمیل نام کاربری یا رمز را نپذیرفت",
                    SmtpCommandException command => $"سرور ایمیل پیام را نپذیرفت ({(int)command.StatusCode})",
                    _ => "ارتباط با سرور ایمیل برقرار نشد"
                }, ex);
            }
        }
    }
}
