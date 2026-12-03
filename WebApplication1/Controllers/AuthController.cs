using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly LibraryDbContext _dbContext;
        private readonly IPasswordHasher<Member> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AuthController(
            LibraryDbContext dbContext,
            IPasswordHasher<Member> passwordHasher,
            IConfiguration configuration)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

        [AllowAnonymous]
        [HttpPost("Register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var exists = await _dbContext.Members.AnyAsync(m => m.Email == dto.Email);

            if (exists)
            {
                return Conflict("Email already exists.");
            }

            var member = new Member
            {
                Name = dto.Name,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,

                MembershipId = "LIB-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),

                RoleOfMem = "Member"
            };

            member.PasswordHash = _passwordHasher.HashPassword(
                member,
                dto.Password
            );

            _dbContext.Members.Add(member);

            await _dbContext.SaveChangesAsync();

            return Ok("Account created successfully.");
        }
        

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var member = _dbContext.Members.FirstOrDefault(m => m.Email == dto.Email);

            if (member == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            var result = _passwordHasher.VerifyHashedPassword(
                member, member.PasswordHash, dto.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Invalid email or password.");
            }

            var claims = CreateClaims(member);

            // Store a protected, persistent authentication ticket in an HttpOnly cookie.
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                });

            // Keep the existing JWT response so current React/API calls still work.
            Response.Headers["Cache-Control"] = "no-store";
            return Ok(new
            {
                Token = CreateJwt(claims),
                Role = member.RoleOfMem,
                Id = member.Id
            });
        }

        // Called by React on startup/refresh to restore its in-memory JWT.
        // The default authentication scheme is still JWT, so specify Cookie here.
        [HttpPost("RestoreSession")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> RestoreSession()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idClaim, out var memberId))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Unauthorized();
            }

            // Recheck the account so deleted accounts cannot restore a session.
            var member = _dbContext.Members.FirstOrDefault(m => m.Id == memberId);
            if (member == null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Unauthorized();
            }

            Response.Headers["Cache-Control"] = "no-store";
            return Ok(new
            {
                Token = CreateJwt(CreateClaims(member)),
                Role = member.RoleOfMem,
                Id = member.Id
            });
        }

        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { Message = "Logged out successfully." });
        }

        private static List<Claim> CreateClaims(Member member)
        {
            return new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, member.Id.ToString()),
                new Claim(ClaimTypes.Name, member.Name),
                new Claim(ClaimTypes.Email, member.Email),
                new Claim(ClaimTypes.Role, member.RoleOfMem)
            };
        }

        private string CreateJwt(IEnumerable<Claim> claims)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
