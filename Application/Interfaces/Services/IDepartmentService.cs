using Application.DTOs.Departments;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;

namespace Application.Interfaces.Services;

public interface IDepartmentService
{
    Task<ServiceStatusCodes<bool>> CreateDepartmentAsync(CreateDepartmentDTO departmentDTO);
    Task<ServiceStatusCodes<PagedResult<DepartmentDTO>>> GetDepartmentsAsync(DepartmentFilter filter);
    Task<ServiceStatusCodes<bool>> DeleteDepartmentAsync(int id);
    Task<ServiceStatusCodes<bool>> UpdateDepartmentAsync(UpdateDepartmentDTO departmentDTO, int id);
    Task<ServiceStatusCodes<DepartmentDTO>> GetDepartmentAsync(int id);
}
