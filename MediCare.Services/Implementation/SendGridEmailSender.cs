using MediCare.Services.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Implementation;

public class SendGridEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<SendGridEmailSender> _logger;

    public SendGridEmailSender(IConfiguration config, ILogger<SendGridEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string body)
    {
        var apiKey = _config["SendGrid:ApiKey"];
        var fromEmail = _config["SendGrid:FromEmail"];

        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(fromEmail))
        {
            _logger.LogInformation("Email (SendGrid not configured) to {Email}: {Subject} - {Body}", toEmail, subject, body);
            return;
        }

        try
        {
            var client = new SendGridClient(apiKey);
            var mail = MailHelper.CreateSingleEmail(new EmailAddress(fromEmail, "MediCare"), new EmailAddress(toEmail), subject, body, body);
            var response = await client.SendEmailAsync(mail);
            if (!response.IsSuccessStatusCode)
            {
                var details = await response.Body.ReadAsStringAsync();
                _logger.LogError("SendGrid did not accept the email. Status {Status}: {Details}", (int)response.StatusCode, details);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send email");
        }
    }
}
