using API.Controllers;
using Application.DTOs.Departments;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Controllers;

public class DepartmentsControllerTests
{
    private readonly Mock<IDepartmentService> _service = new();
    private readonly DepartmentsController _controller;

    public DepartmentsControllerTests() => _controller = new DepartmentsController(_service.Object);

    [Fact]
    public async Task GetDepartments_ReturnsOkWithPage()
    {
        var filter = new DepartmentFilter();
        var page = new PagedResult<DepartmentDTO>();
        _service.Setup(s => s.GetDepartmentsAsync(filter))
            .ReturnsAsync(ServiceStatusCodes<PagedResult<DepartmentDTO>>.Ok(page));

        var result = await _controller.GetDepartments(filter);

        Assert.Same(page, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GetDepartment_Exists_ReturnsOkWithDepartment()
    {
        var department = new DepartmentDTO { Name = "IT" };
        _service.Setup(s => s.GetDepartmentAsync(1)).ReturnsAsync(ServiceStatusCodes<DepartmentDTO>.Ok(department));

        var result = await _controller.GetDepartment(1);

        Assert.Same(department, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GetDepartment_Missing_ReturnsNotFoundWithError()
    {
        _service.Setup(s => s.GetDepartmentAsync(99))
            .ReturnsAsync(ServiceStatusCodes<DepartmentDTO>.NotFound("Отдел не найден."));

        var result = await _controller.GetDepartment(99);

        Assert.Equal("Отдел не найден.", Assert.IsType<NotFoundObjectResult>(result).Value);
    }

    [Fact]
    public async Task Create_ValidData_Returns201()
    {
        var dto = new CreateDepartmentDTO { Name = "IT" };
        _service.Setup(s => s.CreateDepartmentAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.Created(true));

        var result = await _controller.Create(dto);

        Assert.Equal(201, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task Update_ValidData_ReturnsNoContent()
    {
        var dto = new UpdateDepartmentDTO { Name = "HR" };
        _service.Setup(s => s.UpdateDepartmentAsync(dto, 1)).ReturnsAsync(ServiceStatusCodes<bool>.NoContent());

        Assert.IsType<NoContentResult>(await _controller.Update(dto, 1));
    }

    [Fact]
    public async Task Delete_Exists_ReturnsNoContent()
    {
        _service.Setup(s => s.DeleteDepartmentAsync(1)).ReturnsAsync(ServiceStatusCodes<bool>.NoContent());

        Assert.IsType<NoContentResult>(await _controller.Delete(1));
    }
}
