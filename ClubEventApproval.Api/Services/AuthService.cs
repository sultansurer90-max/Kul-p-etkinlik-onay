using ClubEventApproval.Api.DTOs;
using ClubEventApproval.Api.Entities;
using ClubEventApproval.Api.Exceptions;
using ClubEventApproval.Api.Helpers;
using ClubEventApproval.Api.Repositories;
using FluentValidation;

namespace ClubEventApproval.Api.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}

public class AuthService : IAuthService
{
    private readonly IGenericRepository<User> _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IGenericRepository<User> userRepository,
        ITokenService tokenService,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _logger = logger;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default)
    {
        var validation = await _registerValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var exists = await _userRepository.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new ConflictException("Bu e-posta adresi ile zaten bir kullanıcı kayıtlıdır.");
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = UserRole.ClubRepresentative, // Açık kayıt yalnızca Kulüp Temsilcisi rolü verir
            ClubName = dto.ClubName.Trim(),
            StudentNumber = string.IsNullOrWhiteSpace(dto.StudentNumber) ? null : dto.StudentNumber.Trim(),
            Department = string.IsNullOrWhiteSpace(dto.Department) ? null : dto.Department.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Yeni kulüp temsilcisi kayıt oldu: {UserId} ({Email}) - {ClubName}", user.Id, user.Email, user.ClubName);

        var (token, expiresAt) = _tokenService.GenerateToken(user);
        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            User = MapToProfile(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        var validation = await _loginValidator.ValidateAsync(dto, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationAppException(validation.ToDictionary());
        }

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            throw new UnauthorizedAppException("E-posta adresi veya şifre hatalı.");
        }

        _logger.LogInformation("Kullanıcı giriş yaptı: {UserId} ({Role})", user.Id, user.Role);

        var (token, expiresAt) = _tokenService.GenerateToken(user);
        return new AuthResponseDto
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            User = MapToProfile(user)
        };
    }

    public async Task<UserProfileDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        return MapToProfile(user);
    }

    private static UserProfileDto MapToProfile(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        RoleLabel = user.Role.ToLabel(),
        ClubName = user.ClubName,
        StudentNumber = user.StudentNumber,
        Department = user.Department,
        CreatedAt = user.CreatedAt
    };
}
