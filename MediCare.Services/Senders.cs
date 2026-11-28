using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services;

public interface ISmsSender
{
    Task SendAsync(string phoneNumber, string message);
}

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body);
}

// SMS with Twilio. Keys go in appsettings.json (Twilio section).
// If the keys are empty it only writes to the log so the app still runs.
public class TwilioSmsSender : ISmsSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<TwilioSmsSender> _logger;

    public TwilioSmsSender(IConfiguration config, ILogger<TwilioSmsSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string phoneNumber, string message)
    {
        var sid = _config["Twilio:AccountSid"];
        var token = _config["Twilio:AuthToken"];
        var from = _config["Twilio:FromNumber"];

        if (string.IsNullOrEmpty(sid) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(from))
        {
            _logger.LogInformation("SMS (Twilio not configured) to {Phone}: {Message}", phoneNumber, message);
            return;
        }

        try
        {
            TwilioClient.Init(sid, token);
            await MessageResource.CreateAsync(to: new PhoneNumber(phoneNumber), from: new PhoneNumber(from), body: message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send SMS");
        }
    }
}

// Email with SendGrid. Keys go in appsettings.json (SendGrid section).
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
            _logger.LogInformation("Email (SendGrid not configured) to {Email}: {Subject}", toEmail, subject);
            return;
        }

        try
        {
            var client = new SendGridClient(apiKey);
            var mail = MailHelper.CreateSingleEmail(new EmailAddress(fromEmail, "MediCare"), new EmailAddress(toEmail), subject, body, body);
            await client.SendEmailAsync(mail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send email");
        }
    }
}
