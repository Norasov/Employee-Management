using System.Net;
using System.Net.Http.Json;
using Application.DTOs.PageResults;
using Application.DTOs.Positions;

namespace IntegrationTests.Api;

public class PositionsApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static CreatePositionDTO Dto(decimal min = 100, decimal max = 200)
        => new() { Title = "Developer", MinSalary = min, MaxSalary = max };

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/positions", Dto());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidData_PositionAppearsInList()
    {
        var client = await _factory.CreateAdminClientAsync();

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/positions", Dto())).StatusCode);

        var page = await client.GetFromJsonAsync<PagedResult<PositionDTO>>("/api/positions");
        var position = Assert.Single(page!.Items);
        Assert.Equal(("Developer", 100m, 200m), (position.Title, position.MinSalary, position.MaxSalary));
    }

    [Fact]
    public async Task Create_MinSalaryAboveMax_ReturnsBadRequest()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/positions", Dto(min: 300));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmployeeRole_ReturnsForbidden()
    {
        var client = await _factory.CreateEmployeeClientAsync();

        var response = await client.PostAsJsonAsync("/api/positions", Dto());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("developer")]
    [InlineData(" Developer ")]
    public async Task Create_DuplicateTitle_ReturnsConflict(string title)
    {
        var client = await _factory.CreateAdminClientAsync();
        await client.PostAsJsonAsync("/api/positions", Dto());
        var duplicate = Dto();
        duplicate.Title = title;

        var response = await client.PostAsJsonAsync("/api/positions", duplicate);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task GetPosition_Missing_ReturnsNotFound()
    {
        var response = await _factory.CreateClient().GetAsync("/api/positions/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
