using System.Net;
using System.Net.Mail;
using FacilityHub.Models.Email;
using FacilityHub.Services.Interfaces;
using FluentEmail.Core;
using FluentEmail.Core.Models;
using FluentEmail.Smtp;

namespace FacilityHub.Services.Implementations;

public class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(ILogger<SmtpEmailService> logger)
    {
        _logger = logger;
        Email.DefaultSender = new SmtpSender(CreateClient);
    }

    public async Task<bool> SendAsync(EmailRecipient recipient, EmailMessage emailMessage)
    {
        try
        {
            var message = Email
                .From(emailMessage.Sender)
                .To(recipient.Email, recipient.Name)
                .Subject(emailMessage.Subject)
                .Body(emailMessage.Content, true);

            if (!string.IsNullOrWhiteSpace(emailMessage.ReplyTo))
                message.ReplyTo(emailMessage.ReplyTo);

            foreach (var attachment in emailMessage.Attachments)
            {
                message.Attach(new FluentEmail.Core.Models.Attachment
                {
                    Data = new MemoryStream(attachment.Content),
                    Filename = attachment.Name,
                    ContentType = attachment.MimeType
                });
            }

            var response = await message.SendAsync();

            if (response?.Successful == true)
            {
                _logger.LogInformation("Email with {Subject} successfully sent to '{Email}'", emailMessage.Subject,
                    recipient.Email);
                return true;
            }

            _logger.LogError("Email with {Subject} failed to be sent to '{Email}'. Errors: {Errors}",
                emailMessage.Subject, recipient.Email,
                string.Join(",", response?.ErrorMessages ?? new List<string?>()));
            return false;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error sending email");
            return false;
        }
    }

    private static SmtpClient CreateClient()
    {
        var host = ProviderSettings.Read("SMTP_HOST")!;
        var client = new SmtpClient(host, ProviderSettings.SmtpPort)
        {
            EnableSsl = ProviderSettings.SmtpUseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        var username = ProviderSettings.Read("SMTP_USERNAME");
        if (username != null)
            client.Credentials = new NetworkCredential(username, ProviderSettings.Read("SMTP_PASSWORD") ?? string.Empty);

        return client;
    }
}
