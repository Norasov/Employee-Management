using Application.DTOs.PageResults;
using Application.Filters;
using Domain.Models;

namespace Application.Interfaces.Repositories;

public interface IPositionRepository
{
    Task<bool> CreatePositionAsync(Position position);
    Task<PagedResult<Position>> GetPositionsAsync(PositionFilter filter);
    Task<Position?> GetPositionAsync(int id);
    Task<bool> IsPositionExistsAsync(string title);
}
