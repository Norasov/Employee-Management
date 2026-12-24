using Application.DTOs.Departments;
using Application.DTOs.PageResults;
using Application.Filters;
using Application.HttpStatusCodes;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Mappings;
using Domain.Models;

namespace Application.Services;

public class DepartmentService(IDepartmentRepository repository) : IDepartmentService
{
    private readonly IDepartmentRepository _repository = repository;

    public async Task<ServiceStatusCodes<bool>> CreateDepartmentAsync(CreateDepartmentDTO departmentDTO)
    {
        if (string.IsNullOrWhiteSpace(departmentDTO.Name))
            return ServiceStatusCodes<bool>.BadRequest("Вам необходимо заполнить название отдела.");

        var name = departmentDTO.Name.Trim();

        if (await _repository.IsNameExistsAsync(name))
            return ServiceStatusCodes<bool>.Conflict("Отдел с таким название уже существует.");

        Department department = new()
        {
            Name = name,
            Description = departmentDTO.Description,
        };


        var create = await _repository.CreateDepartmentAsync(department);
        return ServiceStatusCodes<bool>.Created(create);
    }

    public async Task<ServiceStatusCodes<bool>> DeleteDepartmentAsync(int id)
    {
        if (await _repository.HasEmployeesAsync(id))
            return ServiceStatusCodes<bool>.Conflict("Нельзя удалить отдел, в котором есть сотрудники.");

        var delete = await _repository.DeleteDepartmentAsync(id);
        if (!delete)
            return ServiceStatusCodes<bool>.NotFound("Отдел не найден.");

        return ServiceStatusCodes<bool>.NoContent();
    }

    public async Task<ServiceStatusCodes<DepartmentDTO>> GetDepartmentAsync(int id)
    {
        var department = await _repository.GetDepartmentAsync(id);
        if (department is null)
            return ServiceStatusCodes<DepartmentDTO>.NotFound("Отдел не найден.");

        return ServiceStatusCodes<DepartmentDTO>.Ok(department.ToDto());
    }

    public async Task<ServiceStatusCodes<PagedResult<DepartmentDTO>>> GetDepartmentsAsync(DepartmentFilter filter)
    {
        if (filter.Page < 1)
            return ServiceStatusCodes<PagedResult<DepartmentDTO>>
                .BadRequest("Page должен быть не меньше 1.");

        if (filter.PageSize < 1 || filter.PageSize > 100)
            return ServiceStatusCodes<PagedResult<DepartmentDTO>>
                .BadRequest("PageSize должен быть от 1 до 100.");

        filter.Name = string.IsNullOrWhiteSpace(filter.Name) ? null : filter.Name.Trim();

        var result = await _repository.GetDepartmentsAsync(filter);

        var page = new PagedResult<DepartmentDTO>
        {
            Items = result.Items.Select(d => d.ToDto()).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount
        };

        return ServiceStatusCodes<PagedResult<DepartmentDTO>>.Ok(page);
    }

    public async Task<ServiceStatusCodes<bool>> UpdateDepartmentAsync(UpdateDepartmentDTO departmentDTO, int id)
    {
        if (string.IsNullOrWhiteSpace(departmentDTO.Name))
            return ServiceStatusCodes<bool>.BadRequest("Название отдела не может быть пустым.");

        var department = await _repository.GetDepartmentAsync(id);

        if (department is null)
            return ServiceStatusCodes<bool>.NotFound("Отдел не найден.");

        var name = departmentDTO.Name.Trim();

        if (await _repository.IsNameExistsAsync(name, excludeId: id))
            return ServiceStatusCodes<bool>.Conflict("Отдел с таким названием уже существует.");

        department.Name = name;
        department.Description = departmentDTO.Description;

        var updated = await _repository.UpdateDepartmentAsync(department);

        return updated
            ? ServiceStatusCodes<bool>.NoContent()
            : ServiceStatusCodes<bool>.NotFound("Отдел не найден.");
    }
}