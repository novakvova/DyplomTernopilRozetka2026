using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.Infrastructure.Email
{
    /// <summary>
    /// SMTP settings from the "Smtp" section. UserName and Password are secrets (user-secrets / env vars).
    /// </summary>
    public sealed class SmtpOptions
    {
        public const string SectionName = "Smtp";

        public string Host { get; set; } = string.Empty;

        public int Port { get; set; } = 465;

        /// <summary>True: TLS from the start (port 465/2525 on smtp.ukr.net). False: STARTTLS when offered.</summary>
        public bool UseSsl { get; set; } = true;

        public string UserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string From { get; set; } = string.Empty;

        public string DisplayName { get; set; } = "Rozetka";

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);
    }

    /// <summary>
    /// Builds account emails (links point to the React client at "ClientUrl") and sends them over SMTP.
    /// In Development without SMTP settings the link is written to the log instead, so the flow can be tested locally.
    /// </summary>
    internal sealed class AccountEmailSender : IAccountEmailSender
    {
        public const string ClientUrlKey = "ClientUrl";

        private readonly SmtpOptions _smtp;
        private readonly string _clientUrl;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<AccountEmailSender> _logger;

        public AccountEmailSender(
            IOptions<SmtpOptions> smtp,
            IConfiguration configuration,
            IHostEnvironment environment,
            ILogger<AccountEmailSender> logger)
        {
            _smtp = smtp.Value;
            _clientUrl = (configuration[ClientUrlKey] ?? "http://localhost:5173").TrimEnd('/');
            _environment = environment;
            _logger = logger;
        }

        public Task<bool> SendPasswordResetAsync(PasswordResetEmail email, CancellationToken cancellationToken)
        {
            var link = $"{_clientUrl}/reset-password?email={Uri.EscapeDataString(email.Email)}&token={email.Token}";
            var greeting = string.IsNullOrWhiteSpace(email.FirstName) ? "Вітаємо!" : $"Вітаємо, {WebUtility.HtmlEncode(email.FirstName)}!";

            var body = $"""
                <p>{greeting}</p>
                <p>Ви надіслали запит на відновлення пароля в Rozetka. Щоб встановити новий пароль, перейдіть за посиланням:</p>
                <p><a href="{WebUtility.HtmlEncode(link)}">Відновити пароль</a></p>
                <p>Якщо ви не робили цього запиту, просто проігноруйте лист.</p>
                """;

            if (!_smtp.IsConfigured && _environment.IsDevelopment())
            {
                _logger.LogWarning(
                    "SMTP is not configured; password reset link for {Email} (Development only): {Link}",
                    email.Email, link);
                return Task.FromResult(true);
            }

            return SendAsync(email.Email, "Відновлення пароля", body, cancellationToken);
        }

        private async Task<bool> SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            if (!_smtp.IsConfigured)
            {
                _logger.LogError("SMTP is not configured (section {Section}); email to {To} was not sent.", SmtpOptions.SectionName, to);
                return false;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_smtp.DisplayName, _smtp.From));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();
            try
            {
                var security = _smtp.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
                await client.ConnectAsync(_smtp.Host, _smtp.Port, security, cancellationToken);
                if (!string.IsNullOrWhiteSpace(_smtp.UserName))
                {
                    await client.AuthenticateAsync(_smtp.UserName, _smtp.Password, cancellationToken);
                }

                await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Failed to send email to {To}", to);
                return false;
            }
        }
    }
}
