using System.Net;
using FacilityHub.Enums;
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
    public async Task ForgotPasswordEmailContainsTheResetLinkInsideTheRootTemplate()
    {
        var userId = Guid.NewGuid();

        var email = await EmailTemplateHelpers.GetForgotPasswordEmailAsync("Ada", userId, "ABCD1234");

        email.Subject.Must().Be("Your password reset code");
        email.Sender.Must().Be(TestEnvironment.ServiceEmail);
        email.Content.Must().Contain("<html");
        email.Content.Must().Contain("<h2>Hey Ada,</h2>");
        WebUtility.HtmlDecode(email.Content).Must().Contain(
            $"{TestEnvironment.FrontendUrl}/auth/reset-password?user-ref={userId:D}&reset-code=ABCD1234");
    }

    [Fact]
    public async Task PasswordChangedEmailGreetsAnUnnamedUserGenerically()
    {
        var email = await EmailTemplateHelpers.GetPasswordChangedEmailAsync(null);

        email.Subject.Must().Be("Your password has been changed");
        email.Content.Must().Contain("<h2>Hey There,</h2>");
        email.Content.Must().Contain("successfully reset");
    }

    [Fact]
    public async Task InvitationEmailNamesTheFacilityRoleAndInviter()
    {
        var invitationId = Guid.NewGuid();
        var claimToken = Guid.NewGuid();
        var expiresAt = new DateTimeOffset(2027, 1, 2, 15, 4, 0, TimeSpan.Zero);

        var email = await EmailTemplateHelpers.GetFacilityContributorInvitationEmailAsync("Grace", null, "Palm Court",
            "Facility Owner", invitationId, claimToken, expiresAt);

        email.Subject.Must().Be("You have been invited to a facility");
        email.Content.Must().Contain("Palm Court");
        email.Content.Must().Contain("a Facility Owner by Someone.");
        email.Content.Must().Contain(invitationId.ToString());
        email.Content.Must().Contain(claimToken.ToString());
        email.Content.Must().Contain("2 January 2027 at 15:04 UTC");
        email.Content.Must().Contain($"/api/invitations/{invitationId}/validate");
        email.Content.Must().Contain($"/api/invitations/{invitationId}/claim");
        WebUtility.HtmlDecode(email.Content).Must().Contain(TestEnvironment.FrontendUrl);
    }

    [Fact]
    public async Task IssueStatusEmailNamesTheFacilityCodeStatusAndLink()
    {
        var issueId = Guid.NewGuid();

        var email = await EmailTemplateHelpers.GetIssueStatusChangedEmailAsync("Tara", "Palm Court", "AB12CD34",
            IssueStatus.RepairScheduled, issueId);

        email.Subject.Must().Be("Issue AB12CD34 is now Repair scheduled");
        email.Content.Must().Contain("<html");
        email.Content.Must().Contain("<h2>Hey Tara,</h2>");
        email.Content.Must().Contain("Issue AB12CD34 at Palm Court is now Repair scheduled.");
        WebUtility.HtmlDecode(email.Content).Must().Contain(
            $"{TestEnvironment.FrontendUrl}/dashboard/issues/{issueId:D}");
    }

    [Fact]
    public async Task IssueStatusEmailGreetsAnUnnamedUserGenericallyAndEncodesValues()
    {
        var email = await EmailTemplateHelpers.GetIssueStatusChangedEmailAsync(null, "<script>alert(1)</script>",
            "ZZ99YY88", IssueStatus.Filed, Guid.NewGuid());

        email.Content.Must().Contain("<h2>Hey There,</h2>");
        email.Content.Must().Contain("is now Filed.");
        email.Content.Must().NotContain("<script>alert(1)</script>");
    }

    [Fact]
    public async Task LeaseExpiryReminderEmailShowsTheExpiryDateFacilityAndLink()
    {
        var facilityId = Guid.NewGuid();
        var email = await EmailTemplateHelpers.GetLeaseExpiryReminderEmailAsync(null, "Palm Court",
            new DateOnly(2027, 1, 2), 30, facilityId);
        email.Subject.Must().Be("Lease expiry reminder for Palm Court");
        email.Content.Must().Contain("<h2>Hey There,</h2>");
        email.Content.Must().Contain("Palm Court ends on 2 January 2027, in 30 days.");
        email.Content.Must().Contain($"{TestEnvironment.FrontendUrl}/dashboard/facilities/{facilityId:D}");
    }

    [Fact]
    public async Task ValuesAreHtmlEncoded()
    {
        var email = await EmailTemplateHelpers.GetFacilityContributorInvitationEmailAsync(null, "Ada",
            "<script>alert(1)</script>", "Facility Owner", Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        email.Content.Must().NotContain("<script>alert(1)</script>");
    }

    [Fact]
    public async Task MailgunServiceSendsAttachmentFilenameContentTypeAndData()
    {
        var service = new MailgunEmailService(NullLogger<MailgunEmailService>.Instance);
        // The constructor installs the real Mailgun sender globally. Replacing it keeps the test offline.
        var sender = new CapturingSender();
        Email.DefaultSender = sender;
        var content = new byte[] { 1, 2, 3 };
        var message = new EmailMessage("Subject", "<p>Body</p>",
            [new EmailAttachment("lease.pdf", "application/pdf", content)]);

        var sent = await service.SendAsync(new EmailRecipient("grace@example.com", "Grace"), message);

        sent.Must().BeTrue();
        sender.Sent.Must().HaveCount(1);
        var email = sender.Sent.Single();
        email.ToAddresses.Must().HaveCount(1);
        email.ToAddresses.Single().EmailAddress.Must().Be("grace@example.com");
        email.FromAddress.EmailAddress.Must().Be(TestEnvironment.ServiceEmail);
        email.IsHtml.Must().BeTrue();
        email.Attachments.Must().HaveCount(1);
        var attachment = email.Attachments.Single();
        attachment.Filename.Must().Be("lease.pdf");
        attachment.ContentType.Must().Be("application/pdf");
        using var data = new MemoryStream();
        await attachment.Data.CopyToAsync(data);
        data.ToArray().Must().BeSequenceEqual(content);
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
