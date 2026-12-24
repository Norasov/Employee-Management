using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Employees;
using Application.DTOs.LeaveRequests;
using Application.DTOs.PageResults;
using Domain.Enums;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Api;

public class EmployeesApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<Employee> AddEmployeeAsync() => _factory.WithDbAsync(async db =>
    {
        var employee = new Employee
        {
            FirstName = "Ali",
            LastName = "Valiev",
            Email = "ali@test.com",
            HireDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Salary = 150,
            Department = new Department { Name = "IT" },
            Position = new Position { Title = "Developer", MinSalary = 100, MaxSalary = 200 }
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    });

    private static CreateEmployeeDTO NewEmployee(Employee sameJobAs, string email, decimal salary = 150) => new()
    {
        FirstName = "Olim",
        LastName = "Karimov",
        Email = email,
        HireDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Salary = salary,
        DepartmentId = sameJobAs.DepartmentId,
        PositionId = sameJobAs.PositionId
    };

    [Fact]
    public async Task Create_EmployeeRole_ReturnsForbidden()
    {
        var existing = await AddEmployeeAsync();
        var client = await _factory.CreateEmployeeClientAsync();

        var response = await client.PostAsJsonAsync("/api/employees", NewEmployee(existing, "olim@test.com"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("olim@test.com", 150, HttpStatusCode.Created, 2)]
    [InlineData("ALI@test.com", 150, HttpStatusCode.Conflict, 1)]
    [InlineData("olim@test.com", 201, HttpStatusCode.BadRequest, 1)]
    public async Task Create_Admin_SavesOnlyValidEmployee(string email, int salary, HttpStatusCode expected, int expectedCount)
    {
        var existing = await AddEmployeeAsync();
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/employees", NewEmployee(existing, email, salary));

        Assert.Equal(expected, response.StatusCode);
        var page = await client.GetFromJsonAsync<PagedResult<EmployeeResponseDTO>>("/api/employees");
        Assert.Equal(expectedCount, page!.TotalCount);
    }

    [Fact]
    public async Task GetEmployee_Admin_ReturnsIdDepartmentAndPosition()
    {
        var existing = await AddEmployeeAsync();

        var client = await _factory.CreateAdminClientAsync();

        var employee = await client.GetFromJsonAsync<EmployeeDTO>($"/api/employees/{existing.Id}");

        Assert.Equal(existing.Id, employee!.Id);
        Assert.Equal(("ali@test.com", "IT", "Developer"), (employee.Email, employee.DepartmentName, employee.PositionTitle));
    }

    [Fact]
    public async Task GetEmployees_Admin_ReturnsEmail()
    {
        await AddEmployeeAsync();
        var client = await _factory.CreateAdminClientAsync();

        var page = await client.GetFromJsonAsync<PagedResult<EmployeeResponseDTO>>("/api/employees");

        Assert.Equal("ali@test.com", Assert.Single(page!.Items).Email);
    }

    [Theory]
    [InlineData("/api/employees")]
    [InlineData("/api/employees/1")]
    [InlineData("/api/employees/1/leave-requests")]
    public async Task ReadEmployeeData_NotAdmin_IsDenied(string url)
    {
        await AddEmployeeAsync();
        var employeeClient = await _factory.CreateEmployeeClientAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employeeClient.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Update_Admin_ChangesEmployee()
    {
        var existing = await AddEmployeeAsync();
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync($"/api/employees/{existing.Id}", new UpdateEmployeeDTO
        {
            FirstName = "Vali",
            LastName = "Valiev",
            Email = "ali@test.com",
            HireDate = existing.HireDate,
            Salary = 200,
            DepartmentId = existing.DepartmentId,
            PositionId = existing.PositionId
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await _factory.WithDbAsync(db => db.Employees.SingleAsync());
        Assert.Equal(("Vali", 200m), (updated.FirstName, updated.Salary));
    }

    [Fact]
    public async Task Terminate_Admin_DeactivatesOnceAndBlocksLeaveRequests()
    {
        var existing = await AddEmployeeAsync();
        var client = await _factory.CreateAdminClientAsync();
        var url = $"/api/employees/{existing.Id}/terminate";

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync(url, null)).StatusCode);

        Assert.False(await _factory.WithDbAsync(db => db.Employees.Select(e => e.IsActive).SingleAsync()));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync(url, null)).StatusCode);
        var start = DateTime.UtcNow.Date.AddDays(10);
        var leave = await client.PostAsJsonAsync("/api/leaverequests", new CreateLeaveRequestDTO
        {
            EmployeeId = existing.Id, LeaveType = LeaveType.Sick, StartDate = start, EndDate = start
        });
        Assert.Equal(HttpStatusCode.Conflict, leave.StatusCode);
    }
}
