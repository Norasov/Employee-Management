using API.Controllers;
using API.Extensions;
using Application.HttpStatusCodes;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Moq;

namespace UnitTests.Controllers;

public class ToActionResultTests
{
    [Theory]
    [InlineData(StatusCodes.Ok, 200)]
    [InlineData(StatusCodes.Created, 201)]
    [InlineData(StatusCodes.NoContent, 204)]
    [InlineData(StatusCodes.BadRequest, 400)]
    [InlineData(StatusCodes.Unauthorized, 401)]
    [InlineData(StatusCodes.NotFound, 404)]
    [InlineData(StatusCodes.Conflict, 409)]
    [InlineData(StatusCodes.Locked, 423)]
    [InlineData(StatusCodes.ServiceUnavailable, 503)]
    [InlineData((StatusCodes)99, 500)]
    public void ToActionResult_ServiceStatus_MapsToHttpStatus(StatusCodes type, int expected)
    {
        ControllerBase controller = new AuthController(Mock.Of<IAuthService>());

        var result = controller.ToActionResult(new ServiceStatusCodes<string> { Type = type });

        Assert.Equal(expected, Assert.IsAssignableFrom<IStatusCodeActionResult>(result).StatusCode);
    }
}
