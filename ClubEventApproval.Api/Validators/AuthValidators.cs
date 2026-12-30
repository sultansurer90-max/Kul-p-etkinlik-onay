using ClubEventApproval.Api.DTOs;
using FluentValidation;

namespace ClubEventApproval.Api.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Ad soyad alanı zorunludur.")
            .Length(3, 100).WithMessage("Ad soyad 3 ile 100 karakter arasında olmalıdır.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta adresi zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.")
            .MaximumLength(150).WithMessage("E-posta adresi en fazla 150 karakter olabilir.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre zorunludur.")
            .MinimumLength(6).WithMessage("Şifre en az 6 karakter olmalıdır.")
            .MaximumLength(100).WithMessage("Şifre en fazla 100 karakter olabilir.")
            .Matches(@"[A-Za-z]").WithMessage("Şifre en az bir harf içermelidir.")
            .Matches(@"\d").WithMessage("Şifre en az bir rakam içermelidir.");

        RuleFor(x => x.ClubName)
            .NotEmpty().WithMessage("Öğrenci kulübü adı zorunludur.")
            .Length(3, 120).WithMessage("Kulüp adı 3 ile 120 karakter arasında olmalıdır.");

        RuleFor(x => x.StudentNumber)
            .Matches(@"^\d{6,15}$")
            .When(x => !string.IsNullOrWhiteSpace(x.StudentNumber))
            .WithMessage("Öğrenci numarası 6 ile 15 rakamdan oluşmalıdır.");

        RuleFor(x => x.Department)
            .MaximumLength(120)
            .WithMessage("Bölüm adı en fazla 120 karakter olabilir.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta adresi zorunludur.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre zorunludur.");
    }
}
