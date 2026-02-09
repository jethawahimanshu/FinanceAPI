using FinanceAPI.Dtos.Security;
using FinanceAPI.Models;
using Microsoft.AspNetCore.Identity;

namespace FinanceAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly ITokenService _tokenService;

        public AuthService(UserManager<User> userManager, ITokenService tokenService)
        {
            _userManager = userManager;
            _tokenService = tokenService;
        }

        public async Task<(bool Success, string Message, string? Token)> RegisterAsync(RegisterRequest request)
        {
            // Check if user with this email already exists
            var userExists = await _userManager.FindByEmailAsync(request.Email);
            if (userExists != null)
            {
                return (false, "Email already registered", null);
            }

            // Create new user object with profile information
            var user = new User
            {
                Email = request.Email,
                UserName = request.Email
            };

            // UserManager.CreateAsync hashes the password automatically and saves to database
            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return (false, $"Registration failed: {errors}", null);
            }

            // Generate JWT token for the newly registered user
            var token = _tokenService.GenerateToken(user);

            return (true, "User registered successfully", token);
        }

        public async Task<(bool Success, string Message, string? Token)> LoginAsync(LoginRequest request)
        {
            // Find user by email in the database
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return (false, "Invalid credentials", null);
            }

            // CheckPasswordAsync verifies the provided password against the hashed password in database
            var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!passwordValid)
            {
                return (false, "Invalid credentials", null);
            }

            // Generate JWT token for authenticated user
            var token = _tokenService.GenerateToken(user);

            return (true, "Login successful", token);
        }
    }
}
