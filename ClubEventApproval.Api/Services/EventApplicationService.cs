using ClubEventApproval.Api.DTOs;
using ClubEventApproval.Api.Entities;
using ClubEventApproval.Api.Exceptions;
using ClubEventApproval.Api.Helpers;
using ClubEventApproval.Api.Hubs;
using ClubEventApproval.Api.Repositories;
using FluentValidation;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ClubEventApproval.Api.Services;

public interface IEventApplicationService
{
    Task<PagedResult<EventApplicationSummaryDto>> GetPagedAsync(
        int currentUserId,
        UserRole currentRole,
        int pageNumber,
        int pageSize,
        EventStatus? status,
        EventCategory? category,
        string? search,
        CancellationToken cancellationToken = default);

    Task<ApplicationStatsDto> GetStatsAsync(
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default);

    Task<EventApplicationDetailDto> GetByIdAsync(
        int id,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default);

    Task<EventApplicationDetailDto> CreateAsync(
        CreateEventApplicationDto dto,
        int currentUserId,
        CancellationToken cancellationToken = default);

    Task<EventApplicationDetailDto> UpdateAndResubmitAsync(
        int id,
        UpdateEventApplicationDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default);

    Task<EventApplicationDetailDto> ChangeStatusAsync(
        int id,
        ChangeApplicationStatusDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default);

    Task<ReviewItemDto> AddReviewAsync(
        int id,
        CreateReviewDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default);
}

public class EventApplicationService : IEventApplicationService
{
    private readonly IGenericRepository<EventApplication> _applicationRepository;
    private readonly IGenericRepository<ApplicationReview> _reviewRepository;
    private readonly IGenericRepository<User> _userRepository;
    private readonly IValidator<CreateEventApplicationDto> _createValidator;
    private readonly IValidator<UpdateEventApplicationDto> _updateValidator;
    private readonly IValidator<ChangeApplicationStatusDto> _statusValidator;
    private readonly IValidator<CreateReviewDto> _reviewValidator;
    private readonly IHubContext<EventApprovalHub> _hubContext;
    private readonly ILogger<EventApplicationService> _logger;

