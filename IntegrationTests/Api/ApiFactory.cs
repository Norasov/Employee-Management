using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.Interfaces.Services;
using Infrastructure.Data;
using Infrastructure.Service;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Api;

// Всё приложение (HTTP, Identity, сервисы, репозитории) поверх SQLite в памяти вместо PostgreSQL.
// shortcut: SQLite не знает ILIKE, поэтому поиск по имени не покрыт; для него нужна тестовая база PostgreSQL.
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string Password = "Test123";

    // Подменяет AI-провайдера, чтобы тесты не ходили в сеть.
    public HttpMessageHandler? AiHandler { get; init; }

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs создаёт роли и админа при старте, поэтому таблицы нужны заранее.
        _connection.Open();
        _connection.CreateFunction("now", () => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        using (var context = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options))
            context.Database.EnsureCreated();

        builder.UseEnvironment("Testing");
        builder.UseSetting("SeedAdmin:FullName", "Test Admin");
        builder.UseSetting("SeedAdmin:UserName", "admin");
        builder.UseSetting("SeedAdmin:Email", AdminEmail);
        builder.UseSetting("SeedAdmin:Password", Password);
        builder.UseSetting("Chat:ApiKey", AiHandler is null ? "" : "test-key");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            if (AiHandler is not null)
                services.AddHttpClient<IChatService, ChatService>().ConfigurePrimaryHttpMessageHandler(() => AiHandler);
        });
    }

    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        await LoginAsync(client, AdminEmail);
        return client;
    }

    public async Task<HttpClient> CreateEmployeeClientAsync()
    {
        const string email = "user@test.local";
        var client = CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterDTO { FullName = "Test User", UserName = "user", Email = email, Password = Password });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        await LoginAsync(client, email);
        return client;
    }

    // Чтение и подготовка данных напрямую в базе, в обход API.
    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static async Task LoginAsync(HttpClient client, string email)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginDTO { Email = email, Password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
