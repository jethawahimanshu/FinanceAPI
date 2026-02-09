namespace FinanceAPI.Dtos.Security;

public record AuthResponse(bool Success, string Message, string? Token);
