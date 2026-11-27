using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Domain.Models;

public class LeaveRequest
{
    public int Id {get;set;}
    public Employee Employee {get;set;}=null!;
    [Range(1,int.MaxValue)] public int EmployeeId {get;set;}
    public LeaveType LeaveType {get;set;}
    public DateTime StartDate {get;set;}
    public DateTime EndDate {get;set;}
    public LeaveStatus Status {get;set;} = LeaveStatus.Pending;
    public string? Reason {get;set;}
    public DateTime CreatedAt {get;set;}
}
