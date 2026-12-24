using Application.Filters;
using Domain.Enums;
using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Repositories;

namespace IntegrationTests.Repositories;

public class EmployeeRepositoryTests : IDisposable
{
    private readonly AppDbContext _context = InMemoryDb.Create();
    private readonly EmployeeRepository _repository;
    private readonly Department _it = new() { Name = "IT" };
    private readonly Department _hr = new() { Name = "HR" };
    private readonly Position _developer = new() { Title = "Developer" };
    private readonly Position _recruiter = new() { Title = "Recruiter" };
    private readonly Employee _first;
    private readonly Employee _second;

    public EmployeeRepositoryTests()
    {
        _repository = new EmployeeRepository(_context);
        _first = InMemoryDb.NewEmployee("first@test.com", _it, _developer);
        _second = InMemoryDb.NewEmployee("second@test.com", _hr, _recruiter);
        _context.Employees.AddRange(_first, _second);
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task CreateEmployeeAsync_ValidEmployee_CanBeReadBack()
    {
        var employee = InMemoryDb.NewEmployee("third@test.com", _it, _developer);

        Assert.True(await _repository.CreateEmployeeAsync(employee));

        var saved = await _repository.GetEmployeeByIdAsync(employee.Id);
        Assert.Equal("third@test.com", saved!.Email);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task GetEmployeeAsync_Exists_IncludesDepartmentAndPositionNames()
    {
        var info = await _repository.GetEmployeeAsync(_first.Id);

        Assert.Equal(("IT", "Developer"), (info!.DepartmentName, info.PositionTitle));
    }

    [Fact]
    public async Task GetEmployeeAsync_Missing_ReturnsNull()
    {
        Assert.Null(await _repository.GetEmployeeAsync(99));
        Assert.Null(await _repository.GetEmployeeByIdAsync(99));
    }

    [Fact]
    public async Task GetEmployeesAsync_DepartmentFilter_ReturnsOnlyThatDepartment()
    {
        var page = await _repository.GetEmployeesAsync(new EmployeeFilter { DepartmentId = _it.Id });

        Assert.Equal(_first.Id, Assert.Single(page.Items).Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task GetEmployeesAsync_PositionFilter_ReturnsOnlyThatPosition()
    {
        var page = await _repository.GetEmployeesAsync(new EmployeeFilter { PositionId = _recruiter.Id });

        Assert.Equal(_second.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task GetEmployeesAsync_SecondPage_ReturnsNextEmployeeAndTotalCount()
    {
        var page = await _repository.GetEmployeesAsync(new EmployeeFilter { Page = 2, PageSize = 1 });

        Assert.Equal(_second.Id, Assert.Single(page.Items).Id);
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task IsEmailExistsAsync_IgnoresCaseAndExcludedId()
    {
        Assert.True(await _repository.IsEmailExistsAsync("FIRST@test.com", 0));
        Assert.False(await _repository.IsEmailExistsAsync("FIRST@test.com", _first.Id));
        Assert.False(await _repository.IsEmailExistsAsync("nobody@test.com", 0));
    }

    [Fact]
    public async Task GetEmployeeLeaveRequestsAsync_ReturnsOnlyOwnRequestsNewestFirst()
    {
        var start = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        LeaveRequest Request(Employee employee, DateTime from) => new()
        {
            Employee = employee, LeaveType = LeaveType.Sick, StartDate = from, EndDate = from.AddDays(1), CreatedAt = from
        };
        _context.LeaveRequests.AddRange(
            Request(_first, start), Request(_first, start.AddMonths(1)), Request(_second, start));
        await _context.SaveChangesAsync();

        var requests = await _repository.GetEmployeeLeaveRequestsAsync(_first.Id);

        Assert.Equal([start.AddMonths(1), start], requests.Select(r => r.StartDate));
    }
}
