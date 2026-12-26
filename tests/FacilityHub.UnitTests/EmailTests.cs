using System.Net;
using FacilityHub.Helpers;
using FacilityHub.Models.Email;
using FacilityHub.Services.Implementations;
using FluentEmail.Core;
using FluentEmail.Core.Interfaces;
using FluentEmail.Core.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace FacilityHub.UnitTests;

public class EmailTests
{
    [Fact]
    public async Task Forgot_password_email_contains_the_reset_link_inside_the_root_template()
    {
        var userId = Guid.NewGuid();

        var email = await EmailTemplateHelpers.GetForgotPasswordEmailAsync("Ada", userId, "ABCD1234");

        Assert.Equal("Your password reset code", email.Subject);
        Assert.Equal(TestEnvironment.ServiceEmail, email.Sender);
        Assert.Contains("<html", email.Content);
        Assert.Contains("<h2>Hey Ada,</h2>", email.Content);
        Assert.Contains(
            $"{TestEnvironment.FrontendUrl}/auth/reset-password?user-ref={userId:D}&reset-code=ABCD1234",
            WebUtility.HtmlDecode(email.Content));
    }

    [Fact]
    public async Task Password_changed_email_greets_an_unnamed_user_generically()
    {
        var email = await EmailTemplateHelpers.GetPasswordChangedEmailAsync(null);

        Assert.Equal("Your password has been changed", email.Subject);
        Assert.Contains("<h2>Hey There,</h2>", email.Content);
        Assert.Contains("successfully reset", email.Content);
    }

    [Fact]
    public async Task Invitation_email_names_the_facility_role_and_inviter()
    {
        var invitationId = Guid.NewGuid();
        var claimToken = Guid.NewGuid();
        var expiresAt = new DateTimeOffset(2027, 1, 2, 15, 4, 0, TimeSpan.Zero);

        var email = await EmailTemplateHelpers.GetFacilityContributorInvitationEmailAsync("Grace", null, "Palm Court",
            "Facility Owner", invitationId, claimToken, expiresAt);

        Assert.Equal("You have been invited to a facility", email.Subject);
        Assert.Contains("Palm Court", email.Content);
        Assert.Contains("a Facility Owner by Someone.", email.Content);
        Assert.Contains(invitationId.ToString(), email.Content);
        Assert.Contains(claimToken.ToString(), email.Content);
        Assert.Contains("2 January 2027 at 15:04 UTC", email.Content);
        Assert.Contains($"/api/invitations/{invitationId}/validate", email.Content);
        Assert.Contains($"/api/invitations/{invitationId}/claim", email.Content);
        Assert.Contains(TestEnvironment.FrontendUrl, WebUtility.HtmlDecode(email.Content));
    }

    [Fact]
    public async Task Values_are_html_encoded()
    {
        var email = await EmailTemplateHelpers.GetFacilityContributorInvitationEmailAsync(null, "Ada",
            "<script>alert(1)</script>", "Facility Owner", Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.DoesNotContain("<script>alert(1)</script>", email.Content);
    }

    [Fact]
    public async Task Known_defect_mailgun_service_replaces_attachments_with_empty_ones()
    {
        var service = new MailgunEmailService(NullLogger<MailgunEmailService>.Instance);
        // The constructor installs the real Mailgun sender globally. Replacing it keeps the test offline.
        var sender = new CapturingSender();
        Email.DefaultSender = sender;
        var message = new EmailMessage("Subject", "<p>Body</p>",
            [new EmailAttachment("lease.pdf", "application/pdf", [1, 2, 3])]);

        var sent = await service.SendAsync(new EmailRecipient("grace@example.com", "Grace"), message);

        Assert.True(sent);
        var email = Assert.Single(sender.Sent);
        Assert.Equal("grace@example.com", Assert.Single(email.ToAddresses).EmailAddress);
        Assert.Equal(TestEnvironment.ServiceEmail, email.FromAddress.EmailAddress);
        Assert.True(email.IsHtml);
        var attachment = Assert.Single(email.Attachments);
        Assert.Null(attachment.Filename);
        Assert.Null(attachment.ContentType);
        Assert.Null(attachment.Data);
    }

    private sealed class CapturingSender : ISender
    {
        public List<EmailData> Sent { get; } = [];

        public SendResponse Send(IFluentEmail email, CancellationToken? token = null)
        {
            Sent.Add(email.Data);
            return new SendResponse();
        }

        public Task<SendResponse> SendAsync(IFluentEmail email, CancellationToken? token = null) =>
            Task.FromResult(Send(email, token));
    }
}
