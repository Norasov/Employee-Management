using API.Controllers;
using Application.DTOs.Auth;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _service = new();
    private readonly AuthController _controller;

    public AuthControllerTests() => _controller = new AuthController(_service.Object);

    [Fact]
    public async Task Register_ValidData_Returns201()
    {
        var dto = new RegisterDTO();
        _service.Setup(s => s.RegisterAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.Created(true));

        var result = await _controller.Register(dto);

        Assert.Equal(201, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var dto = new LoginDTO();
        _service.Setup(s => s.LoginAsync(dto)).ReturnsAsync(ServiceStatusCodes<bool>.Unauthorized("Неверно"));

        Assert.IsType<UnauthorizedObjectResult>(await _controller.Login(dto));
    }

    [Fact]
    public async Task Logout_ReturnsOk()
    {
        _service.Setup(s => s.LogoutAsync()).ReturnsAsync(ServiceStatusCodes<bool>.Ok(true));

        Assert.IsType<OkObjectResult>(await _controller.Logout());
    }
}
