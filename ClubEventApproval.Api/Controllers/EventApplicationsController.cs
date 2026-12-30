using System.Security.Claims;
using ClubEventApproval.Api.DTOs;
using ClubEventApproval.Api.Entities;
using ClubEventApproval.Api.Exceptions;
using ClubEventApproval.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClubEventApproval.Api.Controllers;

[ApiController]
[Route("api/applications")]
[Authorize]
public class EventApplicationsController : ControllerBase
{
    private readonly IEventApplicationService _service;

    public EventApplicationsController(IEventApplicationService service)
    {
        _service = service;
    }

    /// <summary>
    /// Sayfalanmış etkinlik başvurularını döner. Kulüp temsilcileri yalnızca kendi başvurularını görür.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EventApplicationSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EventApplicationSummaryDto>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 8,
        [FromQuery] EventStatus? status = null,
        [FromQuery] EventCategory? category = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var result = await _service.GetPagedAsync(userId, role, pageNumber, pageSize, status, category, search, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Kullanıcının rolüne göre durum bazlı başvuru istatistiklerini döner.
    /// </summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApplicationStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationStatsDto>> GetStats(CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var stats = await _service.GetStatsAsync(userId, role, cancellationToken);
        return Ok(stats);
    }

    /// <summary>
    /// Başvurunun tüm detaylarını ve 1-N yazışma/inceleme geçmişini döner.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EventApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventApplicationDetailDto>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var result = await _service.GetByIdAsync(id, userId, role, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Yeni bir etkinlik başvurusu oluşturur (yalnızca Kulüp Temsilcisi).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.ClubRepresentative))]
    [ProducesResponseType(typeof(EventApplicationDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventApplicationDetailDto>> Create(
        [FromBody] CreateEventApplicationDto dto,
        CancellationToken cancellationToken = default)
    {
        var (userId, _) = GetCurrentUser();
        var created = await _service.CreateAsync(dto, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Revizyon istenmiş bir başvuruyu günceller ve yeniden incelemeye gönderir.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = nameof(UserRole.ClubRepresentative))]
    [ProducesResponseType(typeof(EventApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventApplicationDetailDto>> UpdateAndResubmit(
        int id,
        [FromBody] UpdateEventApplicationDto dto,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var updated = await _service.UpdateAndResubmitAsync(id, dto, userId, role, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Başvurunun durumunu değiştirir (Onay, Ret, Revizyon Talebi veya İptal).
    /// </summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(EventApplicationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EventApplicationDetailDto>> ChangeStatus(
        int id,
        [FromBody] ChangeApplicationStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var updated = await _service.ChangeStatusAsync(id, dto, userId, role, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Başvuruya yeni bir yazışma mesajı veya inceleme notu ekler ve SignalR odasına canlı yayınlar.
    /// </summary>
    [HttpPost("{id:int}/reviews")]
    [ProducesResponseType(typeof(ReviewItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReviewItemDto>> AddReview(
        int id,
        [FromBody] CreateReviewDto dto,
        CancellationToken cancellationToken = default)
    {
        var (userId, role) = GetCurrentUser();
        var review = await _service.AddReviewAsync(id, dto, userId, role, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, review);
    }

    private (int UserId, UserRole Role) GetCurrentUser()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleValue = User.FindFirstValue(ClaimTypes.Role);

        if (!int.TryParse(idValue, out var userId) || !Enum.TryParse<UserRole>(roleValue, out var role))
        {
            throw new UnauthorizedAppException("Geçersiz oturum bilgisi.");
        }

        return (userId, role);
    }
}
