using Application.DTOs.PageResults;
using Application.DTOs.Positions;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Models;
using Moq;

namespace UnitTests.Services;

public class PositionServiceTests
{
    private readonly Mock<IPositionRepository> _repository = new();
    private readonly PositionService _service;

    public PositionServiceTests() => _service = new PositionService(_repository.Object);

    [Theory]
    [InlineData("", 100, 200)]
    [InlineData("  ", 100, 200)]
    [InlineData("Developer", 0, 200)]
    [InlineData("Developer", -1, 200)]
    [InlineData("Developer", 200, 200)]
    [InlineData("Developer", 300, 200)]
    public async Task CreatePositionAsync_InvalidData_ReturnsBadRequest(string title, int min, int max)
    {
        var result = await _service.CreatePositionAsync(
            new CreatePositionDTO { Title = title, MinSalary = min, MaxSalary = max });

        Assert.Equal(StatusCodes.BadRequest, result.Type);
        _repository.Verify(r => r.CreatePositionAsync(It.IsAny<Position>()), Times.Never);
    }

    [Fact]
    public async Task CreatePositionAsync_ValidData_SavesAndReturnsCreated()
    {
        _repository.Setup(r => r.CreatePositionAsync(It.IsAny<Position>())).ReturnsAsync(true);

        var result = await _service.CreatePositionAsync(
            new CreatePositionDTO { Title = "Developer", MinSalary = 100, MaxSalary = 200 });

        Assert.Equal(StatusCodes.Created, result.Type);
        Assert.True(result.Data);
        _repository.Verify(r => r.CreatePositionAsync(It.Is<Position>(
            p => p.Title == "Developer" && p.MinSalary == 100 && p.MaxSalary == 200)), Times.Once);
    }

    [Fact]
    public async Task GetPositionAsync_Missing_ReturnsNotFound()
    {
        var result = await _service.GetPositionAsync(99);

        Assert.Equal(StatusCodes.NotFound, result.Type);
    }

    [Fact]
    public async Task GetPositionAsync_Exists_ReturnsMappedDto()
    {
        _repository.Setup(r => r.GetPositionAsync(1))
            .ReturnsAsync(new Position { Id = 1, Title = "Developer", MinSalary = 100, MaxSalary = 200 });

        var result = await _service.GetPositionAsync(1);

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Equal(("Developer", 100m, 200m), (result.Data!.Title, result.Data.MinSalary, result.Data.MaxSalary));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetPositionsAsync_InvalidPaging_ReturnsBadRequest(int page, int pageSize)
    {
        var result = await _service.GetPositionsAsync(new PositionFilter { Page = page, PageSize = pageSize });

        Assert.Equal(StatusCodes.BadRequest, result.Type);
    }

    [Fact]
    public async Task GetPositionsAsync_ValidFilter_TrimsTitleAndReturnsPage()
    {
        _repository.Setup(r => r.GetPositionsAsync(It.Is<PositionFilter>(f => f.Title == "Dev")))
            .ReturnsAsync(new PagedResult<Position>
            {
                Items = [new Position { Title = "Developer" }],
                Page = 1,
                PageSize = 20,
                TotalCount = 1
            });

        var result = await _service.GetPositionsAsync(new PositionFilter { Title = " Dev " });

        Assert.Equal(StatusCodes.Ok, result.Type);
        Assert.Equal("Developer", Assert.Single(result.Data!.Items).Title);
        Assert.Equal(1, result.Data.TotalCount);
    }
}
