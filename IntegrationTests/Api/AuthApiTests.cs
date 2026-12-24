using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Departments;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Api;

public class AuthApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static RegisterDTO NewUser(string userName = "user", string email = "user@test.local", string password = ApiFactory.Password)
        => new() { FullName = "Test User", UserName = userName, Email = email, Password = password };

    [Fact]
    public async Task Register_ValidData_CreatesUserWithEmployeeRole()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", NewUser());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var roles = await _factory.WithDbAsync(db => (
            from user in db.Users
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join role in db.Roles on userRole.RoleId equals role.Id
            where user.Email == "user@test.local"
            select role.Name).ToListAsync());
        Assert.Equal([Roles.Employee], roles);
    }

    [Theory]
    [InlineData("user", "not-an-email", "Test123")]
    [InlineData("ab", "user@test.local", "Test123")]
    [InlineData("user", "user@test.local", "short")]
    [InlineData("user", ApiFactory.AdminEmail, "Test123")]
    public async Task Register_InvalidOrTakenData_ReturnsBadRequest(string userName, string email, string password)
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", NewUser(userName, email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.AdminEmail, "Wrong123")]
    [InlineData("nobody@test.local", ApiFactory.Password)]
    public async Task Login_WrongCredentials_ReturnsUnauthorized(string email, string password)
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new LoginDTO { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_FiveWrongPasswords_LocksAccount()
    {
        var client = _factory.CreateClient();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/auth/login",
                new LoginDTO { Email = ApiFactory.AdminEmail, Password = "Wrong123" });

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginDTO { Email = ApiFactory.AdminEmail, Password = ApiFactory.Password });

        Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
    }

    [Fact]
    public async Task Logout_LoggedInAdmin_LosesAccess()
    {
        var client = await _factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/logout", null)).StatusCode);

        var response = await client.PostAsJsonAsync("/api/departments", new CreateDepartmentDTO { Name = "IT" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
