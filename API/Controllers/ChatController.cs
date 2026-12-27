using API.Extensions;
using Application.DTOs.Chat;
using Application.Interfaces.Services;
using Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ChatController(IChatService service) : ControllerBase
{
    private readonly IChatService _service = service;

    [HttpPost]
    public async Task<IActionResult> Ask(ChatRequestDTO chatDTO, CancellationToken cancellationToken)
    {
        var reply = await _service.AskAsync(chatDTO, User.IsInRole(Roles.Admin), cancellationToken);
        return this.ToActionResult(reply);
    }
}
