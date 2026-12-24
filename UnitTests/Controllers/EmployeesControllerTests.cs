using API.Controllers;
using Application.DTOs.Employees;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Controllers;

public class EmployeesControllerTests
{
    private readonly Mock<IEmployeeService> _service = new();
    private readonly EmployeesController _controller;

    public EmployeesControllerTests() => _controller = new EmployeesController(_service.Object);

    [Fact]
    public async Task GetEmployees_ReturnsOkWithPage()
    {
        var filter = new EmployeeFilter();
        var page = new PagedResult<EmployeeResponseDTO>();
        _service.Setup(s => s.GetEmployeesAsync(filter))
            .ReturnsAsync(ServiceStatusCodes<PagedResult<EmployeeResponseDTO>>.Ok(page));

        var result = await _controller.GetEmployees(filter);

        Assert.Same(page, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GetEmployeesById_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.GetEmployeeAsync(99))
            .ReturnsAsync(ServiceStatusCodes<EmployeeDTO>.NotFound("Сотрудник не найден."));

        Assert.IsType<NotFoundObjectResult>(await _controller.GetEmployeesById(99));
    }

    [Fact]
    public async Task GetEmployeeLeaveRequests_Exists_ReturnsOkWithRequests()
    {
        List<EmployeeLeaveRequestDTO> requests = [new()];
        _service.Setup(s => s.GetEmployeeLeaveRequestsAsync(1))
            .ReturnsAsync(ServiceStatusCodes<List<EmployeeLeaveRequestDTO>>.Ok(requests));

        var result = await _controller.GetEmployeeLeaveRequests(1);

        Assert.Same(requests, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Create_EmailExists_ReturnsConflict()
    {
        var dto = new CreateEmployeeDTO();
        _service.Setup(s => s.CreateEmployeeAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.Conflict("Занято"));

        Assert.IsType<ConflictObjectResult>(await _controller.Create(dto));
    }

    [Fact]
    public async Task Update_ValidData_ReturnsNoContent()
    {
        var dto = new UpdateEmployeeDTO();
        _service.Setup(s => s.UpdateEmployeeAsync(dto, 1)).ReturnsAsync(ServiceStatusCodes<bool>.NoContent());

        Assert.IsType<NoContentResult>(await _controller.Update(dto, 1));
    }

    [Fact]
    public async Task ChangeIsActive_ActiveEmployee_ReturnsOk()
    {
        _service.Setup(s => s.ChangeIsActiveAsync(1)).ReturnsAsync(ServiceStatusCodes<bool>.Ok(true));

        Assert.IsType<OkObjectResult>(await _controller.ChangeIsActive(1));
    }
}
