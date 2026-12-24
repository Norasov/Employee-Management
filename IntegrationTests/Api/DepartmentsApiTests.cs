using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Departments;
using Application.DTOs.PageResults;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Api;

public class DepartmentsApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<int> AddDepartmentAsync(string name) => _factory.WithDbAsync(async db =>
    {
        var department = new Department { Name = name };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        return department.Id;
    });

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync("/api/departments", new CreateDepartmentDTO { Name = "IT" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmployeeRole_ReturnsForbidden()
    {
        var client = await _factory.CreateEmployeeClientAsync();

        var response = await client.PostAsJsonAsync("/api/departments", new CreateDepartmentDTO { Name = "IT" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Admin_DepartmentAppearsInList()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/departments", new CreateDepartmentDTO { Name = "IT" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var page = await client.GetFromJsonAsync<PagedResult<DepartmentDTO>>("/api/departments");
        Assert.Equal("IT", Assert.Single(page!.Items).Name);
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsConflict()
    {
        await AddDepartmentAsync("IT");
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/departments", new CreateDepartmentDTO { Name = "it" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task GetDepartment_Missing_ReturnsNotFound()
    {
        var response = await _factory.CreateClient().GetAsync("/api/departments/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetDepartments_InvalidPageSize_ReturnsBadRequest()
    {
        var response = await _factory.CreateClient().GetAsync("/api/departments?pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_Admin_ChangesDepartment()
    {
        var id = await AddDepartmentAsync("IT");
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync($"/api/departments/{id}",
            new UpdateDepartmentDTO { Name = "HR", Description = "People" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await client.GetFromJsonAsync<DepartmentDTO>($"/api/departments/{id}");
        Assert.Equal(("HR", "People"), (updated!.Name, updated.Description));
    }

    [Fact]
    public async Task Delete_Admin_RemovesOnlyThatDepartment()
    {
        var id = await AddDepartmentAsync("IT");
        await AddDepartmentAsync("HR");
        var client = await _factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/departments/{id}")).StatusCode);

        Assert.Equal(["HR"], await _factory.WithDbAsync(db => db.Departments.Select(d => d.Name).ToListAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/departments/{id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_DepartmentWithEmployees_ReturnsConflict()
    {
        var id = await _factory.WithDbAsync(async db =>
        {
            var employee = new Employee
            {
                FirstName = "Ali",
                LastName = "Valiev",
                Email = "ali@test.com",
                Department = new Department { Name = "IT" },
                Position = new Position { Title = "Developer" }
            };
            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            return employee.DepartmentId;
        });
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.DeleteAsync($"/api/departments/{id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
