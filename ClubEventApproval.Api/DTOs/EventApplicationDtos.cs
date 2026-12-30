using ClubEventApproval.Api.Entities;

namespace ClubEventApproval.Api.DTOs;

public class CreateEventApplicationDto
{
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
}

public class UpdateEventApplicationDto
{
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
    public string? RevisionSummary { get; set; }
}

public class ChangeApplicationStatusDto
{
    public EventStatus NewStatus { get; set; }
    public string DecisionNote { get; set; } = string.Empty;
}

public class CreateReviewDto
{
    public string Message { get; set; } = string.Empty;
}

public class ReviewItemDto
{
    public int Id { get; set; }
    public int EventApplicationId { get; set; }
    public int AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public UserRole AuthorRole { get; set; }
    public string AuthorRoleLabel { get; set; } = string.Empty;
    public ReviewEntryType EntryType { get; set; }
    public string EntryTypeLabel { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public EventStatus? PreviousStatus { get; set; }
    public EventStatus? NewStatus { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EventApplicationSummaryDto
{
    public int Id { get; set; }
    public string ApplicationCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ClubName { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public string CategoryLabel { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int ExpectedAttendees { get; set; }
    public decimal EstimatedBudget { get; set; }
    public bool RequiresSponsorship { get; set; }
    public bool RequiresSksApproval { get; set; }
    public EventStatus Status { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public int ApplicantUserId { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public int RevisionCount { get; set; }
    public int ReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class EventApplicationDetailDto : EventApplicationSummaryDto
{
    public string Description { get; set; } = string.Empty;
    public bool RequiresAudioVisual { get; set; }
    public string? DecisionNote { get; set; }
    public int? LastReviewedByUserId { get; set; }
    public string? LastReviewedByName { get; set; }
    public string? ApplicantEmail { get; set; }
    public string? ApplicantStudentNumber { get; set; }
    public IReadOnlyList<ReviewItemDto> Reviews { get; set; } = Array.Empty<ReviewItemDto>();
}

public class ApplicationStatsDto
{
    public int Total { get; set; }
    public int PendingReview { get; set; }
    public int RevisionRequested { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int Cancelled { get; set; }
}
