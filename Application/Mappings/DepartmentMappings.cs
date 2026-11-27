using Application.DTOs.Departments;
using Domain.Models;

namespace Application.Mappings;

public static class DepartmentMappings
{
    public static DepartmentDTO ToDto(this Department department) => new()
    {
        Name = department.Name,
        Description = department.Description,
        CreatedAt = department.CreatedAt
    };
}
