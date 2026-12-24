using API.Extensions;
using Application.DTOs.Positions;
using Application.Filters;
using Application.Interfaces.Services;
using Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PositionsController(IPositionService service):ControllerBase
{
    private readonly IPositionService _service = service;

    [HttpGet]
    public async Task<IActionResult> GetPositions([FromQuery] PositionFilter filter)
    {
        var positions = await _service.GetPositionsAsync(filter);
        return this.ToActionResult(positions);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPosition(int id)
    {
        var position = await _service.GetPositionAsync(id);
        return this.ToActionResult(position);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(CreatePositionDTO positionDTO)
    {
        var create = await _service.CreatePositionAsync(positionDTO);
        return this.ToActionResult(create);
    }
}