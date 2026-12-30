using ClubEventApproval.Api.DTOs;
using ClubEventApproval.Api.Entities;
using FluentValidation;

namespace ClubEventApproval.Api.Validators;

public class CreateEventApplicationValidator : AbstractValidator<CreateEventApplicationDto>
{
    public CreateEventApplicationValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Etkinlik başlığı zorunludur.")
            .Length(5, 160).WithMessage("Etkinlik başlığı 5 ile 160 karakter arasında olmalıdır.");

        RuleFor(x => x.ClubName)
            .NotEmpty().WithMessage("Kulüp adı zorunludur.")
            .Length(3, 120).WithMessage("Kulüp adı 3 ile 120 karakter arasında olmalıdır.");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("Geçerli bir etkinlik kategorisi seçilmelidir.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Etkinlik açıklaması zorunludur.")
            .Length(20, 2000).WithMessage("Etkinlik açıklaması 20 ile 2000 karakter arasında olmalıdır.");

        RuleFor(x => x.Venue)
            .NotEmpty().WithMessage("Etkinlik mekanı / salon bilgisi zorunludur.")
            .Length(3, 150).WithMessage("Mekan adı 3 ile 150 karakter arasında olmalıdır.");

        RuleFor(x => x.StartDateTime)
            .GreaterThan(DateTime.UtcNow.AddHours(24))
            .WithMessage("Etkinlik başlangıç tarihi en az 24 saat sonrasına planlanmalıdır.");

        RuleFor(x => x.EndDateTime)
            .GreaterThan(x => x.StartDateTime)
            .WithMessage("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.")
            .Must((dto, end) => (end - dto.StartDateTime).TotalMinutes >= 30)
            .WithMessage("Etkinlik süresi en az 30 dakika olmalıdır.")
            .Must((dto, end) => (end - dto.StartDateTime).TotalHours <= 72)
            .WithMessage("Etkinlik süresi en fazla 72 saat (3 gün) olabilir.");

        RuleFor(x => x.ExpectedAttendees)
            .InclusiveBetween(5, 2000)
            .WithMessage("Tahmini katılımcı sayısı 5 ile 2000 arasında olmalıdır.");

        RuleFor(x => x.EstimatedBudget)
            .InclusiveBetween(0m, 500000m)
            .WithMessage("Tahmini bütçe 0 ile 500.000 TL arasında olmalıdır.");
    }
}

public class UpdateEventApplicationValidator : AbstractValidator<UpdateEventApplicationDto>
{
    public UpdateEventApplicationValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Etkinlik başlığı zorunludur.")
            .Length(5, 160).WithMessage("Etkinlik başlığı 5 ile 160 karakter arasında olmalıdır.");

        RuleFor(x => x.ClubName)
            .NotEmpty().WithMessage("Kulüp adı zorunludur.")
            .Length(3, 120).WithMessage("Kulüp adı 3 ile 120 karakter arasında olmalıdır.");

        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("Geçerli bir etkinlik kategorisi seçilmelidir.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Etkinlik açıklaması zorunludur.")
            .Length(20, 2000).WithMessage("Etkinlik açıklaması 20 ile 2000 karakter arasında olmalıdır.");

        RuleFor(x => x.Venue)
            .NotEmpty().WithMessage("Etkinlik mekanı / salon bilgisi zorunludur.")
            .Length(3, 150).WithMessage("Mekan adı 3 ile 150 karakter arasında olmalıdır.");

        RuleFor(x => x.StartDateTime)
            .GreaterThan(DateTime.UtcNow.AddHours(12))
            .WithMessage("Revize edilen etkinlik başlangıç tarihi en az 12 saat sonrasına planlanmalıdır.");

        RuleFor(x => x.EndDateTime)
            .GreaterThan(x => x.StartDateTime)
            .WithMessage("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.")
            .Must((dto, end) => (end - dto.StartDateTime).TotalMinutes >= 30)
            .WithMessage("Etkinlik süresi en az 30 dakika olmalıdır.")
            .Must((dto, end) => (end - dto.StartDateTime).TotalHours <= 72)
            .WithMessage("Etkinlik süresi en fazla 72 saat (3 gün) olabilir.");

        RuleFor(x => x.ExpectedAttendees)
            .InclusiveBetween(5, 2000)
            .WithMessage("Tahmini katılımcı sayısı 5 ile 2000 arasında olmalıdır.");

        RuleFor(x => x.EstimatedBudget)
            .InclusiveBetween(0m, 500000m)
            .WithMessage("Tahmini bütçe 0 ile 500.000 TL arasında olmalıdır.");

        RuleFor(x => x.RevisionSummary)
            .MaximumLength(500)
            .WithMessage("Revizyon özeti en fazla 500 karakter olabilir.");
    }
}

public class ChangeApplicationStatusValidator : AbstractValidator<ChangeApplicationStatusDto>
{
    public ChangeApplicationStatusValidator()
    {
        RuleFor(x => x.NewStatus)
            .IsInEnum().WithMessage("Geçerli bir durum seçilmelidir.");

        RuleFor(x => x.DecisionNote)
            .NotEmpty()
            .When(x => x.NewStatus is EventStatus.RevisionRequested or EventStatus.Rejected or EventStatus.Cancelled)
            .WithMessage("Revizyon talebi, ret veya iptal kararlarında gerekçe yazılması zorunludur.")
            .MinimumLength(10)
            .When(x => x.NewStatus is EventStatus.RevisionRequested or EventStatus.Rejected)
            .WithMessage("Revizyon talebi veya ret gerekçesi en az 10 karakter olmalıdır.")
            .MaximumLength(1000)
            .WithMessage("Karar notu en fazla 1000 karakter olabilir.");
    }
}

public class CreateReviewValidator : AbstractValidator<CreateReviewDto>
{
    public CreateReviewValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Mesaj içeriği boş olamaz.")
            .Length(3, 1500).WithMessage("Mesaj 3 ile 1500 karakter arasında olmalıdır.");
    }
}
