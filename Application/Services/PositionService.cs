using Application.DTOs.PageResults;
using Application.DTOs.Positions;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Mappings;
using Domain.Models;

namespace Application.Services;

public class PositionService(IPositionRepository repository) : IPositionService
{
    private readonly IPositionRepository _repository = repository;
    public async Task<ServiceStatusCodes<bool>> CreatePositionAsync(CreatePositionDTO positionDTO)
    {
        if (string.IsNullOrWhiteSpace(positionDTO.Title))
            return ServiceStatusCodes<bool>.BadRequest("Вам необходимо заполнить название должности");

        if (positionDTO.MinSalary <= 0)
            return ServiceStatusCodes<bool>.BadRequest("Минимальная зарплата должна быть больше нуля.");

        if (positionDTO.MinSalary >= positionDTO.MaxSalary)
            return ServiceStatusCodes<bool>.BadRequest("Минимальная зарплата должна быть меньше максимальной");

        var title = positionDTO.Title.Trim();

        if (await _repository.IsPositionExistsAsync(title))
            return ServiceStatusCodes<bool>.Conflict("Должность с таким названием уже существует.");

        Position position = new()
        {
            Title = title,
            MinSalary = positionDTO.MinSalary,
            MaxSalary = positionDTO.MaxSalary
        };

        var create = await _repository.CreatePositionAsync(position);
        return ServiceStatusCodes<bool>.Created(create);
    }

    public async Task<ServiceStatusCodes<PositionDTO>> GetPositionAsync(int id)
    {
        var position = await _repository.GetPositionAsync(id);
        if (position is null)
            return ServiceStatusCodes<PositionDTO>.NotFound("Должность не найдена.");

        PositionDTO positionDTO = new()
        {
            Title = position.Title,
            MinSalary = position.MinSalary,
            MaxSalary = position.MaxSalary
        };

        return ServiceStatusCodes<PositionDTO>.Ok(positionDTO);
    }

    public async Task<ServiceStatusCodes<PagedResult<PositionDTO>>> GetPositionsAsync(PositionFilter filter)
    {
        if (filter.Page < 1)
            return ServiceStatusCodes<PagedResult<PositionDTO>>
                .BadRequest("Page должен быть не меньше 1.");

        if (filter.PageSize < 1 || filter.PageSize > 100)
            return ServiceStatusCodes<PagedResult<PositionDTO>>
                .BadRequest("PageSize должен быть от 1 до 100.");

        filter.Title = string.IsNullOrWhiteSpace(filter.Title) ? null : filter.Title.Trim();

        var result = await _repository.GetPositionsAsync(filter);

        var page = new PagedResult<PositionDTO>
        {
            Items = result.Items.Select(p => p.ToDto()).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };

        return ServiceStatusCodes<PagedResult<PositionDTO>>.Ok(page);
    }
}