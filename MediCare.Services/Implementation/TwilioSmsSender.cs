using MediCare.Services.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Implementation;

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
