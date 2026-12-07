using Domain.Models;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

public static class AdminSeeder
{
    public static async Task CreateUserWithRoleAsync(UserManager<AppUser> userManager, AdminSettings settings)
    {
        var admin = await userManager.FindByEmailAsync(settings.Email);
        if (admin is null)
        {
            admin = new AppUser
            {
                FullName = settings.FullName,
                UserName = settings.UserName,
                Email = settings.Email
            };
            var create = await userManager.CreateAsync(admin, settings.Password);

            if (!create.Succeeded)
            {
                throw new InvalidOperationException(
                    "Не удалось создать администратора: " +
                    string.Join(" ", create.Errors.Select(e => e.Description)));
            }
        }

        if (await userManager.IsInRoleAsync(admin, Roles.Admin))
            return;

        var addRole = await userManager.AddToRoleAsync(admin, Roles.Admin);

        if (!addRole.Succeeded)
        {
            throw new InvalidOperationException(
                "Не удалось назначить роль Admin: " +
                string.Join(" ", addRole.Errors.Select(e => e.Description)));
        }
    }
}
