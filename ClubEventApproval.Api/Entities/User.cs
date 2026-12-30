namespace ClubEventApproval.Api.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.ClubRepresentative;
    public string? ClubName { get; set; }
    public string? StudentNumber { get; set; }
    public string? Department { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<EventApplication> Applications { get; set; } = new List<EventApplication>();
    public ICollection<EventApplication> ReviewedApplications { get; set; } = new List<EventApplication>();
    public ICollection<ApplicationReview> Reviews { get; set; } = new List<ApplicationReview>();
}
