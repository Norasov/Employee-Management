using Domain.Models;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Repositories;

// InMemory не поддерживает ILike, ExecuteUpdate и ExecuteDelete:
// обновление и удаление проверяются в Api-тестах на SQLite.
internal static class InMemoryDb
{
    public static AppDbContext Create() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    public static Employee NewEmployee(string email, Department department, Position position) => new()
    {
        FirstName = "Ali",
        LastName = "Valiev",
        Email = email,
        HireDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Salary = 150,
        Department = department,
        Position = position
    };
}
