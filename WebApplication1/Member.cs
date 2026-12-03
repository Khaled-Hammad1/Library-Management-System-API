using System.ComponentModel.DataAnnotations;

namespace WebApplication1
{
    public class Member
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string MembershipId { get; set; }
        public string RoleOfMem { get; set; }
        public string PasswordHash { get; set; }

        public Member() { }
        public Member(string name, string email, string phoneNumber, string membershipId, string roleOfMem)
        {
            Name = name;
            Email = email;
            PhoneNumber = phoneNumber;
            MembershipId = membershipId;
            RoleOfMem = roleOfMem;
        }
    }

    public class LoginDto
    {
        public string Email { get; set; }

        public string Password { get; set; }
    }

    public class AddMemberDto
    {
        [Required]
        public string Name { get; set; }
        [Required]
        public string Email { get; set; }


        [RegularExpression(@"^[0-9]{10}$")]
        public string PhoneNumber { get; set; }

        [Required]
        [MinLength(8)]
        public string Password { get; set; }
        [Required]
        public string RoleOfMem { get; set; }
    }

    public class UpdateMemberDto
    {
        public string Name { get; set; }

        public string Email { get; set; }

        public string PhoneNumber { get; set; }

        public string MembershipId { get; set; }

        public string RoleOfMem { get; set; }
    }

    public class RegisterDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[0-9]{10}$")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;
    }
}
