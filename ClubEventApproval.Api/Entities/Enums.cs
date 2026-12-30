namespace ClubEventApproval.Api.Entities;

public enum UserRole
{
    ClubRepresentative = 1,
    Advisor = 2,
    SksOfficer = 3
}

public enum EventCategory
{
    Seminar = 1,
    Workshop = 2,
    Concert = 3,
    Exhibition = 4,
    SocialResponsibility = 5,
    Sports = 6,
    Trip = 7,
    Other = 8
}

public enum EventStatus
{
    PendingReview = 1,
    RevisionRequested = 2,
    Approved = 3,
    Rejected = 4,
    Cancelled = 5
}

public enum ReviewEntryType
{
    Message = 1,
    RevisionRequest = 2,
    RevisionSubmitted = 3,
    StatusChange = 4,
    ApprovalNote = 5,
    RejectionNote = 6
}
