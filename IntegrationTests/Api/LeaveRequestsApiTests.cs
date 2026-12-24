using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Employees;
using Application.DTOs.LeaveRequests;
using Domain.Enums;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Api;

public class LeaveRequestsApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private Task<LeaveRequest> AddRequestAsync(LeaveStatus status = LeaveStatus.Pending) => _factory.WithDbAsync(async db =>
    {
        var start = DateTime.UtcNow.Date.AddDays(10);
        var request = new LeaveRequest
        {
            Employee = new Employee
            {
                FirstName = "Ali",
                LastName = "Valiev",
                Email = "ali@test.com",
                Department = new Department { Name = "IT" },
                Position = new Position { Title = "Developer" }
            },
            LeaveType = LeaveType.Vacation,
            StartDate = start,
            EndDate = start.AddDays(5),
            Status = status
        };
        db.LeaveRequests.Add(request);
        await db.SaveChangesAsync();
        return request;
    });

    private Task<LeaveStatus> GetStatusAsync(int id)
        => _factory.WithDbAsync(db => db.LeaveRequests.Where(l => l.Id == id).Select(l => l.Status).SingleAsync());

    [Fact]
    public async Task Create_Admin_SavesPendingRequestForEmployee()
    {
        var existing = await AddRequestAsync(LeaveStatus.Rejected);
        var client = await _factory.CreateAdminClientAsync();
        var start = DateTime.UtcNow.Date.AddDays(40);

        var response = await client.PostAsJsonAsync("/api/leaverequests", new CreateLeaveRequestDTO
        {
            EmployeeId = existing.EmployeeId, LeaveType = LeaveType.Sick, StartDate = start, EndDate = start.AddDays(2)
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var requests = await client.GetFromJsonAsync<List<EmployeeLeaveRequestDTO>>(
            $"/api/employees/{existing.EmployeeId}/leave-requests");
        Assert.Equal((LeaveType.Sick, LeaveStatus.Pending), (requests![0].LeaveType, requests[0].Status));
        Assert.NotEqual(default, requests[0].CreatedAt);
        Assert.NotEqual(0, requests[0].Id);
    }

    [Fact]
    public async Task GetLeaveRequests_StatusFilter_ReturnsOnlyMatching()
    {
        await AddRequestAsync();
        var client = await _factory.CreateAdminClientAsync();
        const string url = "/api/leaverequests/leave-request-status?status=";

        var pending = await client.GetFromJsonAsync<List<LeaveRequestListItemDTO>>(url + "Pending");
        var approved = await client.GetFromJsonAsync<List<LeaveRequestListItemDTO>>(url + "Approved");

        Assert.Equal("Ali Valiev", Assert.Single(pending!).EmployeeName);
        Assert.Empty(approved!);
    }

    [Fact]
    public async Task Approve_Anonymous_ReturnsUnauthorizedAndKeepsStatus()
    {
        var request = await AddRequestAsync();

        var response = await _factory.CreateClient().PostAsync($"/api/leaverequests/{request.Id}/approve", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(LeaveStatus.Pending, await GetStatusAsync(request.Id));
    }

    [Theory]
    [InlineData("approve", LeaveStatus.Approved)]
    [InlineData("reject", LeaveStatus.Rejected)]
    public async Task Review_PendingRequest_ChangesStatus(string action, LeaveStatus expected)
    {
        var request = await AddRequestAsync();
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsync($"/api/leaverequests/{request.Id}/{action}", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, await GetStatusAsync(request.Id));
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task Review_AlreadyApprovedRequest_ReturnsConflictAndKeepsStatus(string action)
    {
        var request = await AddRequestAsync(LeaveStatus.Approved);
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsync($"/api/leaverequests/{request.Id}/{action}", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(LeaveStatus.Approved, await GetStatusAsync(request.Id));
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task Review_MissingRequest_ReturnsNotFound(string action)
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsync($"/api/leaverequests/99/{action}", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    public async Task Review_EmployeeRole_ReturnsForbiddenAndKeepsStatus(string action)
    {
        var request = await AddRequestAsync();
        var client = await _factory.CreateEmployeeClientAsync();

        var response = await client.PostAsync($"/api/leaverequests/{request.Id}/{action}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(LeaveStatus.Pending, await GetStatusAsync(request.Id));
    }

    [Fact]
    public async Task GetLeaveRequests_EmployeeRole_ReturnsForbidden()
    {
        var client = await _factory.CreateEmployeeClientAsync();

        var response = await client.GetAsync("/api/leaverequests/leave-request-status");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(LeaveStatus.Pending, 5, HttpStatusCode.Conflict)]
    [InlineData(LeaveStatus.Pending, 6, HttpStatusCode.Created)]
    [InlineData(LeaveStatus.Rejected, 5, HttpStatusCode.Created)]
    public async Task Create_DatesNearExistingRequest_RejectsOnlyOverlap(
        LeaveStatus existingStatus, int startOffset, HttpStatusCode expected)
    {
        var existing = await AddRequestAsync(existingStatus);
        var client = await _factory.CreateAdminClientAsync();
        var start = existing.StartDate.AddDays(startOffset);

        var response = await client.PostAsJsonAsync("/api/leaverequests", new CreateLeaveRequestDTO
        {
            EmployeeId = existing.EmployeeId, LeaveType = LeaveType.Vacation, StartDate = start, EndDate = start.AddDays(2)
        });

        Assert.Equal(expected, response.StatusCode);
    }
}
