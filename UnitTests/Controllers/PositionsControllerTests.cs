using API.Controllers;
using Application.DTOs.PageResults;
using Application.DTOs.Positions;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Controllers;

public class PositionsControllerTests
{
    private readonly Mock<IPositionService> _service = new();
    private readonly PositionsController _controller;

    public PositionsControllerTests() => _controller = new PositionsController(_service.Object);

    [Fact]
    public async Task GetPositions_ReturnsOkWithPage()
    {
        var filter = new PositionFilter();
        var page = new PagedResult<PositionDTO>();
        _service.Setup(s => s.GetPositionsAsync(filter))
            .ReturnsAsync(ServiceStatusCodes<PagedResult<PositionDTO>>.Ok(page));

        var result = await _controller.GetPositions(filter);

        Assert.Same(page, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GetPosition_Missing_ReturnsNotFound()
    {
        _service.Setup(s => s.GetPositionAsync(99))
            .ReturnsAsync(ServiceStatusCodes<PositionDTO>.NotFound("Должность не найдена."));

        Assert.IsType<NotFoundObjectResult>(await _controller.GetPosition(99));
    }

    [Fact]
    public async Task Create_InvalidData_ReturnsBadRequest()
    {
        var dto = new CreatePositionDTO();
        _service.Setup(s => s.CreatePositionAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.BadRequest("Ошибка"));

        Assert.IsType<BadRequestObjectResult>(await _controller.Create(dto));
    }
}
