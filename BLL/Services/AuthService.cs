using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BLL.Dtos;
using BLL.Exceptions;
using BLL.Helpers;
using BLL.Interfaces;
using BLL.Mappers;
using DAL.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BLL.Services;

public class AuthService(IAuthRepository repository, IEmailService emailService, IConfiguration configuration)
    : IAuthService
{
    public async Task<UserDto> RegisterAsync(RegisterDto dto)
    {
        ValidationHelper.ValidateUsername(dto.Username);
        ValidationHelper.ValidateEmail(dto.Email);
        ValidationHelper.ValidatePassword(dto.Password);

        if (await repository.EmailExistsAsync(dto.Email))
            throw new ConflictException("Un compte avec cet email existe déjà.");

        if (await repository.UsernameExistsAsync(dto.Username))
            throw new ConflictException("Ce nom d'utilisateur est déjà utilisé.");

        var user = new User
        {
            Username = dto.Username,
            Email = dto.Email.ToLowerInvariant(),
            HashPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password),
        };

        var created = await repository.CreateUserAsync(user);
        return created.ToDto();
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await repository.GetByEmailAsync(dto.Email.ToLowerInvariant())
            ?? throw new UnauthorizedException("Email ou mot de passe incorrect.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.HashPassword))
            throw new UnauthorizedException("Email ou mot de passe incorrect.");

        user.LastLoginAt = DateTime.UtcNow;
        await repository.UpdateUserAsync(user);

        var accessToken = GenerateAccessToken(user);
        var refreshToken = await CreateRefreshTokenAsync(user.Id);

        return new AuthResponseDto(accessToken, refreshToken.Token, user.ToDto());
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var stored = await repository.GetRefreshTokenAsync(refreshToken)
            ?? throw new UnauthorizedException("Refresh token invalide.");

        if (stored.IsRevoked)
        {
            // Token reuse detected — revoke all user tokens (security breach)
            await repository.RevokeAllUserRefreshTokensAsync(stored.UserId);
            throw new UnauthorizedException("Refresh token révoqué. Veuillez vous reconnecter.");
        }

        if (stored.IsUsed)
            throw new UnauthorizedException("Refresh token déjà utilisé.");

        if (stored.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedException("Refresh token expiré.");

        var newRefreshToken = await CreateRefreshTokenAsync(stored.UserId);

        // Token rotation: link old token to its replacement then mark as used
        stored.ReplacedByToken = newRefreshToken.Id;
        stored.IsUsed = true;
        await repository.UpdateRefreshTokenAsync(stored);

        var user = stored.User;
        user.LastLoginAt = DateTime.UtcNow;
        await repository.UpdateUserAsync(user);

        return new AuthResponseDto(GenerateAccessToken(user), newRefreshToken.Token, user.ToDto());
    }

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        ValidationHelper.ValidateEmail(dto.Email);

        var user = await repository.GetByEmailAsync(dto.Email.ToLowerInvariant());
        if (user is null) return; // Silently ignore unknown emails

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await repository.AddResetPasswordTokenAsync(new ResetPassword
        {
            UserId = user.Id,
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
        });

        var resetLink = $"{configuration["AppUrl"]}/reset-password?token={token}";
        var body = $"""
            <h2>Réinitialisation du mot de passe</h2>
            <p>Vous avez demandé une réinitialisation de mot de passe. Cliquez sur le lien ci-dessous :</p>
            <p><a href="{resetLink}">Réinitialiser mon mot de passe</a></p>
            <p>Ce lien est valable 1 heure.</p>
            <p>Si vous n'êtes pas à l'origine de cette demande, ignorez cet email.</p>
            """;

        await emailService.SendEmailAsync(user.Email, "Réinitialisation de votre mot de passe", body);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        ValidationHelper.ValidatePassword(dto.NewPassword);

        var reset = await repository.GetResetPasswordTokenAsync(dto.Token)
            ?? throw new ValidationException("Token invalide ou expiré.");

        if (reset.IsUsed)
            throw new ValidationException("Ce token a déjà été utilisé.");

        if (reset.ExpiresAt < DateTime.UtcNow)
            throw new ValidationException("Ce token a expiré.");

        reset.IsUsed = true;
        await repository.UpdateResetPasswordAsync(reset);

        reset.User.HashPassword = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        reset.User.UpdatedAt = DateTime.UtcNow;
        await repository.UpdateUserAsync(reset.User);

        // Invalidate all sessions after password change
        await repository.RevokeAllUserRefreshTokensAsync(reset.User.Id);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var token = await repository.GetRefreshTokenAsync(refreshToken);
        if (token is null) return;

        await repository.RevokeAllUserRefreshTokensAsync(token.UserId);
    }

    private string GenerateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role),
        };

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(Guid userId)
    {
        var token = new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
        };

        await repository.AddRefreshTokenAsync(token);
        return token;
    }
    
}
