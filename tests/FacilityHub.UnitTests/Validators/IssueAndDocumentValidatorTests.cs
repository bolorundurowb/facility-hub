using FacilityHub.Enums;
using FacilityHub.Models.Request;
using FacilityHub.Validators;
using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Http;

namespace FacilityHub.UnitTests.Validators;

public class IssueAndDocumentValidatorTests
{
    [Fact]
    public void ReportIssueAcceptsTextAtTheMaximumLengths()
    {
        var request = IssueRequest();
        request.Description = new string('d', 4096);
        request.Location = new string('l', 256);
        request.RemedialAction = new string('r', 512);

        new ReportIssueReqValidator().TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ReportIssueRejectsTextAboveTheMaximumLengths()
    {
        var request = IssueRequest();
        request.Description = new string('d', 4097);
        request.Location = new string('l', 257);
        request.RemedialAction = new string('r', 513);

        var result = new ReportIssueReqValidator().TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Description);
        result.ShouldHaveValidationErrorFor(x => x.Location);
        result.ShouldHaveValidationErrorFor(x => x.RemedialAction);
    }

    [Fact]
    public void IssueListAcceptsTheDefaultPagingValues() =>
        new IssueListReqValidator().TestValidate(new IssueListReq()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void IssueListRejectsAFiledToDateBeforeTheFiledFromDate()
    {
        new IssueListReqValidator()
            .TestValidate(new IssueListReq
            {
                FiledFrom = new DateOnly(2024, 3, 12),
                FiledTo = new DateOnly(2024, 3, 11)
            })
            .ShouldHaveValidationErrorFor(x => x.FiledTo)
            .WithErrorMessage("The filed-to date cannot be before the filed-from date");
    }

    [Fact]
    public void ReportIssueRequiresEveryFieldExceptTheRemedialActionAndPriority()
    {
        var result = new ReportIssueReqValidator().TestValidate(new ReportIssueReq());

        result.ShouldHaveValidationErrorFor(x => x.FacilityId);
        result.ShouldHaveValidationErrorFor(x => x.OccurredAt);
        result.ShouldHaveValidationErrorFor(x => x.Description);
        result.ShouldHaveValidationErrorFor(x => x.Location);
        result.ShouldHaveValidationErrorFor(x => x.Category);
        result.ShouldNotHaveValidationErrorFor(x => x.RemedialAction);
        result.ShouldNotHaveValidationErrorFor(x => x.Priority);
    }

    [Fact]
    public void ReportIssueAcceptsEveryPriorityAndCategory()
    {
        foreach (var priority in Enum.GetValues<IssuePriority>())
        {
            var request = IssueRequest();
            request.Priority = priority;
            new ReportIssueReqValidator().TestValidate(request).ShouldNotHaveAnyValidationErrors();
        }

        foreach (var category in Enum.GetValues<IssueCategory>())
        {
            var request = IssueRequest();
            request.Category = category;
            new ReportIssueReqValidator().TestValidate(request).ShouldNotHaveAnyValidationErrors();
        }
    }

    [Fact]
    public void ReportIssueRejectsUnknownPriorityAndCategoryValues()
    {
        var request = IssueRequest();
        request.Priority = (IssuePriority)999;
        request.Category = (IssueCategory)999;

        var result = new ReportIssueReqValidator().TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Priority);
        result.ShouldHaveValidationErrorFor(x => x.Category);
    }

