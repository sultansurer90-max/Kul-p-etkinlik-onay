namespace ClubEventApproval.Api.Entities;

public class ApplicationReview
{
    public int Id { get; set; }
    public int EventApplicationId { get; set; }
    public int AuthorUserId { get; set; }
    public ReviewEntryType EntryType { get; set; } = ReviewEntryType.Message;
    public string Message { get; set; } = string.Empty;
    public EventStatus? PreviousStatus { get; set; }
    public EventStatus? NewStatus { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public EventApplication EventApplication { get; set; } = null!;
    public User AuthorUser { get; set; } = null!;
}
