using Application.DTOs.Employees;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Moq;

namespace UnitTests.Services;

public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _repository = new();
    private readonly Mock<IDepartmentRepository> _departments = new();
    private readonly Mock<IPositionRepository> _positions = new();
    private readonly EmployeeService _service;

    public EmployeeServiceTests()
    {
        _departments.Setup(r => r.GetDepartmentAsync(1)).ReturnsAsync(new Department { Id = 1, Name = "IT" });
        _positions.Setup(r => r.GetPositionAsync(1))
            .ReturnsAsync(new Position { Id = 1, Title = "Developer", MinSalary = 100, MaxSalary = 200 });

        _service = new EmployeeService(_repository.Object, _departments.Object, _positions.Object);
    }

    private static CreateEmployeeDTO ValidCreateDto() => new()
    {
        FirstName = "Ali",
        LastName = "Valiev",
        Email = "ali@test.com",
        Phone = "+992000000000",
        HireDate = new DateTime(2024, 1, 1),
        Salary = 150,
        DepartmentId = 1,
        PositionId = 1
    };

    private static UpdateEmployeeDTO ValidUpdateDto() => new()
    {
        FirstName = "Ali",
        LastName = "Valiev",
        Email = "ali@test.com",
        HireDate = new DateTime(2024, 1, 1),
        Salary = 150,
        DepartmentId = 1,
        PositionId = 1
    };

    public static TheoryData<string, Action<CreateEmployeeDTO>> InvalidCreateData => new()
    {
        { "empty first name", d => d.FirstName = " " },
        { "empty last name", d => d.LastName = " " },
        { "empty email", d => d.Email = " " },
        { "hire date in future", d => d.HireDate = DateTime.Now.AddDays(1) },
        { "negative salary", d => d.Salary = -1 },
        { "negative department", d => d.DepartmentId = -1 },
        { "negative position", d => d.PositionId = -1 },
        { "salary below position range", d => d.Salary = 99 },
        { "salary above position range", d => d.Salary = 201 }
    };

    [Theory]
    [MemberData(nameof(InvalidCreateData), DisableDiscoveryEnumeration = true)]
    public async Task CreateEmployeeAsync_InvalidData_ReturnsBadRequest(string scenario, Action<CreateEmployeeDTO> spoil)
    {
        var dto = ValidCreateDto();
        spoil(dto);

        var result = await _service.CreateEmployeeAsync(dto);

        Assert.True(result.Type == StatusCodes.BadRequest, $"{scenario}: {result.Type}");
        _repository.Verify(r => r.CreateEmployeeAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task CreateEmployeeAsync_EmailExists_ReturnsConflict()
    {
        _repository.Setup(r => r.IsEmailExistsAsync("ali@test.com", 0)).ReturnsAsync(true);

        var result = await _service.CreateEmployeeAsync(ValidCreateDto());

        Assert.Equal(StatusCodes.Conflict, result.Type);
    }

    [Theory]
    [InlineData(99, 1, "Отдел не найден.")]
    [InlineData(1, 99, "Должность не найдена.")]
    public async Task CreateEmployeeAsync_MissingReference_ReturnsNotFound(int departmentId, int positionId, string error)
    {
        var dto = ValidCreateDto();
        dto.DepartmentId = departmentId;
        dto.PositionId = positionId;

        var result = await _service.CreateEmployeeAsync(dto);

        Assert.Equal(StatusCodes.NotFound, result.Type);
        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    public async Task CreateEmployeeAsync_SalaryOnRangeBoundary_SavesAndReturnsCreated(int salary)
    {
        _repository.Setup(r => r.CreateEmployeeAsync(It.IsAny<Employee>())).ReturnsAsync(true);
        var dto = ValidCreateDto();
        dto.Salary = salary;

        var result = await _service.CreateEmployeeAsync(dto);

        Assert.Equal(StatusCodes.Created, result.Type);
        Assert.True(result.Data);
        _repository.Verify(r => r.CreateEmployeeAsync(It.Is<Employee>(e =>
            e.FirstName == "Ali" && e.LastName == "Valiev" && e.Email == "ali@test.com" &&
            e.Phone == "+992000000000" && e.HireDate == dto.HireDate && e.Salary == salary &&
            e.DepartmentId == 1 && e.PositionId == 1 && e.IsActive)), Times.Once);
    }

    [Fact]
    public async Task ChangeIsActiveAsync_Missing_ReturnsNotFound()
    {
        var result = await _service.ChangeIsActiveAsync(99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task ChangeIsActiveAsync_AlreadyTerminated_ReturnsConflict()
    {
        _repository.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1, IsActive = false });

        var result = await _service.ChangeIsActiveAsync(1);

        Assert.Equal(StatusCodes.Conflict, result.Type);
        _repository.Verify(r => r.ChangeIsActiveAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ChangeIsActiveAsync_ActiveEmployee_ReturnsOk()
    {
        _repository.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1 });
        _repository.Setup(r => r.ChangeIsActiveAsync(1)).ReturnsAsync(true);

        var result = await _service.ChangeIsActiveAsync(1);

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.True(result.Data);
    }

    [Fact]
    public async Task GetEmployeeAsync_Missing_ReturnsNotFound()
    {
        var result = await _service.GetEmployeeAsync(99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task GetEmployeeAsync_Exists_ReturnsMappedDto()
    {
        _repository.Setup(r => r.GetEmployeeAsync(1)).ReturnsAsync(new EmployeeInfo
        {
            Id = 1,
            FirstName = "Ali",
            Email = "ali@test.com",
            Salary = 150,
            IsActive = true,
            DepartmentName = "IT",
            PositionTitle = "Developer"
        });

        var result = await _service.GetEmployeeAsync(1);

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Equal(("Ali", "ali@test.com", 150m), (result.Data!.FirstName, result.Data.Email, result.Data.Salary));
        Assert.Equal(("IT", "Developer", true), (result.Data.DepartmentName, result.Data.PositionTitle, result.Data.IsActive));
    }

    [Fact]
    public async Task GetEmployeeLeaveRequestsAsync_MissingEmployee_ReturnsNotFound()
    {
        var result = await _service.GetEmployeeLeaveRequestsAsync(99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task GetEmployeeLeaveRequestsAsync_Exists_ReturnsMappedRequests()
    {
        _repository.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1 });
        _repository.Setup(r => r.GetEmployeeLeaveRequestsAsync(1)).ReturnsAsync(
            [new LeaveRequest { LeaveType = LeaveType.Sick, Status = LeaveStatus.Approved, Reason = "Flu" }]);

        var result = await _service.GetEmployeeLeaveRequestsAsync(1);

        var request = Assert.Single(result.Data!);
        Assert.Equal((LeaveType.Sick, LeaveStatus.Approved, "Flu"), (request.LeaveType, request.Status, request.Reason));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetEmployeesAsync_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        var result = await _service.GetEmployeesAsync(new EmployeeFilter { Page = page, PageSize = pageSize });

        Assert.Equal(StatusCodes.BadRequest, result.Type);
    }

    [Fact]
    public async Task GetEmployeesAsync_ValidFilter_TrimsSearchAndReturnsPage()
    {
        var page = new PagedResult<EmployeeResponseDTO> { TotalCount = 1 };
        _repository.Setup(r => r.GetEmployeesAsync(It.Is<EmployeeFilter>(f => f.Search == "Ali"))).ReturnsAsync(page);

        var result = await _service.GetEmployeesAsync(new EmployeeFilter { Search = " Ali " });

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Same(page, result.Data);
    }

    public static TheoryData<string, Action<UpdateEmployeeDTO>> InvalidUpdateData => new()
    {
        { "empty first name", d => d.FirstName = " " },
        { "empty last name", d => d.LastName = " " },
        { "empty email", d => d.Email = " " },
        { "hire date in future", d => d.HireDate = DateTime.Now.AddDays(1) },
        { "negative salary", d => d.Salary = -1 },
        { "negative department", d => d.DepartmentId = -1 },
        { "negative position", d => d.PositionId = -1 },
        { "salary below position range", d => d.Salary = 99 },
        { "salary above position range", d => d.Salary = 201 }
    };

    [Theory]
    [MemberData(nameof(InvalidUpdateData), DisableDiscoveryEnumeration = true)]
    public async Task UpdateEmployeeAsync_InvalidData_ReturnsBadRequest(string scenario, Action<UpdateEmployeeDTO> spoil)
    {
        var dto = ValidUpdateDto();
        spoil(dto);

        var result = await _service.UpdateEmployeeAsync(dto, 1);

        Assert.True(result.Type == StatusCodes.BadRequest, $"{scenario}: {result.Type}");
        _repository.Verify(r => r.UpdateEmployeeAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task UpdateEmployeeAsync_EmailTakenByAnother_ReturnsConflict()
    {
        _repository.Setup(r => r.IsEmailExistsAsync("ali@test.com", 1)).ReturnsAsync(true);

        var result = await _service.UpdateEmployeeAsync(ValidUpdateDto(), 1);

        Assert.Equal(StatusCodes.Conflict, result.Type);
    }

    [Theory]
    [InlineData(99, 1, "Отдел не найден.")]
    [InlineData(1, 99, "Должность не найдена.")]
    [InlineData(1, 1, "Сотрудник не найден.")]
    public async Task UpdateEmployeeAsync_MissingEntity_ReturnsNotFound(int departmentId, int positionId, string error)
    {
        var dto = ValidUpdateDto();
        dto.DepartmentId = departmentId;
        dto.PositionId = positionId;

        var result = await _service.UpdateEmployeeAsync(dto, 99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task UpdateEmployeeAsync_ValidData_SavesChangesAndReturnsNoContent()
    {
        _repository.Setup(r => r.GetEmployeeByIdAsync(1)).ReturnsAsync(new Employee { Id = 1, FirstName = "Old" });
        _repository.Setup(r => r.UpdateEmployeeAsync(It.IsAny<Employee>())).ReturnsAsync(true);

        var result = await _service.UpdateEmployeeAsync(ValidUpdateDto(), 1);

        Assert.Equal(StatusCodes.NoContent, result.Type);
        _repository.Verify(r => r.UpdateEmployeeAsync(It.Is<Employee>(e =>
            e.Id == 1 && e.FirstName == "Ali" && e.LastName == "Valiev" && e.Email == "ali@test.com" &&
            e.Salary == 150 && e.DepartmentId == 1 && e.PositionId == 1)), Times.Once);
    }
}
