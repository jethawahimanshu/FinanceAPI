using FinanceAPI.Dtos.Security;

namespace FinanceAPI.Services;

/// <summary>
/// IAuthService: Contract for authentication operations.
/// Defines what AuthService must implement.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Register a new user.
    /// Returns (Success, Message, Token).
    /// </summary>
    Task<(bool Success, string Message, string? Token)> RegisterAsync(RegisterRequest request);

    /// <summary>
    /// Login an existing user.
    /// Returns (Success, Message, Token).
    /// </summary>
    Task<(bool Success, string Message, string? Token)> LoginAsync(LoginRequest request);
}
