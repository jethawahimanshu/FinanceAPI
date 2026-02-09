namespace FinanceAPI.Dtos.Security;

public record RegisterRequest(string Email, string Password, string FirstName, string LastName);
