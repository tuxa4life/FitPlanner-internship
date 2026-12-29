using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FitPlanner.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string DuplicateEmailMessage = "An account with this email already exists.";
        private const string InvalidCredentialsMessage = "Invalid email or password.";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;

        public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService)
        {
            _userManager = userManager;
            _tokenService = tokenService;
        }

        [HttpPost("register")]
        [EndpointSummary("Register a new user.")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (await EmailExistsAsync(request.Email))
            {
                return Problem(DuplicateEmailMessage, statusCode: StatusCodes.Status409Conflict);
            }

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email
            };

            if (!await IsPasswordValidAsync(user, request.Password))
            {
                return ValidationProblem(ModelState);
            }

            IdentityResult result;
            try
            {
                result = await _userManager.CreateAsync(user, request.Password);
            }
            catch (DbUpdateException)
            {
                return Problem(DuplicateEmailMessage, statusCode: StatusCodes.Status409Conflict);
            }

            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return Problem(DuplicateEmailMessage, statusCode: StatusCodes.Status409Conflict);
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(nameof(request.Password), error.Description);
                }
                return ValidationProblem(ModelState);
            }

            var response = new RegisterResponse
            {
                Id = user.Id,
                Email = request.Email
            };
            return Created(string.Empty, response);
        }

        [HttpPost("login")]
        [EndpointSummary("Log in and receive a JWT access token.")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            {
                return Problem(InvalidCredentialsMessage, statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(_tokenService.CreateAccessToken(user));
        }

        [Authorize]
        [HttpGet("me")]
        [EndpointSummary("Get the account of the currently authenticated user.")]
        public async Task<IActionResult> Me()
        {
            var subject = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var userId = Guid.Empty;
            if (!Guid.TryParse(subject, out userId))
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                return NotFound();
            }

            return Ok(new CurrentUserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty
            });
        }

        private async Task<bool> EmailExistsAsync(string email) => await _userManager.FindByEmailAsync(email) is not null;
        private async Task<bool> IsPasswordValidAsync(ApplicationUser user, string password)
        {
            var isValid = true;
            foreach (var validator in _userManager.PasswordValidators)
            {
                var result = await validator.ValidateAsync(_userManager, user, password);
                if (result.Succeeded) continue;

                isValid = false;
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(nameof(RegisterRequest.Password), error.Description);
                }
            }
            return isValid;
        }
    }
}
