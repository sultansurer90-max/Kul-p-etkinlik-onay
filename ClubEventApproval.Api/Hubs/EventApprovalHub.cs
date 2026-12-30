using System.Security.Claims;
using ClubEventApproval.Api.Entities;
using ClubEventApproval.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ClubEventApproval.Api.Hubs;

[Authorize]
public class EventApprovalHub : Hub
{
    public const string DashboardGroup = "dashboard";

    private readonly IGenericRepository<EventApplication> _applicationRepository;
    private readonly ILogger<EventApprovalHub> _logger;

    public EventApprovalHub(
        IGenericRepository<EventApplication> applicationRepository,
        ILogger<EventApprovalHub> logger)
    {
        _applicationRepository = applicationRepository;
        _logger = logger;
    }

    public static string GetApplicationRoomName(int applicationId) => $"application-{applicationId}";
    public static string GetUserRoomName(int userId) => $"user-{userId}";

    public async Task JoinDashboard()
    {
        var role = Context.User?.FindFirstValue(ClaimTypes.Role);
        if (role is nameof(UserRole.Advisor) or nameof(UserRole.SksOfficer))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, DashboardGroup);
        }

        if (int.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetUserRoomName(userId));
        }

        _logger.LogInformation("SignalR dashboard bağlantısı: {ConnectionId} ({Role})", Context.ConnectionId, role);
    }

    public async Task LeaveDashboard()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, DashboardGroup);

        if (int.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetUserRoomName(userId));
        }
    }

    public async Task JoinApplicationRoom(int applicationId)
    {
        var userIdClaim = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = Context.User?.FindFirstValue(ClaimTypes.Role);

        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new HubException("Kullanıcı kimliği doğrulanamadı.");
        }

        var application = await _applicationRepository.GetByIdAsync(applicationId);
        if (application is null)
        {
            throw new HubException("Başvuru bulunamadı.");
        }

        var isReviewer = role is nameof(UserRole.Advisor) or nameof(UserRole.SksOfficer);
        if (!isReviewer && application.ApplicantUserId != userId)
        {
            throw new HubException("Bu başvurunun canlı odasına katılma yetkiniz yok.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GetApplicationRoomName(applicationId));
        _logger.LogInformation(
            "SignalR odasına katılım: User {UserId} -> {Room}",
            userId,
            GetApplicationRoomName(applicationId));
    }

    public async Task LeaveApplicationRoom(int applicationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetApplicationRoomName(applicationId));
    }
}
