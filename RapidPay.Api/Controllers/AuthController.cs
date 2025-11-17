using Microsoft.AspNetCore.Mvc;
using RapidPay.Base;
using RapidPay.Domain.Services;
using RapidPay.DTOs.Authentication;

namespace RapidPay.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;
        private readonly JwtService _jwtService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            AuthService authService,
            JwtService jwtService,
            ILogger<AuthController> logger)
        {
            _authService = authService;
            _jwtService = jwtService;
            _logger = logger;
        }

        /// <summary>
        /// Authenticates a user and returns a JWT token
        /// </summary>
        /// <param name="request">Login credentials</param>
        /// <returns>JWT token and user information</returns>
        /// <response code="200">Returns the JWT token</response>
        /// <response code="401">If the credentials are invalid</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Username and password are required"
                });
            }

            var user = await _authService.AuthenticateAsync(request.Username, request.Password);

            if (user == null)
            {
                return Unauthorized(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Invalid username or password"
                });
            }

            var token = _jwtService.GenerateToken(user.Username, user.Id);
            var expiresAt = DateTime.UtcNow.AddMinutes(60);

            return Ok(new ApiResponse<AuthResponse>
            {
                Success = true,
                Data = new AuthResponse
                {
                    Token = token,
                    Username = user.Username,
                    ExpiresAt = expiresAt
                },
                Message = "Authentication successful"
            });
        }

        /// <summary>
        /// Registers a new user
        /// </summary>
        /// <param name="request">Registration information</param>
        /// <returns>JWT token for the new user</returns>
        /// <response code="200">Returns the JWT token for the new user</response>
        /// <response code="400">If the registration fails</response>
        [HttpPost("register")]
        [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var (success, user, message) = await _authService.RegisterAsync(request.Username, request.Password);

            if (!success || user == null)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = message
                });
            }

            var token = _jwtService.GenerateToken(user.Username, user.Id);
            var expiresAt = DateTime.UtcNow.AddMinutes(60);

            return Ok(new ApiResponse<AuthResponse>
            {
                Success = true,
                Data = new AuthResponse
                {
                    Token = token,
                    Username = user.Username,
                    ExpiresAt = expiresAt
                },
                Message = "Registration successful"
            });
        }
    }
}
