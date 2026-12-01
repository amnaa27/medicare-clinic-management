using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace MediCare.Services.Interface;

public interface ISmsSender
{
    Task SendAsync(string phoneNumber, string message);
}
