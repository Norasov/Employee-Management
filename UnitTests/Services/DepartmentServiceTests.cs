using Application.DTOs.Departments;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Models;
using Moq;

namespace UnitTests.Services;

public class DepartmentServiceTests
{
    private readonly Mock<IDepartmentRepository> _repository = new();
    private readonly DepartmentService _service;

    public DepartmentServiceTests() => _service = new DepartmentService(_repository.Object);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDepartmentAsync_EmptyName_ReturnsBadRequest(string? name)
    {
        var result = await _service.CreateDepartmentAsync(new CreateDepartmentDTO { Name = name! });

        Assert.Equal(StatusCodes.BadRequest, result.Type);
        _repository.Verify(r => r.CreateDepartmentAsync(It.IsAny<Department>()), Times.Never);
    }

    [Fact]
    public async Task CreateDepartmentAsync_NameExists_ReturnsConflict()
    {
        _repository.Setup(r => r.IsNameExistsAsync("IT", 0)).ReturnsAsync(true);

        var result = await _service.CreateDepartmentAsync(new CreateDepartmentDTO { Name = "IT" });

        Assert.Equal(StatusCodes.Conflict, result.Type);
        _repository.Verify(r => r.CreateDepartmentAsync(It.IsAny<Department>()), Times.Never);
    }

    [Fact]
    public async Task CreateDepartmentAsync_ValidData_SavesTrimmedNameAndReturnsCreated()
    {
        _repository.Setup(r => r.CreateDepartmentAsync(It.IsAny<Department>())).ReturnsAsync(true);

        var result = await _service.CreateDepartmentAsync(
            new CreateDepartmentDTO { Name = "  IT  ", Description = "Developers" });

        Assert.Equal(StatusCodes.Created, result.Type);
        Assert.True(result.Data);
        _repository.Verify(r => r.CreateDepartmentAsync(
            It.Is<Department>(d => d.Name == "IT" && d.Description == "Developers")), Times.Once);
    }

    [Theory]
    [InlineData(true, StatusCodes.NoContent)]
    [InlineData(false, StatusCodes.NotFound)]
    public async Task DeleteDepartmentAsync_RepositoryResult_ReturnsMatchingStatus(bool deleted, StatusCodes expected)
    {
        _repository.Setup(r => r.DeleteDepartmentAsync(1)).ReturnsAsync(deleted);

        var result = await _service.DeleteDepartmentAsync(1);

        Assert.Equal(expected, result.Type);
    }

    [Fact]
    public async Task GetDepartmentAsync_Missing_ReturnsNotFound()
    {
        var result = await _service.GetDepartmentAsync(99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task GetDepartmentAsync_Exists_ReturnsMappedDto()
    {
        var department = new Department { Id = 1, Name = "IT", Description = "Developers" };
        _repository.Setup(r => r.GetDepartmentAsync(1)).ReturnsAsync(department);

        var result = await _service.GetDepartmentAsync(1);

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Equal("IT", result.Data!.Name);
        Assert.Equal("Developers", result.Data.Description);
        Assert.Equal(department.CreatedAt, result.Data.CreatedAt);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetDepartmentsAsync_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        var result = await _service.GetDepartmentsAsync(new DepartmentFilter { Page = page, PageSize = pageSize });

        Assert.Equal(StatusCodes.BadRequest, result.Type);
    }

    [Theory]
    [InlineData("  IT ", "IT")]
    [InlineData("   ", null)]
    public async Task GetDepartmentsAsync_ValidFilter_NormalizesNameAndReturnsPage(string name, string? expectedName)
    {
        _repository.Setup(r => r.GetDepartmentsAsync(It.Is<DepartmentFilter>(f => f.Name == expectedName)))
            .ReturnsAsync(new PagedResult<Department>
            {
                Items = [new Department { Name = "IT" }],
                Page = 2,
                PageSize = 100,
                TotalCount = 101
            });

        var result = await _service.GetDepartmentsAsync(
            new DepartmentFilter { Name = name, Page = 2, PageSize = 100 });

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Equal("IT", Assert.Single(result.Data!.Items).Name);
        Assert.Equal((2, 100, 101), (result.Data.Page, result.Data.PageSize, result.Data.TotalCount));
    }

    [Fact]
    public async Task UpdateDepartmentAsync_EmptyName_ReturnsBadRequest()
    {
        var result = await _service.UpdateDepartmentAsync(new UpdateDepartmentDTO { Name = " " }, 1);

        Assert.Equal(StatusCodes.BadRequest, result.Type);
    }

    [Fact]
    public async Task UpdateDepartmentAsync_Missing_ReturnsNotFound()
    {
        var result = await _service.UpdateDepartmentAsync(new UpdateDepartmentDTO { Name = "HR" }, 99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task UpdateDepartmentAsync_NameTakenByAnother_ReturnsConflict()
    {
        _repository.Setup(r => r.GetDepartmentAsync(1)).ReturnsAsync(new Department { Id = 1, Name = "IT" });
        _repository.Setup(r => r.IsNameExistsAsync("HR", 1)).ReturnsAsync(true);

        var result = await _service.UpdateDepartmentAsync(new UpdateDepartmentDTO { Name = "HR" }, 1);

        Assert.Equal(StatusCodes.Conflict, result.Type);
        _repository.Verify(r => r.UpdateDepartmentAsync(It.IsAny<Department>()), Times.Never);
    }

    [Fact]
    public async Task UpdateDepartmentAsync_ValidData_SavesChangesAndReturnsNoContent()
    {
        _repository.Setup(r => r.GetDepartmentAsync(1)).ReturnsAsync(new Department { Id = 1, Name = "IT" });
        _repository.Setup(r => r.UpdateDepartmentAsync(It.IsAny<Department>())).ReturnsAsync(true);

        var result = await _service.UpdateDepartmentAsync(
            new UpdateDepartmentDTO { Name = " HR ", Description = "People" }, 1);

        Assert.Equal(StatusCodes.NoContent, result.Type);
        _repository.Verify(r => r.UpdateDepartmentAsync(
            It.Is<Department>(d => d.Id == 1 && d.Name == "HR" && d.Description == "People")), Times.Once);
    }
}
