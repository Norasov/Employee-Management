using Application.DTOs.PageResults;
using Application.DTOs.Positions;
using Application.Filters;
using Application.HttpStatusCodes;

namespace Application.Interfaces.Services;

public interface IPositionService
{
    Task<ServiceStatusCodes<bool>> CreatePositionAsync(CreatePositionDTO positionDTO);
    Task<ServiceStatusCodes<PagedResult<PositionDTO>>> GetPositionsAsync(PositionFilter filter);
    Task<ServiceStatusCodes<PositionDTO>> GetPositionAsync(int id);
}