    public EventApplicationService(
        IGenericRepository<EventApplication> applicationRepository,
        IGenericRepository<ApplicationReview> reviewRepository,
        IGenericRepository<User> userRepository,
        IValidator<CreateEventApplicationDto> createValidator,
        IValidator<UpdateEventApplicationDto> updateValidator,
        IValidator<ChangeApplicationStatusDto> statusValidator,
        IValidator<CreateReviewDto> reviewValidator,
        IHubContext<EventApprovalHub> hubContext,
        ILogger<EventApplicationService> logger)
    {
        _applicationRepository = applicationRepository;
        _reviewRepository = reviewRepository;
        _userRepository = userRepository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
        _reviewValidator = reviewValidator;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<PagedResult<EventApplicationSummaryDto>> GetPagedAsync(
        int currentUserId,
        UserRole currentRole,
        int pageNumber,
        int pageSize,
        EventStatus? status,
        EventCategory? category,
        string? search,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _applicationRepository.Query()
            .AsNoTracking()
            .Include(a => a.ApplicantUser)
            .Include(a => a.Reviews)
            .AsQueryable();

        // Veri sahipliği kuralı: Kulüp Temsilcisi yalnızca kendi başvurularını görür.
        if (currentRole == UserRole.ClubRepresentative)
        {
            query = query.Where(a => a.ApplicantUserId == currentUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (category.HasValue)
        {
            query = query.Where(a => a.Category == category.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.ClubName.ToLower().Contains(term) ||
                a.Venue.ToLower().Contains(term) ||
                a.ApplicationCode.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .OrderByDescending(a => a.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = entities.Select(MapToSummary).ToList();

        return new PagedResult<EventApplicationSummaryDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ApplicationStatsDto> GetStatsAsync(
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default)
    {
        var query = _applicationRepository.Query().AsNoTracking();

        if (currentRole == UserRole.ClubRepresentative)
        {
            query = query.Where(a => a.ApplicantUserId == currentUserId);
        }

        var counts = await query
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int GetCount(EventStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        return new ApplicationStatsDto
        {
            Total = counts.Sum(c => c.Count),
            PendingReview = GetCount(EventStatus.PendingReview),
            RevisionRequested = GetCount(EventStatus.RevisionRequested),
            Approved = GetCount(EventStatus.Approved),
            Rejected = GetCount(EventStatus.Rejected),
            Cancelled = GetCount(EventStatus.Cancelled)
        };
    }

    public async Task<EventApplicationDetailDto> GetByIdAsync(
        int id,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default)
    {
        var application = await LoadDetailEntityAsync(id, cancellationToken)
            ?? throw new NotFoundException("Etkinlik başvurusu bulunamadı.");

        EnsureCanView(application, currentUserId, currentRole);

        return MapToDetail(application);
    }

    public async Task<EventApplicationDetailDto> CreateAsync(
        CreateEventApplicationDto dto,
        int currentUserId,
        CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var applicant = await _userRepository.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("Başvuru sahibi kullanıcı bulunamadı.");

        var startUtc = NormalizeToUtc(dto.StartDateTime);
        var endUtc = NormalizeToUtc(dto.EndDateTime);

        // Özgün İş Kuralı 1: Sponsorluk + 150+ katılımcı için detaylı açıklama zorunluluğu
        ValidateSponsorshipRule(dto.RequiresSponsorship, dto.ExpectedAttendees, dto.Description);

        // Özgün İş Kuralı 2: Mekan ve zaman çakışması engeli
        await EnsureNoVenueConflictAsync(dto.Venue, startUtc, endUtc, null, cancellationToken);

        var now = DateTime.UtcNow;
        var yearCount = await _applicationRepository.CountAsync(
            a => a.CreatedAt.Year == now.Year,
            cancellationToken);
        var code = $"ETK-{now.Year}-{yearCount + 1:D4}";

        // Güvenli benzersiz kod üretimi
        while (await _applicationRepository.AnyAsync(a => a.ApplicationCode == code, cancellationToken))
        {
            yearCount++;
            code = $"ETK-{now.Year}-{yearCount + 1:D4}";
        }

        var application = new EventApplication
        {
            ApplicationCode = code,
            Title = dto.Title.Trim(),
            ClubName = dto.ClubName.Trim(),
            Category = dto.Category,
            Description = dto.Description.Trim(),
            Venue = dto.Venue.Trim(),
            StartDateTime = startUtc,
            EndDateTime = endUtc,
            ExpectedAttendees = dto.ExpectedAttendees,
            EstimatedBudget = dto.EstimatedBudget,
            RequiresSponsorship = dto.RequiresSponsorship,
            RequiresAudioVisual = dto.RequiresAudioVisual,
            Status = EventStatus.PendingReview,
            ApplicantUserId = currentUserId,
            RevisionCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        application.Reviews.Add(new ApplicationReview
        {
            AuthorUserId = currentUserId,
            EntryType = ReviewEntryType.StatusChange,
            Message = "Etkinlik başvurusu oluşturuldu ve danışman / SKS incelemesine gönderildi.",
            PreviousStatus = null,
            NewStatus = EventStatus.PendingReview,
            CreatedAt = now
        });

        await _applicationRepository.AddAsync(application, cancellationToken);
        await _applicationRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Yeni etkinlik başvurusu oluşturuldu: {Code} (User {UserId}, Venue: {Venue}, Budget: {Budget})",
            application.ApplicationCode,
            currentUserId,
            application.Venue,
            application.EstimatedBudget);

        var detailed = await LoadDetailEntityAsync(application.Id, cancellationToken)
            ?? throw new NotFoundException("Oluşturulan başvuru yüklenemedi.");
        var resultDto = MapToDetail(detailed);

        // SignalR: Dashboard (danışman/SKS) ve başvuru sahibinin odasına canlı bildirim
        await _hubContext.Clients
            .Groups(EventApprovalHub.DashboardGroup, EventApprovalHub.GetUserRoomName(currentUserId))
            .SendAsync("ApplicationCreated", MapToSummary(detailed), cancellationToken);

        return resultDto;
    }

    public async Task<EventApplicationDetailDto> UpdateAndResubmitAsync(
        int id,
        UpdateEventApplicationDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default)
    {
        var validation = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var application = await LoadDetailEntityAsync(id, cancellationToken)
            ?? throw new NotFoundException("Etkinlik başvurusu bulunamadı.");

        if (currentRole != UserRole.ClubRepresentative || application.ApplicantUserId != currentUserId)
        {
            throw new ForbiddenAccessException("Yalnızca başvuru sahibi kulüp temsilcisi revizyon düzenlemesi yapabilir.");
        }

        if (application.Status.IsFinal())
        {
            throw new BusinessRuleException("Onaylanmış, reddedilmiş veya iptal edilmiş bir başvuru üzerinde değişiklik yapılamaz.");
        }

        if (application.Status != EventStatus.RevisionRequested)
        {
            throw new BusinessRuleException("Başvuru yalnızca 'Revizyon İstendi' durumundayken güncellenip yeniden gönderilebilir.");
        }

        var startUtc = NormalizeToUtc(dto.StartDateTime);
        var endUtc = NormalizeToUtc(dto.EndDateTime);

        ValidateSponsorshipRule(dto.RequiresSponsorship, dto.ExpectedAttendees, dto.Description);
        await EnsureNoVenueConflictAsync(dto.Venue, startUtc, endUtc, application.Id, cancellationToken);

        var previousStatus = application.Status;
        var now = DateTime.UtcNow;

        application.Title = dto.Title.Trim();
        application.ClubName = dto.ClubName.Trim();
        application.Category = dto.Category;
        application.Description = dto.Description.Trim();
        application.Venue = dto.Venue.Trim();
        application.StartDateTime = startUtc;
        application.EndDateTime = endUtc;
        application.ExpectedAttendees = dto.ExpectedAttendees;
        application.EstimatedBudget = dto.EstimatedBudget;
        application.RequiresSponsorship = dto.RequiresSponsorship;
        application.RequiresAudioVisual = dto.RequiresAudioVisual;
        application.Status = EventStatus.PendingReview;
        application.RevisionCount += 1;
        application.UpdatedAt = now;

        var summaryText = string.IsNullOrWhiteSpace(dto.RevisionSummary)
            ? $"Revizyon #{application.RevisionCount} tamamlanarak tekrar incelemeye gönderildi."
            : $"Revizyon #{application.RevisionCount} gönderildi: {dto.RevisionSummary.Trim()}";

        var review = new ApplicationReview
        {
            EventApplicationId = application.Id,
            AuthorUserId = currentUserId,
            EntryType = ReviewEntryType.RevisionSubmitted,
            Message = summaryText,
            PreviousStatus = previousStatus,
            NewStatus = EventStatus.PendingReview,
            CreatedAt = now
        };

        await _reviewRepository.AddAsync(review, cancellationToken);
        await _applicationRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Başvuru revize edilip yeniden gönderildi: {Code} (Rev #{Count})", application.ApplicationCode, application.RevisionCount);

        var updated = await LoadDetailEntityAsync(application.Id, cancellationToken)
            ?? throw new NotFoundException("Başvuru yeniden yüklenemedi.");
        var detailDto = MapToDetail(updated);
        var reviewDto = detailDto.Reviews.OrderByDescending(r => r.CreatedAt).First();

        var room = EventApprovalHub.GetApplicationRoomName(id);
        await _hubContext.Clients.Group(room).SendAsync("ReviewAdded", reviewDto, cancellationToken);
        await _hubContext.Clients
            .Groups(room, EventApprovalHub.DashboardGroup, EventApprovalHub.GetUserRoomName(application.ApplicantUserId))
            .SendAsync("ApplicationUpdated", detailDto, cancellationToken);

        return detailDto;
    }

    public async Task<EventApplicationDetailDto> ChangeStatusAsync(
        int id,
        ChangeApplicationStatusDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default)
    {
        var validation = await _statusValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var application = await LoadDetailEntityAsync(id, cancellationToken)
            ?? throw new NotFoundException("Etkinlik başvurusu bulunamadı.");

        EnsureCanView(application, currentUserId, currentRole);

        if (application.Status.IsFinal())
        {
            throw new BusinessRuleException("Nihai duruma (Onaylandı, Reddedildi veya İptal Edildi) ulaşmış başvuruların durumu değiştirilemez.");
        }

        if (application.Status == dto.NewStatus)
        {
            throw new BusinessRuleException($"Başvuru zaten '{dto.NewStatus.ToLabel()}' durumundadır.");
        }

        // Rol ve durum geçişi yetkilendirmesi + State Machine kuralları
        ValidateTransition(application, dto.NewStatus, currentRole);

        // Onaylanırken mekan çakışması son kez doğrulanır
        if (dto.NewStatus == EventStatus.Approved)
        {
            await EnsureNoVenueConflictAsync(
                application.Venue,
                application.StartDateTime,
                application.EndDateTime,
                application.Id,
                cancellationToken);
        }

        var previousStatus = application.Status;
        var now = DateTime.UtcNow;

        application.Status = dto.NewStatus;
        application.LastReviewedByUserId = currentUserId;
        application.DecisionNote = string.IsNullOrWhiteSpace(dto.DecisionNote) ? null : dto.DecisionNote.Trim();
        application.UpdatedAt = now;

        var entryType = dto.NewStatus switch
        {
            EventStatus.RevisionRequested => ReviewEntryType.RevisionRequest,
            EventStatus.Approved => ReviewEntryType.ApprovalNote,
            EventStatus.Rejected => ReviewEntryType.RejectionNote,
            _ => ReviewEntryType.StatusChange
        };

        var message = string.IsNullOrWhiteSpace(dto.DecisionNote)
            ? $"Başvuru durumu '{previousStatus.ToLabel()}' durumundan '{dto.NewStatus.ToLabel()}' durumuna güncellendi."
            : dto.DecisionNote.Trim();

        var review = new ApplicationReview
        {
            EventApplicationId = application.Id,
            AuthorUserId = currentUserId,
            EntryType = entryType,
            Message = message,
            PreviousStatus = previousStatus,
            NewStatus = dto.NewStatus,
            CreatedAt = now
        };

        await _reviewRepository.AddAsync(review, cancellationToken);
        await _applicationRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Başvuru durumu değişti: {Code} | {Prev} -> {Next} | By User {UserId} ({Role})",
            application.ApplicationCode,
            previousStatus,
            dto.NewStatus,
            currentUserId,
            currentRole);

        var updated = await LoadDetailEntityAsync(application.Id, cancellationToken)
            ?? throw new NotFoundException("Başvuru yeniden yüklenemedi.");
        var detailDto = MapToDetail(updated);
        var reviewDto = detailDto.Reviews.OrderByDescending(r => r.CreatedAt).First();

        var room = EventApprovalHub.GetApplicationRoomName(id);
        await _hubContext.Clients.Group(room).SendAsync("ReviewAdded", reviewDto, cancellationToken);
        await _hubContext.Clients
            .Groups(room, EventApprovalHub.DashboardGroup, EventApprovalHub.GetUserRoomName(application.ApplicantUserId))
            .SendAsync("StatusChanged", new
            {
                applicationId = detailDto.Id,
                applicationCode = detailDto.ApplicationCode,
                previousStatus,
                newStatus = detailDto.Status,
                newStatusLabel = detailDto.StatusLabel,
                decisionNote = detailDto.DecisionNote,
                lastReviewedByName = detailDto.LastReviewedByName,
                updatedAt = detailDto.UpdatedAt
            }, cancellationToken);

        return detailDto;
    }

    public async Task<ReviewItemDto> AddReviewAsync(
        int id,
        CreateReviewDto dto,
        int currentUserId,
        UserRole currentRole,
        CancellationToken cancellationToken = default)
    {
        var validation = await _reviewValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var application = await _applicationRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Etkinlik başvurusu bulunamadı.");

        EnsureCanView(application, currentUserId, currentRole);

        if (application.Status.IsFinal())
        {
            throw new BusinessRuleException("Kapanmış (Onaylandı, Reddedildi veya İptal Edildi) başvurulara yeni mesaj veya inceleme notu eklenemez.");
        }

        var author = await _userRepository.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        var now = DateTime.UtcNow;
        var review = new ApplicationReview
        {
            EventApplicationId = application.Id,
            AuthorUserId = currentUserId,
            EntryType = ReviewEntryType.Message,
            Message = dto.Message.Trim(),
            CreatedAt = now
        };

        application.UpdatedAt = now;

        await _reviewRepository.AddAsync(review, cancellationToken);
        await _applicationRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Yeni yazışma eklendi: {Code} | Author {UserId} ({Role})",
            application.ApplicationCode,
            currentUserId,
            currentRole);

        var reviewDto = new ReviewItemDto
        {
            Id = review.Id,
            EventApplicationId = review.EventApplicationId,
            AuthorUserId = author.Id,
            AuthorName = author.FullName,
            AuthorRole = author.Role,
            AuthorRoleLabel = author.Role.ToLabel(),
            EntryType = review.EntryType,
            EntryTypeLabel = review.EntryType.ToLabel(),
            Message = review.Message,
            CreatedAt = review.CreatedAt
        };

        await _hubContext.Clients
            .Group(EventApprovalHub.GetApplicationRoomName(id))
            .SendAsync("ReviewAdded", reviewDto, cancellationToken);

        return reviewDto;
    }

    private async Task<EventApplication?> LoadDetailEntityAsync(int id, CancellationToken cancellationToken)
    {
        return await _applicationRepository.Query()
            .Include(a => a.ApplicantUser)
            .Include(a => a.LastReviewedByUser)
            .Include(a => a.Reviews)
                .ThenInclude(r => r.AuthorUser)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    private static void EnsureCanView(EventApplication application, int currentUserId, UserRole currentRole)
    {
        var isReviewer = currentRole is UserRole.Advisor or UserRole.SksOfficer;
        if (!isReviewer && application.ApplicantUserId != currentUserId)
        {
            throw new ForbiddenAccessException("Bu başvuruya erişim yetkiniz bulunmamaktadır.");
        }
    }

    private static void ValidateTransition(EventApplication application, EventStatus newStatus, UserRole currentRole)
    {
        if (currentRole == UserRole.ClubRepresentative)
        {
            if (newStatus != EventStatus.Cancelled)
            {
                throw new ForbiddenAccessException("Kulüp temsilcileri yalnızca kendi başvurularını iptal edebilir; onay, ret veya revizyon talebi veremez.");
            }
            return;
        }

        // Advisor ve SksOfficer kuralları
        if (newStatus == EventStatus.Cancelled)
        {
            throw new BusinessRuleException("Başvuru iptali yalnızca başvuru sahibi kulüp temsilcisi tarafından yapılabilir.");
        }

        if (newStatus == EventStatus.PendingReview)
        {
            throw new BusinessRuleException("Yetkililer başvuruyu doğrudan 'İncelemede' durumuna alamaz; kulüp temsilcisi revizyon gönderdiğinde bu duruma geçer.");
        }

        if (application.Status == EventStatus.RevisionRequested && newStatus == EventStatus.Approved)
        {
            throw new BusinessRuleException("Revizyon bekleyen bir başvuru doğrudan onaylanamaz. Önce kulübün düzenleme yapıp yeniden göndermesi gerekir.");
        }

        if (application.Status == EventStatus.RevisionRequested && newStatus == EventStatus.RevisionRequested)
        {
            throw new BusinessRuleException("Başvuru için zaten revizyon istenmiş durumdadır.");
        }

        // Özgün İş Kuralı 3: 25.000 TL üzeri bütçeli etkinliklere yalnızca SKS Yetkilisi nihai onay verebilir.
        if (newStatus == EventStatus.Approved &&
            currentRole == UserRole.Advisor &&
            application.EstimatedBudget > DomainLabels.SksApprovalBudgetThreshold)
        {
            throw new BusinessRuleException(
                $"{DomainLabels.SksApprovalBudgetThreshold:N0} TL üzeri bütçeli etkinlikler (mevcut: {application.EstimatedBudget:N2} TL) yalnızca SKS Yetkilisi tarafından nihai olarak onaylanabilir.");
        }
    }

    private static void ValidateSponsorshipRule(bool requiresSponsorship, int expectedAttendees, string description)
    {
        if (requiresSponsorship && expectedAttendees > 150 && description.Trim().Length < 60)
        {
            throw new BusinessRuleException(
                "Dış sponsorluk içeren ve 150 kişiden fazla katılımcı beklenen etkinliklerde açıklama alanında en az 60 karakterlik detaylı program ve sponsor bilgisi yer almalıdır.");
        }
    }

    private async Task EnsureNoVenueConflictAsync(
        string venue,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeApplicationId,
        CancellationToken cancellationToken)
    {
        var normalizedVenue = venue.Trim().ToLower();

        var conflict = await _applicationRepository.Query()
            .AsNoTracking()
            .Where(a =>
                (!excludeApplicationId.HasValue || a.Id != excludeApplicationId.Value) &&
                (a.Status == EventStatus.Approved || a.Status == EventStatus.PendingReview) &&
                a.Venue.ToLower() == normalizedVenue &&
                a.StartDateTime < endUtc &&
                a.EndDateTime > startUtc)
            .Select(a => new { a.ApplicationCode, a.Title, a.StartDateTime, a.EndDateTime })
            .FirstOrDefaultAsync(cancellationToken);

        if (conflict is not null)
        {
            throw new BusinessRuleException(
                $"'{venue.Trim()}' mekanında seçilen tarih aralığında başka bir etkinlik ({conflict.ApplicationCode} - {conflict.Title}) ile çakışma bulunmaktadır. Lütfen farklı bir mekan veya saat aralığı seçiniz.");
        }
    }

    private static DateTime NormalizeToUtc(DateTime dt) => dt.Kind switch
    {
        DateTimeKind.Utc => dt,
        DateTimeKind.Local => dt.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dt, DateTimeKind.Utc)
    };

    private static EventApplicationSummaryDto MapToSummary(EventApplication a) => new()
    {
        Id = a.Id,
        ApplicationCode = a.ApplicationCode,
        Title = a.Title,
        ClubName = a.ClubName,
        Category = a.Category,
        CategoryLabel = a.Category.ToLabel(),
        Venue = a.Venue,
        StartDateTime = a.StartDateTime,
        EndDateTime = a.EndDateTime,
        ExpectedAttendees = a.ExpectedAttendees,
        EstimatedBudget = a.EstimatedBudget,
        RequiresSponsorship = a.RequiresSponsorship,
        RequiresSksApproval = a.EstimatedBudget > DomainLabels.SksApprovalBudgetThreshold,
        Status = a.Status,
        StatusLabel = a.Status.ToLabel(),
        ApplicantUserId = a.ApplicantUserId,
        ApplicantName = a.ApplicantUser?.FullName ?? string.Empty,
        RevisionCount = a.RevisionCount,
        ReviewCount = a.Reviews?.Count ?? 0,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };

    private static EventApplicationDetailDto MapToDetail(EventApplication a) => new()
    {
        Id = a.Id,
        ApplicationCode = a.ApplicationCode,
        Title = a.Title,
        ClubName = a.ClubName,
        Category = a.Category,
        CategoryLabel = a.Category.ToLabel(),
        Description = a.Description,
        Venue = a.Venue,
        StartDateTime = a.StartDateTime,
        EndDateTime = a.EndDateTime,
        ExpectedAttendees = a.ExpectedAttendees,
        EstimatedBudget = a.EstimatedBudget,
        RequiresSponsorship = a.RequiresSponsorship,
        RequiresAudioVisual = a.RequiresAudioVisual,
        RequiresSksApproval = a.EstimatedBudget > DomainLabels.SksApprovalBudgetThreshold,
        Status = a.Status,
        StatusLabel = a.Status.ToLabel(),
        ApplicantUserId = a.ApplicantUserId,
        ApplicantName = a.ApplicantUser?.FullName ?? string.Empty,
        ApplicantEmail = a.ApplicantUser?.Email,
        ApplicantStudentNumber = a.ApplicantUser?.StudentNumber,
        LastReviewedByUserId = a.LastReviewedByUserId,
        LastReviewedByName = a.LastReviewedByUser?.FullName,
        DecisionNote = a.DecisionNote,
        RevisionCount = a.RevisionCount,
        ReviewCount = a.Reviews.Count,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt,
        Reviews = a.Reviews
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReviewItemDto
            {
                Id = r.Id,
                EventApplicationId = r.EventApplicationId,
                AuthorUserId = r.AuthorUserId,
                AuthorName = r.AuthorUser?.FullName ?? string.Empty,
                AuthorRole = r.AuthorUser?.Role ?? UserRole.ClubRepresentative,
                AuthorRoleLabel = (r.AuthorUser?.Role ?? UserRole.ClubRepresentative).ToLabel(),
                EntryType = r.EntryType,
                EntryTypeLabel = r.EntryType.ToLabel(),
                Message = r.Message,
                PreviousStatus = r.PreviousStatus,
                NewStatus = r.NewStatus,
                CreatedAt = r.CreatedAt
            })
            .ToList()
    };
}
