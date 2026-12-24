using Application.DTOs.LeaveRequests;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Moq;

namespace UnitTests.Services;

public class LeaveRequestServiceTests
{
    private readonly Mock<ILeaveRequestRepository> _repository = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly LeaveRequestService _service;

    public LeaveRequestServiceTests()
    {
        _employees.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1 });
        _repository.Setup(r => r.CreateLeaveRequestAsync(It.IsAny<LeaveRequest>())).ReturnsAsync(true);
        _service = new LeaveRequestService(_repository.Object, _employees.Object);
    }

    // Начало через 10 дней, чтобы тесты не зависели от смены суток.
    private static CreateLeaveRequestDTO Dto(int days = 5, LeaveType type = LeaveType.Vacation)
    {
        var start = DateTime.UtcNow.Date.AddDays(10);
        return new CreateLeaveRequestDTO
        {
            EmployeeId = 1,
            LeaveType = type,
            StartDate = start,
            EndDate = start.AddDays(days - 1),
            Reason = "Rest"
        };
    }

    public static TheoryData<string, Action<CreateLeaveRequestDTO>> InvalidData => new()
    {
        { "zero employee id", d => d.EmployeeId = 0 },
        { "unknown leave type", d => d.LeaveType = (LeaveType)99 },
        { "end before start", d => d.EndDate = d.StartDate.AddDays(-1) },
        { "start in the past", d => d.StartDate = DateTime.UtcNow.AddDays(-2) }
    };

    [Theory]
    [MemberData(nameof(InvalidData), DisableDiscoveryEnumeration = true)]
    public async Task CreateLeaveRequestAsync_InvalidData_ReturnsBadRequest(string scenario, Action<CreateLeaveRequestDTO> spoil)
    {
        var dto = Dto();
        spoil(dto);

        var result = await _service.CreateLeaveRequestAsync(dto);

        Assert.True(result.Type == StatusCodes.BadRequest, $"{scenario}: {result.Type}");
        _repository.Verify(r => r.CreateLeaveRequestAsync(It.IsAny<LeaveRequest>()), Times.Never);
    }

    [Theory]
    [InlineData(LeaveType.Vacation, 28, StatusCodes.Created)]
    [InlineData(LeaveType.Vacation, 29, StatusCodes.BadRequest)]
    [InlineData(LeaveType.Sick, 29, StatusCodes.Created)]
    public async Task CreateLeaveRequestAsync_Duration_LimitsOnlyVacationTo28Days(LeaveType type, int days, StatusCodes expected)
    {
        var result = await _service.CreateLeaveRequestAsync(Dto(days, type));

        Assert.Equal(expected, result.Type);
    }

    [Fact]
    public async Task CreateLeaveRequestAsync_MissingEmployee_ReturnsNotFound()
    {
        var dto = Dto();
        dto.EmployeeId = 99;

        var result = await _service.CreateLeaveRequestAsync(dto);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task CreateLeaveRequestAsync_TerminatedEmployee_ReturnsConflict()
    {
        _employees.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1, IsActive = false });

        var result = await _service.CreateLeaveRequestAsync(Dto());

        Assert.Equal(StatusCodes.Conflict, result.Type);
        _repository.Verify(r => r.CreateLeaveRequestAsync(It.IsAny<LeaveRequest>()), Times.Never);
    }

    [Fact]
    public async Task CreateLeaveRequestAsync_ValidData_SavesPendingRequestWithoutTime()
    {
        var dto = Dto();
        var (start, end) = (dto.StartDate, dto.EndDate);
        dto.StartDate = start.AddHours(9);
        dto.EndDate = end.AddHours(18);

        var result = await _service.CreateLeaveRequestAsync(dto);

        Assert.Equal(StatusCodes.Created, result.Type);
        _repository.Verify(r => r.CreateLeaveRequestAsync(It.Is<LeaveRequest>(l =>
            l.EmployeeId == 1 && l.LeaveType == LeaveType.Vacation && l.Reason == "Rest" &&
            l.StartDate == start && l.EndDate == end && l.Status == LeaveStatus.Pending)), Times.Once);
    }

    [Fact]
    public async Task GetLeaveRequestsAsync_UnknownStatus_ReturnsBadRequest()
    {
        var result = await _service.GetLeaveRequestsAsync((LeaveStatus)99);

        Assert.Equal(StatusCodes.BadRequest, result.Type);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(LeaveStatus.Pending)]
    public async Task GetLeaveRequestsAsync_ValidStatus_ReturnsRequestsWithFullName(LeaveStatus? status)
    {
        _repository.Setup(r => r.GetLeaveRequestsAsync(status)).ReturnsAsync(
            [new LeaveRequestInfo { Id = 7, EmployeeFirstName = "Ali", EmployeeLastName = "Valiev" }]);

        var result = await _service.GetLeaveRequestsAsync(status);

        var item = Assert.Single(result.Data!);
        Assert.Equal((7, "Ali Valiev"), (item.Id, item.EmployeeName));
    }

    [Theory]
    [InlineData(true, LeaveStatus.Approved)]
    [InlineData(false, LeaveStatus.Rejected)]
    public async Task ReviewLeaveRequestAsync_PendingRequest_ChangesToExpectedStatus(bool approve, LeaveStatus expected)
    {
        _repository.Setup(r => r.GetLeaveRequestByIdAsync(1)).ReturnsAsync(new LeaveRequest { Id = 1 });
        _repository.Setup(r => r.ChangeStatusAsync(1, expected)).ReturnsAsync(true);

        var result = approve
            ? await _service.ApproveLeaveRequestAsync(1)
            : await _service.RejectLeaveRequestAsync(1);

        Assert.Null(result.Error);
        _repository.Verify(r => r.ChangeStatusAsync(1, expected), Times.Once);
    }

    [Fact]
    public async Task ApproveLeaveRequestAsync_ReviewedByAnotherMeanwhile_ReturnsConflict()
    {
        _repository.Setup(r => r.GetLeaveRequestByIdAsync(1)).ReturnsAsync(new LeaveRequest { Id = 1 });
        _repository.Setup(r => r.ChangeStatusAsync(1, LeaveStatus.Approved)).ReturnsAsync(false);

        var result = await _service.ApproveLeaveRequestAsync(1);

        Assert.Equal(StatusCodes.Conflict, result.Type);
    }
}
