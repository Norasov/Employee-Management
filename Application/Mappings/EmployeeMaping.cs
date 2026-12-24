using Application.DTOs.Employees;
using Domain.Models;

namespace Application.Mappings;

public static class EmployeeMaping
{
    public static IQueryable<EmployeeResponseDTO> ToResponseDTO(this IQueryable<Employee> query)
        => query.Select(e => new EmployeeResponseDTO
        {
            Id = e.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Email = e.Email,
            HireDate = e.HireDate,
            Salary = e.Salary,
            IsActive = e.IsActive,
            DepartmentName = e.Department.Name,
            PositionTitle = e.Position.Title
        });

    public static IQueryable<EmployeeInfo> ToInfo(this IQueryable<Employee> query)
        => query.Select(e => new EmployeeInfo
        {
            Id = e.Id,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Email = e.Email,
            Phone = e.Phone,
            HireDate = e.HireDate,
            Salary = e.Salary,
            IsActive = e.IsActive,
            DepartmentId = e.DepartmentId,
            PositionId = e.PositionId,
            DepartmentName = e.Department.Name,
            PositionTitle = e.Position.Title
        });
}