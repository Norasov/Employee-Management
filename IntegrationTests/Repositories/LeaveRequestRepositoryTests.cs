using Domain.Enums;
using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Repositories;

namespace IntegrationTests.Repositories;

public class LeaveRequestRepositoryTests : IDisposable
{
    private static readonly DateTime Start = new(2030, 6, 10, 0, 0, 0, DateTimeKind.Utc);

    private readonly AppDbContext _context = InMemoryDb.Create();
    private readonly LeaveRequestRepository _repository;
    private readonly Employee _employee =
        InMemoryDb.NewEmployee("ali@test.com", new Department { Name = "IT" }, new Position { Title = "Developer" });

    public LeaveRequestRepositoryTests() => _repository = new LeaveRequestRepository(_context);

    public void Dispose() => _context.Dispose();

    // Заявка на 10–20 июня 2030.
    private async Task<LeaveRequest> AddRequestAsync(LeaveStatus status, DateTime? createdAt = null)
    {
        var request = new LeaveRequest
        {
            Employee = _employee,
            LeaveType = LeaveType.Vacation,
            StartDate = Start,
            EndDate = Start.AddDays(10),
            Status = status,
            CreatedAt = createdAt ?? Start
        };
        Assert.True(await _repository.CreateLeaveRequestAsync(request));
        return request;
    }

    [Fact]
    public async Task GetLeaveRequestByIdAsync_ReturnsSavedRequestOrNull()
    {
        var request = await AddRequestAsync(LeaveStatus.Pending);

        Assert.Equal(Start, (await _repository.GetLeaveRequestByIdAsync(request.Id))!.StartDate);
        Assert.Null(await _repository.GetLeaveRequestByIdAsync(99));
    }

    [Fact]
    public async Task GetLeaveRequestsAsync_StatusFilter_ReturnsOnlyMatchingWithEmployeeName()
    {
        await AddRequestAsync(LeaveStatus.Pending);
        var approved = await AddRequestAsync(LeaveStatus.Approved);

        var request = Assert.Single(await _repository.GetLeaveRequestsAsync(LeaveStatus.Approved));

        Assert.Equal((approved.Id, "Ali", "Valiev"), (request.Id, request.EmployeeFirstName, request.EmployeeLastName));
    }

    [Fact]
    public async Task GetLeaveRequestsAsync_NoFilter_ReturnsAllNewestFirst()
    {
        var newest = await AddRequestAsync(LeaveStatus.Pending, Start.AddDays(1));
        var oldest = await AddRequestAsync(LeaveStatus.Rejected, Start);

        var requests = await _repository.GetLeaveRequestsAsync(null);

        Assert.Equal([newest.Id, oldest.Id], requests.Select(r => r.Id));
    }

    [Theory]
    [InlineData(LeaveStatus.Pending, 10, 12, true)]
    [InlineData(LeaveStatus.Approved, -5, 0, true)]
    [InlineData(LeaveStatus.Approved, 11, 12, false)]
    [InlineData(LeaveStatus.Approved, -5, -1, false)]
    [InlineData(LeaveStatus.Rejected, 0, 10, false)]
    public async Task HasOverlappingLeaveRequestAsync_ChecksDatesAndStatus(
        LeaveStatus status, int fromOffset, int toOffset, bool expected)
    {
        await AddRequestAsync(status);

        var overlaps = await _repository.HasOverlappingLeaveRequestAsync(
            _employee.Id, Start.AddDays(fromOffset), Start.AddDays(toOffset));

        Assert.Equal(expected, overlaps);
    }
}
