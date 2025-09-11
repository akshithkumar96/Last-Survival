using LastSurvivalServer.DTOs;

namespace LastSurvivalServer.Services;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<bool> ValidateTokenAsync(string token);
    Task<int> GetUserIdFromTokenAsync(string token);
}
