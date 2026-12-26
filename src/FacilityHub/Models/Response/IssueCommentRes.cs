namespace FacilityHub.Models.Response;

public class IssueCommentRes
{
    public Guid Id { get; set; }

    public string Body { get; set; } = null!;

    public string? AuthorName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
