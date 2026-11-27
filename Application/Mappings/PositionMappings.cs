using Application.DTOs.Positions;
using Domain.Models;

namespace Application.Mappings;

public static class PositionMappings
{
    public static PositionDTO ToDto(this Position position) => new()
    {
        Title = position.Title,
        MinSalary = position.MinSalary,
        MaxSalary = position.MaxSalary
    };

}
