using Application.DTOs.Auth;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Domain.Models;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Service;

public class AuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : IAuthService
{
    private readonly UserManager<AppUser> _userManager = userManager;
    private readonly SignInManager<AppUser> _signInManager = signInManager;
    public async Task<ServiceStatusCodes<bool>> LoginAsync(LoginDTO loginDTO)
    {
        var user = await _userManager.FindByEmailAsync(loginDTO.Email);
        if (user is null)
            return ServiceStatusCodes<bool>.Unauthorized("Неверный email или пароль.");

        var result = await _signInManager.PasswordSignInAsync(user, loginDTO.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.IsLockedOut)
            return ServiceStatusCodes<bool>.Locked("Аккаунт временно заблокирован.");

        if (!result.Succeeded)
            return ServiceStatusCodes<bool>.Unauthorized("Неверный email или пароль.");

        return ServiceStatusCodes<bool>.Ok(true);
    }

    public async Task<ServiceStatusCodes<bool>> LogoutAsync()
    {
        await _signInManager.SignOutAsync();
        return ServiceStatusCodes<bool>.Ok(true);
    }

    public async Task<ServiceStatusCodes<bool>> RegisterAsync(RegisterDTO registerDTO)
    {
        AppUser appUser = new()
        {
            FullName = registerDTO.FullName,
            UserName = registerDTO.UserName,
            Email = registerDTO.Email
        };

        var create = await _userManager.CreateAsync(appUser, registerDTO.Password);

        if (!create.Succeeded)
            return ServiceStatusCodes<bool>.BadRequest(
                string.Join(" ", create.Errors.Select(e => e.Description)));

        var addRole = await _userManager.AddToRoleAsync(appUser, Roles.Employee);
        if (!addRole.Succeeded)
        {
            await _userManager.DeleteAsync(appUser);
            return ServiceStatusCodes<bool>.BadRequest(
                string.Join(" ", addRole.Errors.Select(e => e.Description)));
        }

        return ServiceStatusCodes<bool>.Created(true);
    }
}