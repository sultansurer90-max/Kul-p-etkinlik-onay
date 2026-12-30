using ClubEventApproval.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClubEventApproval.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        if (await context.Users.AnyAsync())
        {
            return;
        }

        logger.LogInformation("Başlangıç (seed) verileri oluşturuluyor...");

        var now = DateTime.UtcNow;

        var clubRep1 = new User
        {
            FullName = "Ayşe Yılmaz",
            Email = "ayse.yilmaz@uni.edu.tr",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Kulup123"),
            Role = UserRole.ClubRepresentative,
            ClubName = "Bilgisayar ve Yazılım Kulübü",
            StudentNumber = "2023104512",
            Department = "Bilgisayar Mühendisliği",
            CreatedAt = now.AddDays(-25)
        };

        var clubRep2 = new User
        {
            FullName = "Kerem Demir",
            Email = "kerem.demir@uni.edu.tr",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Kulup123"),
            Role = UserRole.ClubRepresentative,
            ClubName = "Müzik ve Sahne Sanatları Topluluğu",
            StudentNumber = "2022108834",
            Department = "Mimarlık",
            CreatedAt = now.AddDays(-22)
        };

        var advisor = new User
        {
            FullName = "Doç. Dr. Mehmet Kaya",
            Email = "danisman@uni.edu.tr",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Danisman123"),
            Role = UserRole.Advisor,
            Department = "Bilgisayar Mühendisliği Bölümü",
            CreatedAt = now.AddDays(-60)
        };

        var sksOfficer = new User
        {
            FullName = "Zeynep Arslan",
            Email = "sks@uni.edu.tr",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Sks12345"),
            Role = UserRole.SksOfficer,
            Department = "Sağlık, Kültür ve Spor Daire Başkanlığı",
            CreatedAt = now.AddDays(-60)
        };

        context.Users.AddRange(clubRep1, clubRep2, advisor, sksOfficer);
        await context.SaveChangesAsync();

        var applications = new List<EventApplication>
        {
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0001",
                Title = "Yapay Zeka ve Açık Kaynak Zirvesi",
                ClubName = clubRep1.ClubName!,
                Category = EventCategory.Seminar,
                Description = "Sektörden üç konuk konuşmacının katılımıyla modern yapay zeka mimarileri, açık kaynak katkı süreçleri ve öğrencilerin kariyer yolculuklarını ele alan tam günlük seminer ve soru-cevap oturumları düzenlenecektir.",
                Venue = "Mühendislik Konferans Salonu",
                StartDateTime = now.AddDays(10).Date.AddHours(10),
                EndDateTime = now.AddDays(10).Date.AddHours(17),
                ExpectedAttendees = 240,
                EstimatedBudget = 32500m,
                RequiresSponsorship = true,
                RequiresAudioVisual = true,
                Status = EventStatus.PendingReview,
                ApplicantUserId = clubRep1.Id,
                RevisionCount = 0,
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-1),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep1.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu ve danışman / SKS incelemesine gönderildi.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-3)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = advisor.Id,
                        EntryType = ReviewEntryType.Message,
                        Message = "Program akışı gayet güçlü görünüyor. Bütçe 25.000 TL üzerinde olduğu için nihai onay SKS tarafından değerlendirilecektir.",
                        CreatedAt = now.AddDays(-1)
                    }
                ]
            },
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0002",
                Title = "Uygulamalı Docker ve Bulut Mimarisi Atölyesi",
                ClubName = clubRep1.ClubName!,
                Category = EventCategory.Workshop,
                Description = "Öğrencilerin kendi dizüstü bilgisayarlarıyla konteynerleştirme, CI/CD temelleri ve mikroservis dağıtımını adım adım uygulayacağı etkileşimli eğitim atölyesidir.",
                Venue = "Bilgisayar Laboratuvarı B-204",
                StartDateTime = now.AddDays(6).Date.AddHours(13),
                EndDateTime = now.AddDays(6).Date.AddHours(16),
                ExpectedAttendees = 45,
                EstimatedBudget = 4500m,
                RequiresSponsorship = false,
                RequiresAudioVisual = true,
                Status = EventStatus.RevisionRequested,
                ApplicantUserId = clubRep1.Id,
                LastReviewedByUserId = advisor.Id,
                DecisionNote = "Atölye eğitmeninin özgeçmişini ve ikram kalemlerinin bütçe dağılımını açıklamaya ekleyerek tekrar gönderiniz.",
                RevisionCount = 0,
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-2),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep1.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu ve incelemeye alındı.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-5)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = advisor.Id,
                        EntryType = ReviewEntryType.RevisionRequest,
                        Message = "Atölye eğitmeninin özgeçmişini ve ikram kalemlerinin bütçe dağılımını açıklamaya ekleyerek tekrar gönderiniz.",
                        PreviousStatus = EventStatus.PendingReview,
                        NewStatus = EventStatus.RevisionRequested,
                        CreatedAt = now.AddDays(-2)
                    }
                ]
            },
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0003",
                Title = "Algoritma ve Problem Çözme Tanışma Oturumu",
                ClubName = clubRep1.ClubName!,
                Category = EventCategory.Workshop,
                Description = "Yeni dönem kulüp üyeleriyle birlikte veri yapıları, algoritma yarışmaları ve takım çalışması pratikleri yapılacak ücretsiz tanışma buluşmasıdır.",
                Venue = "Kültür Merkezi Salon A",
                StartDateTime = now.AddDays(14).Date.AddHours(14),
                EndDateTime = now.AddDays(14).Date.AddHours(16),
                ExpectedAttendees = 80,
                EstimatedBudget = 3200m,
                RequiresSponsorship = false,
                RequiresAudioVisual = true,
                Status = EventStatus.Approved,
                ApplicantUserId = clubRep1.Id,
                LastReviewedByUserId = advisor.Id,
                DecisionNote = "Salon uygunluğu ve bütçe planlaması onaylanmıştır. İyi etkinlikler dileriz.",
                RevisionCount = 0,
                CreatedAt = now.AddDays(-10),
                UpdatedAt = now.AddDays(-6),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep1.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-10)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = advisor.Id,
                        EntryType = ReviewEntryType.ApprovalNote,
                        Message = "Salon uygunluğu ve bütçe planlaması onaylanmıştır. İyi etkinlikler dileriz.",
                        PreviousStatus = EventStatus.PendingReview,
                        NewStatus = EventStatus.Approved,
                        CreatedAt = now.AddDays(-6)
                    }
                ]
            },
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0004",
                Title = "Kampüs Akustik Gecesi",
                ClubName = clubRep2.ClubName!,
                Category = EventCategory.Concert,
                Description = "Üniversitemizdeki öğrenci müzik gruplarının canlı akustik performans sergileyeceği, tüm öğrencilere açık akşam konseridir. Ses sistemi SKS teknik ekibi ile koordine edilecektir.",
                Venue = "Açık Hava Amfi Tiyatro",
                StartDateTime = now.AddDays(18).Date.AddHours(19),
                EndDateTime = now.AddDays(18).Date.AddHours(22),
                ExpectedAttendees = 350,
                EstimatedBudget = 48000m,
                RequiresSponsorship = true,
                RequiresAudioVisual = true,
                Status = EventStatus.PendingReview,
                ApplicantUserId = clubRep2.Id,
                RevisionCount = 1,
                CreatedAt = now.AddDays(-7),
                UpdatedAt = now.AddHours(-12),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep2.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-7)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = sksOfficer.Id,
                        EntryType = ReviewEntryType.RevisionRequest,
                        Message = "Ses düzeyi saat sınırını 22:00 ile güncelleyip güvenlik görevlisi ihtiyacını belirtiniz.",
                        PreviousStatus = EventStatus.PendingReview,
                        NewStatus = EventStatus.RevisionRequested,
                        CreatedAt = now.AddDays(-4)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep2.Id,
                        EntryType = ReviewEntryType.RevisionSubmitted,
                        Message = "Revizyon #1 gönderildi: Bitiş saati 22:00 olarak güncellendi ve güvenlik koordinasyon planı açıklamaya eklendi.",
                        PreviousStatus = EventStatus.RevisionRequested,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddHours(-12)
                    }
                ]
            },
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0005",
                Title = "Gece Vakti Elektronik Müzik Partisi",
                ClubName = clubRep2.ClubName!,
                Category = EventCategory.Concert,
                Description = "Merkezi amfide gece yarısına kadar sürmesi planlanan yüksek sesli açık hava elektronik müzik etkinliğidir.",
                Venue = "Merkez Kampüs Meydanı",
                StartDateTime = now.AddDays(20).Date.AddHours(21),
                EndDateTime = now.AddDays(21).Date.AddHours(2),
                ExpectedAttendees = 600,
                EstimatedBudget = 95000m,
                RequiresSponsorship = true,
                RequiresAudioVisual = true,
                Status = EventStatus.Rejected,
                ApplicantUserId = clubRep2.Id,
                LastReviewedByUserId = sksOfficer.Id,
                DecisionNote = "Yurt bölgelerine yakınlık ve kampüs gürültü yönetmeliği nedeniyle 22:00 sonrası yüksek sesli açık hava konserine izin verilememektedir.",
                RevisionCount = 0,
                CreatedAt = now.AddDays(-12),
                UpdatedAt = now.AddDays(-8),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep2.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-12)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = sksOfficer.Id,
                        EntryType = ReviewEntryType.RejectionNote,
                        Message = "Yurt bölgelerine yakınlık ve kampüs gürültü yönetmeliği nedeniyle 22:00 sonrası yüksek sesli açık hava konserine izin verilememektedir.",
                        PreviousStatus = EventStatus.PendingReview,
                        NewStatus = EventStatus.Rejected,
                        CreatedAt = now.AddDays(-8)
                    }
                ]
            },
            new()
            {
                ApplicationCode = $"ETK-{now.Year}-0006",
                Title = "Köy Okulları İçin Kitap Toplama Standı",
                ClubName = clubRep1.ClubName!,
                Category = EventCategory.SocialResponsibility,
                Description = "Merkez kütüphane girişinde 2 gün boyunca gönüllü öğrencilerle kitap ve kırtasiye bağışı toplanacaktır.",
                Venue = "Merkez Kütüphane Fuaye",
                StartDateTime = now.AddDays(25).Date.AddHours(9),
                EndDateTime = now.AddDays(26).Date.AddHours(17),
                ExpectedAttendees = 120,
                EstimatedBudget = 1200m,
                RequiresSponsorship = false,
                RequiresAudioVisual = false,
                Status = EventStatus.Approved,
                ApplicantUserId = clubRep1.Id,
                LastReviewedByUserId = sksOfficer.Id,
                DecisionNote = "Sosyal sorumluluk projesi olarak stand tahsisi onaylandı.",
                RevisionCount = 0,
                CreatedAt = now.AddDays(-15),
                UpdatedAt = now.AddDays(-11),
                Reviews =
                [
                    new ApplicationReview
                    {
                        AuthorUserId = clubRep1.Id,
                        EntryType = ReviewEntryType.StatusChange,
                        Message = "Etkinlik başvurusu oluşturuldu.",
                        PreviousStatus = null,
                        NewStatus = EventStatus.PendingReview,
                        CreatedAt = now.AddDays(-15)
                    },
                    new ApplicationReview
                    {
                        AuthorUserId = sksOfficer.Id,
                        EntryType = ReviewEntryType.ApprovalNote,
                        Message = "Sosyal sorumluluk projesi olarak stand tahsisi onaylandı.",
                        PreviousStatus = EventStatus.PendingReview,
                        NewStatus = EventStatus.Approved,
                        CreatedAt = now.AddDays(-11)
                    }
                ]
            }
        };

        context.EventApplications.AddRange(applications);
        await context.SaveChangesAsync();

        logger.LogInformation("Seed verileri tamamlandı: 4 kullanıcı, {Count} etkinlik başvurusu.", applications.Count);
    }
}
