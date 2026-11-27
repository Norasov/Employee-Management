namespace Application.Filters;

public class EmployeeFilter
{
    public int? DepartmentId {get;set;}
    public int? PositionId {get;set;}
    public string? Search {get;set;}
    public int Page {get;set;}=1;
    public int PageSize {get;set;}=20;
}
