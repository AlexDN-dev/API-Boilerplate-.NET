namespace BLL.Dtos;

public record UserDto(Guid Id, string Username, string Email, string Role, DateTime CreatedAt);

public record RegisterDto(string Username, string Email, string Password);

public record LoginDto(string Email, string Password);

public record AuthResponseDto(string AccessToken, string RefreshToken, UserDto User);

public record RefreshTokenRequestDto(string RefreshToken);

public record ForgotPasswordDto(string Email);

public record ResetPasswordDto(string Token, string NewPassword);
