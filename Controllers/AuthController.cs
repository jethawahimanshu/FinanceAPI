using FinanceAPI.Dtos.Security;
using FinanceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request)
        {
            // Call AuthService to handle registration logic
            var (success, message, token) = await _authService.RegisterAsync(request);

            // If registration failed, return 400 BadRequest with error message
            if (!success)
            {
                return BadRequest(new AuthResponse(success, message, null));
            }

            // If registration succeeded, return 200 OK with token
            return Ok(new AuthResponse(success, message, token));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
        {
            // Call AuthService to handle login logic
            var (success, message, token) = await _authService.LoginAsync(request);

            // If login failed, return 401 Unauthorized with error message
            if (!success)
            {
                return Unauthorized(new AuthResponse(success, message, null));
            }

            // If login succeeded, return 200 OK with token
            return Ok(new AuthResponse(success, message, token));
        }
    }
}
