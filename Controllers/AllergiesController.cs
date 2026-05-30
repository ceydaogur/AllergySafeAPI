using AllergySafeAPI.Data;
using AllergySafeAPI.DTOs;
using AllergySafeAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AllergySafeAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AllergiesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AllergiesController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize]
        [HttpPost("add")]
        public IActionResult Add(AddAllergyDto dto)
        {
            var userId =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userId == null)
            {
                return Unauthorized();
            }

            var exists = _context.UserAllergies
                .FirstOrDefault(x =>
                    x.UserId == int.Parse(userId)
                    && x.AllergyId == dto.AllergyId);

            if (exists != null)
            {
                return BadRequest("Allergy already added.");
            }

            UserAllergy userAllergy = new UserAllergy
            {
                UserId = int.Parse(userId),
                AllergyId = dto.AllergyId
            };

            _context.UserAllergies.Add(userAllergy);

            _context.SaveChanges();

            return Ok("Allergy added.");
        }

        [Authorize]
        [HttpGet("my-allergies")]
        public IActionResult GetMyAllergies()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userId == null)
            {
                return Unauthorized();
            }

            var allergies = _context.UserAllergies
                .Where(ua => ua.UserId == int.Parse(userId))
                .Join(
                    _context.Allergies,
                    ua => ua.AllergyId,
                    a => a.Id,
                    (ua, a) => new
                    {
                        allergyId = a.Id,
                        allergyName = a.Name
                    }
                )
                .ToList();

            return Ok(allergies);
        }

        [Authorize]
        [HttpPost("add-by-name")]
        public IActionResult AddByName(AddAllergyByNameDto dto)
        {
            var userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdValue);

            var allergy = _context.Allergies
                .FirstOrDefault(a => a.Name.ToLower() == dto.AllergyName.ToLower());

            if (allergy == null)
            {
                allergy = new Allergy
                {
                    Name = dto.AllergyName
                };

                _context.Allergies.Add(allergy);
                _context.SaveChanges();
            }

            var alreadyExists = _context.UserAllergies
                .FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.AllergyId == allergy.Id);

            if (alreadyExists != null)
            {
                return BadRequest("Allergy already added.");
            }

            UserAllergy userAllergy = new UserAllergy
            {
                UserId = userId,
                AllergyId = allergy.Id
            };

            _context.UserAllergies.Add(userAllergy);

            _context.SaveChanges();

            return Ok(new
            {
                message = "Allergy added.",
                allergyId = allergy.Id,
                allergyName = allergy.Name
            });
        }

        [Authorize]
        [HttpDelete("remove/{allergyId}")]
        public IActionResult RemoveAllergy(int allergyId)
        {
            var userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdValue == null)
            {
                return Unauthorized();
            }

            int userId = int.Parse(userIdValue);

            var userAllergy = _context.UserAllergies
                .FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.AllergyId == allergyId);

            if (userAllergy == null)
            {
                return NotFound("Allergy not found for this user.");
            }

            _context.UserAllergies.Remove(userAllergy);

            _context.SaveChanges();

            return Ok("Allergy removed.");
        }




        [HttpGet("all")]
        public IActionResult GetAllAllergies()
        {
            var allergies = _context.Allergies
                .OrderBy(x => x.Name)
                .Select(x => new
                {
                    allergyId = x.Id,
                    allergyName = x.Name
                })
                .ToList();

            return Ok(allergies);
        }



    }
}