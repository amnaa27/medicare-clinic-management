using MediCare.Services.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Implementation;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string body)
    {
        var host = _config["Smtp:Host"];
        var user = _config["Smtp:User"];
        var password = (_config["Smtp:Password"] ?? "").Replace(" ", "");
        var from = _config["Smtp:FromEmail"];
        if (string.IsNullOrEmpty(from)) from = user;
        var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;

        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(user) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(from))
        {
            _logger.LogInformation("Email (SMTP not configured) to {Email}: {Subject} - {Body}", toEmail, subject, body);
            return;
        }

        try
        {
            using var client = new System.Net.Mail.SmtpClient(host, port);
            client.EnableSsl = true;
            client.Credentials = new System.Net.NetworkCredential(user, password);

            using var mail = new System.Net.Mail.MailMessage();
            mail.From = new System.Net.Mail.MailAddress(from, "MediCare");
            mail.To.Add(toEmail);
            mail.Subject = subject;
            mail.Body = body;

            await client.SendMailAsync(mail);
            _logger.LogInformation("Email sent by SMTP to {Email}", toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send email by SMTP");
        }
    }
}
