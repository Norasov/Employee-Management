using Application.DTOs.PageResults;
using Application.Filters;
using Application.Interfaces.Repositories;
using Domain.Models;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class DepartmentRepository(AppDbContext context) : IDepartmentRepository
{
    private readonly AppDbContext _context = context;
    public async Task<bool> CreateDepartmentAsync(Department department)
    {
        _context.Departments.Add(department);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteDepartmentAsync(int id)
    {
        var deleted = await _context.Departments
            .Where(d => d.Id == id)
            .ExecuteDeleteAsync();
        return deleted > 0;
    }

    public async Task<bool> HasEmployeesAsync(int id)
    {
        return await _context.Employees.AnyAsync(e => e.DepartmentId == id);
    }

    public async Task<Department?> GetDepartmentAsync(int id)
    {
        return await _context.Departments.FindAsync(id);
    }

    public async Task<PagedResult<Department>> GetDepartmentsAsync(DepartmentFilter filter)
    {
        var query = _context.Departments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Name))
            query = query.Where(d => EF.Functions.ILike(d.Name, $"%{filter.Name}%"));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(d => d.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResult<Department>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };

    }

    public async Task<bool> IsNameExistsAsync(string name, int excludeId = 0)
    {
        return await _context.Departments
                .AnyAsync(d => d.Id != excludeId && d.Name.ToLower() == name.ToLower());
    }


    public async Task<bool> UpdateDepartmentAsync(Department department)
    {
        var updated = await _context.Departments
                .Where(d => d.Id == department.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.Name, department.Name)
                    .SetProperty(d => d.Description, department.Description)
                    .SetProperty(d => d.CreatedAt, department.CreatedAt));

        return updated > 0;
    }
}