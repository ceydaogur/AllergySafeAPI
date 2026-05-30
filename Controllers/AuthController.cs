using AllergySafeAPI.Data;
using AllergySafeAPI.DTOs;
using AllergySafeAPI.Helpers;
using AllergySafeAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace AllergySafeAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;

        private readonly IConfiguration _configuration;

        public AuthController(
            AppDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public IActionResult Register(RegisterDto dto)
        {
            var existingUser = _context.Users
                .FirstOrDefault(x => x.Email == dto.Email);

            if (existingUser != null)
            {
                return BadRequest("Email already exists.");
            }

            string hashedPassword =
                BCrypt.Net.BCrypt.HashPassword(dto.Password);

            User user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = hashedPassword,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);

            _context.SaveChanges();

            return Ok("User registered successfully.");
        }

        [HttpPost("login")]
        public IActionResult Login(LoginDto dto)
        {
            var user = _context.Users
                .FirstOrDefault(x => x.Email == dto.Email);

            if (user == null)
            {
                return BadRequest("Invalid email.");
            }

            bool isPasswordValid =
                BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

            if (!isPasswordValid)
            {
                return BadRequest("Invalid password.");
            }

            string token =
                JwtHelper.GenerateToken(user, _configuration);

            return Ok(new
            {
                token = token
            });
        }
    }
}