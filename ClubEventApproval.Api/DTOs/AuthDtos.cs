using ClubEventApproval.Api.Entities;

namespace ClubEventApproval.Api.DTOs;

public class RegisterRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ClubName { get; set; } = string.Empty;
    public string? StudentNumber { get; set; }
    public string? Department { get; set; }
}

public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class UserProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string RoleLabel { get; set; } = string.Empty;
    public string? ClubName { get; set; }
    public string? StudentNumber { get; set; }
    public string? Department { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserProfileDto User { get; set; } = null!;
}