    [Fact]
    public void UpdatingPriorityRequiresAKnownValue()
    {
        new UpdateIssuePriorityReqValidator()
            .TestValidate(new UpdateIssuePriorityReq())
            .ShouldHaveValidationErrorFor(x => x.Priority);

        new UpdateIssuePriorityReqValidator()
            .TestValidate(new UpdateIssuePriorityReq { Priority = (IssuePriority)999 })
            .ShouldHaveValidationErrorFor(x => x.Priority);

        new UpdateIssuePriorityReqValidator()
            .TestValidate(new UpdateIssuePriorityReq { Priority = IssuePriority.High })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CommentAcceptsTextAtTheMaximumLength()
    {
        new AddIssueCommentReqValidator()
            .TestValidate(new AddIssueCommentReq { Body = new string('c', 4096) })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CommentRejectsEmptyOrOverlongText()
    {
        new AddIssueCommentReqValidator()
            .TestValidate(new AddIssueCommentReq())
            .ShouldHaveValidationErrorFor(x => x.Body);

        new AddIssueCommentReqValidator()
            .TestValidate(new AddIssueCommentReq { Body = "   " })
            .ShouldHaveValidationErrorFor(x => x.Body);

        new AddIssueCommentReqValidator()
            .TestValidate(new AddIssueCommentReq { Body = new string('c', 4097) })
            .ShouldHaveValidationErrorFor(x => x.Body);
    }

    [Fact]
    public void ReopenIssueRequiresAReason()
    {
        var result = new ReopenIssueReqValidator().TestValidate(new ReopenIssueReq());

        result.ShouldHaveValidationErrorFor(x => x.Reason)
            .WithErrorMessage("Reason is required.")
            .Only();
    }

    [Fact]
    public void ReopenIssueRejectsAReasonAboveTheMaximumLength()
    {
        var result = new ReopenIssueReqValidator()
            .TestValidate(new ReopenIssueReq { Reason = new string('r', 1025) });

        result.ShouldHaveValidationErrorFor(x => x.Reason)
            .WithErrorMessage("Reason must not exceed 1024 characters.")
            .Only();
    }

    [Fact]
    public void ReopenIssueAcceptsAReasonAtTheMaximumLength()
    {
        new ReopenIssueReqValidator()
            .TestValidate(new ReopenIssueReq { Reason = new string('r', 1024) })
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ReportIssueRejectsATimeInTheFuture()
    {
        var request = IssueRequest();
        request.OccurredAt = DateTimeOffset.UtcNow.AddHours(1);

        new ReportIssueReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.OccurredAt)
            .WithErrorMessage("The issue must have occurred in the past")
            .Only();
    }

    [Theory]
    [InlineData("lease.pdf", true, true)]
    [InlineData("photo.jpg", true, true)]
    [InlineData("lease.docx", true, false)]
    [InlineData("rent.xlsx", true, false)]
    [InlineData("clip.mp4", false, true)]
    [InlineData("photo.webp", false, true)]
    [InlineData("script.exe", false, false)]
    [InlineData("no-extension", false, false)]
    public void AcceptedFileTypesDifferBetweenFacilitiesAndIssues(string fileName, bool validForFacility,
        bool validForIssue)
    {
        var file = File(fileName);

        ValidateForFacility(file).IsValid.Must().Be(validForFacility);
        ValidateForIssue(file).IsValid.Must().Be(validForIssue);
    }

    [Theory]
    [InlineData("LEASE.PDF", true, true)]
    [InlineData("photo.Jpg", true, true)]
    [InlineData("LEASE.DOCX", true, false)]
    [InlineData("CLIP.MP4", false, true)]
    [InlineData("SCRIPT.EXE", false, false)]
    public void FileExtensionsAreComparedWithoutRegardToCase(string fileName, bool validForFacility,
        bool validForIssue)
    {
        var file = File(fileName);

        ValidateForFacility(file).IsValid.Must().Be(validForFacility);
        ValidateForIssue(file).IsValid.Must().Be(validForIssue);
    }

    [Theory]
    [InlineData(0, "Selected file must not be empty.")]
    [InlineData(Config.MaxDocumentSize + 1, "Selected file is too large.")]
    public void FilesOutsideTheSizeLimitsAreRejected(long size, string message)
    {
        var file = File("lease.pdf", size);

        ValidateForFacility(file).ShouldHaveValidationErrorFor(x => x.File).WithErrorMessage(message).Only();
        ValidateForIssue(file).ShouldHaveValidationErrorFor(x => x.File).WithErrorMessage(message).Only();
    }

    [Fact]
    public void AFileOfExactlyTheMaximumSizeIsAccepted()
    {
        var file = File("lease.pdf", Config.MaxDocumentSize);

        ValidateForFacility(file).ShouldNotHaveAnyValidationErrors();
        ValidateForIssue(file).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AMissingFileIsReportedWithoutThrowing()
    {
        ValidateForFacility(null).ShouldHaveValidationErrorFor(x => x.File).WithErrorMessage("A file is required.");
        ValidateForIssue(null).ShouldHaveValidationErrorFor(x => x.File).WithErrorMessage("A file is required.");
    }

    [Fact]
    public void UnknownDocumentTypesAreRejected()
    {
        var file = File("lease.pdf");

        new UploadDocumentReqValidator()
            .TestValidate(new UploadDocumentReq { File = file, Type = (DocumentType)999 })
            .ShouldHaveValidationErrorFor(x => x.Type);
        new UploadIssueDocumentReqValidator()
            .TestValidate(new UploadIssueDocumentReq { File = file, Type = (DocumentType)999 })
            .ShouldHaveValidationErrorFor(x => x.Type);
    }

    [Fact]
    public void ScheduleRepairAcceptsARequestWithoutAWindow()
    {
        new ReadyToRepairReqValidator().TestValidate(new ReadyToRepairReq())
            .ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ScheduleRepairAcceptsAFutureDateWithAnOrderedWindow()
    {
        var request = new ReadyToRepairReq
        {
            ScheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            ScheduledRepairStartTime = new TimeOnly(9, 0),
            ScheduledRepairEndTime = new TimeOnly(12, 0)
        };

        new ReadyToRepairReqValidator().TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ScheduleRepairAcceptsTodayWhenNoTimesAreSet()
    {
        var request = new ReadyToRepairReq
        {
            ScheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        new ReadyToRepairReqValidator().TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ScheduleRepairRejectsADateInThePast()
    {
        var request = new ReadyToRepairReq
        {
            ScheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))
        };

        new ReadyToRepairReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.ScheduledRepairDate)
            .WithErrorMessage("The scheduled repair window cannot be in the past.")
            .Only();
    }

    [Fact]
    public void ScheduleRepairRejectsAnEndTimeBeforeTheStartTime()
    {
        var request = new ReadyToRepairReq
        {
            ScheduledRepairDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            ScheduledRepairStartTime = new TimeOnly(12, 0),
            ScheduledRepairEndTime = new TimeOnly(9, 0)
        };

        new ReadyToRepairReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.ScheduledRepairEndTime)
            .WithErrorMessage("The scheduled repair end time cannot be before the start time.")
            .Only();
    }

    [Fact]
    public void ScheduleRepairRequiresADateWhenATimeIsSet()
    {
        var request = new ReadyToRepairReq
        {
            ScheduledRepairStartTime = new TimeOnly(9, 0)
        };

        new ReadyToRepairReqValidator().TestValidate(request)
            .ShouldHaveValidationErrorFor(x => x.ScheduledRepairDate)
            .WithErrorMessage("A scheduled repair date is required when a start or end time is set.")
            .Only();
    }

    private static TestValidationResult<UploadDocumentReq> ValidateForFacility(IFormFile? file) =>
        new UploadDocumentReqValidator()
            .TestValidate(new UploadDocumentReq { File = file!, Type = DocumentType.TenancyAgreement });

    private static TestValidationResult<UploadIssueDocumentReq> ValidateForIssue(IFormFile? file) =>
        new UploadIssueDocumentReqValidator()
            .TestValidate(new UploadIssueDocumentReq { File = file!, Type = DocumentType.IssueEvidence });

    private static FormFile File(string fileName, long size = 100) => new(Stream.Null, 0, size, "File", fileName);

    private static ReportIssueReq IssueRequest() => new()
    {
        FacilityId = Guid.NewGuid(),
        OccurredAt = DateTimeOffset.UtcNow.AddHours(-1),
        Description = "The tap leaks",
        Location = "Kitchen",
        Category = IssueCategory.Plumbing
    };
}
