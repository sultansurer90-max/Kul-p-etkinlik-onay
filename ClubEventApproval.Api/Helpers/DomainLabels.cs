using ClubEventApproval.Api.Entities;

namespace ClubEventApproval.Api.Helpers;

public static class DomainLabels
{
    public const decimal SksApprovalBudgetThreshold = 25000m;

    public static string ToLabel(this UserRole role) => role switch
    {
        UserRole.ClubRepresentative => "Kulüp Temsilcisi",
        UserRole.Advisor => "Akademik Danışman",
        UserRole.SksOfficer => "SKS Yetkilisi",
        _ => role.ToString()
    };

    public static string ToLabel(this EventCategory category) => category switch
    {
        EventCategory.Seminar => "Seminer / Konferans",
        EventCategory.Workshop => "Atölye / Eğitim",
        EventCategory.Concert => "Konser / Sahne",
        EventCategory.Exhibition => "Sergi / Tanıtım",
        EventCategory.SocialResponsibility => "Sosyal Sorumluluk",
        EventCategory.Sports => "Spor Etkinliği",
        EventCategory.Trip => "Teknik / Kültür Gezisi",
        EventCategory.Other => "Diğer",
        _ => category.ToString()
    };

    public static string ToLabel(this EventStatus status) => status switch
    {
        EventStatus.PendingReview => "İncelemede",
        EventStatus.RevisionRequested => "Revizyon İstendi",
        EventStatus.Approved => "Onaylandı",
        EventStatus.Rejected => "Reddedildi",
        EventStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToLabel(this ReviewEntryType entryType) => entryType switch
    {
        ReviewEntryType.Message => "Yazışma",
        ReviewEntryType.RevisionRequest => "Revizyon Talebi",
        ReviewEntryType.RevisionSubmitted => "Revizyon Gönderildi",
        ReviewEntryType.StatusChange => "Durum Değişikliği",
        ReviewEntryType.ApprovalNote => "Onay Kararı",
        ReviewEntryType.RejectionNote => "Ret Kararı",
        _ => entryType.ToString()
    };

    public static bool IsFinal(this EventStatus status) =>
        status is EventStatus.Approved or EventStatus.Rejected or EventStatus.Cancelled;
}
