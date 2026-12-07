using Domain.Models;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

public static class RoleSeeder
{
    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if(await roleManager.RoleExistsAsync(role))
                continue;
            
            var result = await roleManager.CreateAsync(new IdentityRole(role));

            if(!result.Succeeded)
                throw new InvalidOperationException($"Не удалось создать роль '{role}': " +
                string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }  
}