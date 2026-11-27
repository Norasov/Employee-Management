using Application.DTOs.Employees;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.Interfaces.Repositories;
using Application.Mappings;
using Domain.Models;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class EmployeeRepository(AppDbContext context) : IEmployeeRepository
{
    private readonly AppDbContext _context = context;

    public async Task<bool> ChangeIsActiveAsync(int id)
    {
        var changed = await _context.Employees
                .Where(e => e.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.IsActive, false));

        return changed > 0;
    }


    public async Task<bool> CreateEmployeeAsync(Employee employee)
    {
        _context.Employees.Add(employee);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<EmployeeInfo?> GetEmployeeAsync(int id)
    {
        return await _context.Employees
            .AsNoTracking()
            .Where(e => e.Id == id)
            .ToInfo()
            .FirstOrDefaultAsync();
    }

    public async Task<Employee?> GetEmployeeByIdAsync(int id)
    {
        return await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<LeaveRequest>> GetEmployeeLeaveRequestsAsync(int id)
    {
        return await _context.LeaveRequests
                .AsNoTracking()
                .Where(l => l.EmployeeId == id)
                .OrderByDescending(l => l.StartDate)
                .ThenByDescending(l => l.Id)
                .ToListAsync();
    }

    public async Task<PagedResult<EmployeeResponseDTO>> GetEmployeesAsync(EmployeeFilter filter)
    {
        var query = _context.Employees.AsNoTracking();

        if (filter.DepartmentId is not null)
            query = query.Where(e => e.DepartmentId == filter.DepartmentId);

        if (filter.PositionId is not null)
            query = query.Where(e => e.PositionId == filter.PositionId);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.FirstName, pattern) ||
                EF.Functions.ILike(e.LastName, pattern));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(e => e.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToResponseDTO()
            .ToListAsync();

        return new PagedResult<EmployeeResponseDTO>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> IsEmailExistsAsync(string email, int id)
    {
        return await _context.Employees
            .AnyAsync(e => e.Id != id && e.Email.ToLower() == email.ToLower());
    }


    public async Task<bool> UpdateEmployeeAsync(Employee employee)
    {
        var updated = await _context.Employees
            .Where(e => e.Id == employee.Id)
            .ExecuteUpdateAsync(u => u
                .SetProperty(e => e.FirstName, employee.FirstName)
                .SetProperty(e => e.LastName, employee.LastName)
                .SetProperty(e => e.Email, employee.Email)
                .SetProperty(e => e.Phone, employee.Phone)
                .SetProperty(e => e.HireDate, employee.HireDate)
                .SetProperty(e => e.Salary, employee.Salary)
                .SetProperty(e => e.DepartmentId, employee.DepartmentId)
                .SetProperty(e => e.PositionId, employee.PositionId));

        return updated > 0;
    }
}
