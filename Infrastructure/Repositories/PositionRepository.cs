using Application.DTOs.PageResults;
using Application.Filters;
using Application.Interfaces.Repositories;
using Domain.Models;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class PositionRepository(AppDbContext context) : IPositionRepository
{
    private readonly AppDbContext _context = context;
    public async Task<bool> CreatePositionAsync(Position position)
    {
        _context.Positions.Add(position);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<Position?> GetPositionAsync(int id)
    {
        return await _context.Positions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<PagedResult<Position>> GetPositionsAsync(PositionFilter filter)
    {
        var query = _context.Positions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Title))
            query = query.Where(p => EF.Functions.ILike(p.Title, $"%{filter.Title}%"));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResult<Position>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> IsPositionExistsAsync(string title)
    {
        return await _context.Positions
                    .AnyAsync(p => p.Title.ToLower() == title.ToLower());
    }

}