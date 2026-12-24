using Application.Filters;
using Domain.Models;
using Infrastructure.Data;
using Infrastructure.Repositories;

namespace IntegrationTests.Repositories;

public class PositionRepositoryTests : IDisposable
{
    private readonly AppDbContext _context = InMemoryDb.Create();
    private readonly PositionRepository _repository;

    public PositionRepositoryTests() => _repository = new PositionRepository(_context);

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task CreatePositionAsync_ValidPosition_CanBeReadBack()
    {
        var position = new Position { Title = "Developer", MinSalary = 100, MaxSalary = 200 };

        Assert.True(await _repository.CreatePositionAsync(position));

        var saved = await _repository.GetPositionAsync(position.Id);
        Assert.Equal(("Developer", 100m, 200m), (saved!.Title, saved.MinSalary, saved.MaxSalary));
    }

    [Fact]
    public async Task GetPositionAsync_Missing_ReturnsNull()
    {
        Assert.Null(await _repository.GetPositionAsync(99));
    }

    [Fact]
    public async Task GetPositionsAsync_SecondPage_ReturnsRemainingItemsAndTotalCount()
    {
        _context.Positions.AddRange(
            new Position { Title = "A" }, new Position { Title = "B" }, new Position { Title = "C" });
        await _context.SaveChangesAsync();

        var page = await _repository.GetPositionsAsync(new PositionFilter { Page = 2, PageSize = 2 });

        Assert.Equal("C", Assert.Single(page.Items).Title);
        Assert.Equal(3, page.TotalCount);
    }

    [Theory]
    [InlineData("DEVELOPER", true)]
    [InlineData("Manager", false)]
    public async Task IsPositionExistsAsync_Title_IgnoresCase(string title, bool expected)
    {
        await _repository.CreatePositionAsync(new Position { Title = "Developer" });

        Assert.Equal(expected, await _repository.IsPositionExistsAsync(title));
    }
}
