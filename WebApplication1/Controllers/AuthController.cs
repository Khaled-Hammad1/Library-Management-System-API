using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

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

        [HttpPost("Login")]
        public IActionResult Login(LoginDto dto)
        {
            var member = _dbContext.Members.FirstOrDefault(m => m.Email == dto.Email);

            if (member == null)
            {
                return Unauthorized("Invalid email or password.");
            }

            var result = _passwordHasher.VerifyHashedPassword(member,member.PasswordHash,dto.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Invalid email or password.");
            }

            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, member.Id.ToString()),

        new Claim(ClaimTypes.Name, member.Name),

        new Claim(ClaimTypes.Email, member.Email),

        new Claim(ClaimTypes.Role, member.RoleOfMem)
    };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var credentials = new SigningCredentials(key,SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials
            );

            string tokenString =new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new
            {
                Token = tokenString
            });
        }
    }   
}
