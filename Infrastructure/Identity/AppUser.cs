using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

public class AppUser : IdentityUser
{
    [Required, MaxLength(50)] public string FullName { get; set; } = null!;
}
