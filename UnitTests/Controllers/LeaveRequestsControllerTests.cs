using API.Controllers;
using Application.DTOs.LeaveRequests;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Controllers;

public class LeaveRequestsControllerTests
{
    private readonly Mock<ILeaveRequestService> _service = new();
    private readonly LeaveRequestsController _controller;

    public LeaveRequestsControllerTests() => _controller = new LeaveRequestsController(_service.Object);

    [Fact]
    public async Task Create_ValidData_Returns201()
    {
        var dto = new CreateLeaveRequestDTO();
        _service.Setup(s => s.CreateLeaveRequestAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.Created(true));

        var result = await _controller.Create(dto);

        Assert.Equal(201, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task GetLeaveRequests_WithStatus_ReturnsOkWithRequests()
    {
        List<LeaveRequestListItemDTO> requests = [new()];
        _service.Setup(s => s.GetLeaveRequestsAsync(LeaveStatus.Pending))
            .ReturnsAsync(ServiceStatusCodes<List<LeaveRequestListItemDTO>>.Ok(requests));

        var result = await _controller.GetLeaveRequests(LeaveStatus.Pending);

        Assert.Same(requests, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Approve_CallsApproveOnly()
    {
        _service.Setup(s => s.ApproveLeaveRequestAsync(1)).ReturnsAsync(ServiceStatusCodes<bool>.Ok(true));

        Assert.IsType<OkObjectResult>(await _controller.Approve(1));
        _service.Verify(s => s.RejectLeaveRequestAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Reject_CallsRejectOnly()
    {
        _service.Setup(s => s.RejectLeaveRequestAsync(1)).ReturnsAsync(ServiceStatusCodes<bool>.Ok(true));

        Assert.IsType<OkObjectResult>(await _controller.Reject(1));
        _service.Verify(s => s.ApproveLeaveRequestAsync(It.IsAny<int>()), Times.Never);
    }
}
