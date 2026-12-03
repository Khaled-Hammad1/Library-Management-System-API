using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MemberRepo : ControllerBase
    {
        private readonly LibraryDbContext _dbContext;
        private readonly IPasswordHasher<Member> _passwordHasher;

        public MemberRepo(LibraryDbContext dbContext,IPasswordHasher<Member> passwordHasher)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("ListMember")]
        public ActionResult<IEnumerable<Member>> ListMember()
        {
                return Ok(_dbContext.Members.ToList());
            
        }
        [Authorize(Roles = "Admin")]
        [HttpPost("AddMember")]
        public IActionResult AddMember(AddMemberDto dto)
        {
            var exists = _dbContext.Members.Any(m => m.Email == dto.Email);

            if (exists)
            {
                return BadRequest("Email already exists.");
            }

            if (dto.RoleOfMem != "Admin" && dto.RoleOfMem != "Member")
            {
                return BadRequest("Invalid role.");
            }

            var member = new Member
            {
                Name = dto.Name,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                MembershipId = "LIB-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                RoleOfMem = dto.RoleOfMem
            };

            member.PasswordHash =_passwordHasher.HashPassword(member,dto.Password);

            _dbContext.Members.Add(member);

            _dbContext.SaveChanges();

            return Ok("Member added successfully.");
        }

       

        [Authorize(Roles = "Admin")]
        [HttpPut("UpdateMember/{id}")]
        public IActionResult UpdateMember(int id, UpdateMemberDto member)
        {
            var oldMember = _dbContext.Members.FirstOrDefault(m => m.Id == id);

            if (oldMember == null)
            {
                return NotFound("Member not found.");
            }

            oldMember.Name = member.Name;
            oldMember.Email = member.Email;
            oldMember.PhoneNumber = member.PhoneNumber;
            oldMember.MembershipId = member.MembershipId;
            oldMember.RoleOfMem = member.RoleOfMem;

            _dbContext.SaveChanges();

            return Ok("Member updated successfully.");
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("DeleteMember/{id}")]
        public IActionResult DeleteMember(int id)
        {
            var mem = _dbContext.Members.FirstOrDefault(b => b.Id == id);
            if (mem == null)
            {
                return NotFound("Member not found.");
            }
            bool check = _dbContext.Borrowings.Any(b => b.MemberId == id);
            if (check)
            {
                return Conflict(new
                {
                   messege = "This Member cannot be deleted because he has existing borrowing records."
                });
            }
            _dbContext.Members.Remove(mem);
            _dbContext.SaveChanges();
            return Ok("Member Deleted successfully.");
        }

        //[Authorize(Roles = "Admin")]
        [HttpGet("ShowBorrowingHistory/{memberId}")]
        public IActionResult ShowBorrowingHistory(int memberId)
        {
            var temp = _dbContext.Borrowings.Include(b => b.LibraryItem).Where(b => b.MemberId == memberId).ToList();
            return Ok(temp);

        }

        [HttpGet("GetMemberByEmail/{email}")]
        public IActionResult GetMemberByEmail(String email)
        {
            var temp = _dbContext.Members.FirstOrDefault(b => b.Email == email);
            if (temp == null)
            {
                return NotFound("The member is not found");
            }
            return Ok(temp);
           
        }


    }
}

