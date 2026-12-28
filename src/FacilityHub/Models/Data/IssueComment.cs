using System.ComponentModel.DataAnnotations;

namespace FacilityHub.Models.Data;

public class IssueComment : Entity
{
    public Issue Issue { get; private set; }

    public User Author { get; private set; }

    [StringLength(4096)]
    public string Body { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

#pragma warning disable CS8618
    private IssueComment() { }
#pragma warning restore CS8618

    public IssueComment(Issue issue, User author, string body)
    {
        Issue = issue;
        Author = author;
        Body = body.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
