namespace ClubEventApproval.Api.Entities;

public class EventApplication
{
    public int Id { get; set; }
    public string ApplicationCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ClubName { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int ExpectedAttendees { get; set; }
    public decimal EstimatedBudget { get; set; }
    public bool RequiresSponsorship { get; set; }
    public bool RequiresAudioVisual { get; set; }
    public EventStatus Status { get; set; } = EventStatus.PendingReview;
    public int ApplicantUserId { get; set; }
    public int? LastReviewedByUserId { get; set; }
    public string? DecisionNote { get; set; }
    public int RevisionCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User ApplicantUser { get; set; } = null!;
    public User? LastReviewedByUser { get; set; }
    public ICollection<ApplicationReview> Reviews { get; set; } = new List<ApplicationReview>();
}
