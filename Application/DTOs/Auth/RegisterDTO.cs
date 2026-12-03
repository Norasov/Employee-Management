using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Auth;

public class RegisterDTO
{
    [Required, Length(3,50)] public string FullName {get;set;}=null!;
    [Required, Length(3,50)] public string UserName {get;set;}=null!;
    [Required, EmailAddress] public string Email {get;set;}=null!;
    [Required] public string Password {get;set;}=null!;
}
