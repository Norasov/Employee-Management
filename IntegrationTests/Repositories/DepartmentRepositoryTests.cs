using Application.Filters;
using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Repositories;

namespace IntegrationTests.Repositories;

public class DepartmentRepositoryTests : IDisposable
{
    private readonly AppDbContext _context = InMemoryDb.Create();
    private readonly DepartmentRepository _repository;

    public DepartmentRepositoryTests() => _repository = new DepartmentRepository(_context);

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task CreateDepartmentAsync_ValidDepartment_CanBeReadBack()
    {
        var department = new Department { Name = "IT", Description = "Developers" };

        var created = await _repository.CreateDepartmentAsync(department);
        _context.ChangeTracker.Clear();

        Assert.True(created);
        var saved = await _repository.GetDepartmentAsync(department.Id);
        Assert.Equal(("IT", "Developers"), (saved!.Name, saved.Description));
    }

    [Fact]
    public async Task GetDepartmentAsync_Missing_ReturnsNull()
    {
        Assert.Null(await _repository.GetDepartmentAsync(99));
    }

    [Fact]
    public async Task GetDepartmentsAsync_SecondPage_ReturnsRemainingItemsAndTotalCount()
    {
        _context.Departments.AddRange(
            new Department { Name = "A" }, new Department { Name = "B" }, new Department { Name = "C" });
        await _context.SaveChangesAsync();

        var page = await _repository.GetDepartmentsAsync(new DepartmentFilter { Page = 2, PageSize = 2 });

        Assert.Equal("C", Assert.Single(page.Items).Name);
        Assert.Equal((2, 2, 3), (page.Page, page.PageSize, page.TotalCount));
    }

    [Fact]
    public async Task IsNameExistsAsync_IgnoresCaseAndExcludedId()
    {
        var department = new Department { Name = "IT" };
        await _repository.CreateDepartmentAsync(department);

        Assert.True(await _repository.IsNameExistsAsync("it"));
        Assert.False(await _repository.IsNameExistsAsync("it", department.Id));
        Assert.False(await _repository.IsNameExistsAsync("HR"));
    }
}
