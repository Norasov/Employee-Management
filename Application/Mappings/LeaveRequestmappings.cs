using Domain.Models;

namespace Application.Mappings;

public static class LeaveRequestmappings
{
    public static IQueryable<LeaveRequestInfo> ToInfo(this IQueryable<LeaveRequest> query)
        => query.Select(l => new LeaveRequestInfo
        {
            Id = l.Id,
            EmployeeId = l.EmployeeId,
            EmployeeFirstName = l.Employee.FirstName,
            EmployeeLastName = l.Employee.LastName,
            LeaveType = l.LeaveType,
            StartDate = l.StartDate,
            EndDate = l.EndDate,
            Status = l.Status,
            Reason = l.Reason,
            CreatedAt = l.CreatedAt
        });
}
