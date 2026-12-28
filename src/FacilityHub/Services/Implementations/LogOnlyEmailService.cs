using FacilityHub.Models.Email;
using FacilityHub.Services.Interfaces;

namespace FacilityHub.Services.Implementations;

public class LogOnlyEmailService(ILogger<LogOnlyEmailService> logger) : IEmailService
{
    public Task<bool> SendAsync(EmailRecipient recipient, EmailMessage emailMessage)
    {
        logger.LogInformation(
            "Email not sent because EMAIL_PROVIDER is log. To: {Email}. Subject: {Subject}. Body: {Body}",
            recipient.Email, emailMessage.Subject, emailMessage.Content);

        return Task.FromResult(true);
    }
}
