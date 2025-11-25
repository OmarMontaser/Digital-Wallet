using Application.Interfaces;
using Infrastructure.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Twilio;
using Twilio.Rest.Api.V2010.Account;

namespace Application.Services
{
    public class SmsNotificationService : ISmsNotificationService
    {

        private readonly TwilioSettings _settings;
        private readonly ILogger<SmsNotificationService> _logger;

        public SmsNotificationService(
            IOptions<TwilioSettings> settings,
            ILogger<SmsNotificationService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
            TwilioClient.Init(_settings.AccountSid, _settings.AuthToken);
        }

        public async Task SendAsync(string toPhoneNumber, string body)
        {
            try
            {
                var result = await MessageResource.CreateAsync(
                    body:body,
                    from: new Twilio.Types.PhoneNumber(_settings.FromPhoneNumber),
                    to: new Twilio.Types.PhoneNumber(toPhoneNumber)
                );
                _logger.LogInformation("SMS sent successfully to {Phone}: SID={Sid}", toPhoneNumber, result.Sid);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMS to {Phone}", toPhoneNumber);
            }
        }
    }
}
