using Domain.Entities;

namespace DAL.Interfaces;

public interface IAuthRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> UsernameExistsAsync(string username);
    Task<User> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);

    Task<RefreshToken?> GetRefreshTokenAsync(string token);
    Task AddRefreshTokenAsync(RefreshToken token);
    Task UpdateRefreshTokenAsync(RefreshToken token);
    Task RevokeAllUserRefreshTokensAsync(Guid userId);

    Task<ResetPassword?> GetResetPasswordTokenAsync(string token);
    Task AddResetPasswordTokenAsync(ResetPassword token);
    Task UpdateResetPasswordAsync(ResetPassword reset);
}
