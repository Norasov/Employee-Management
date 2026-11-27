using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Domain.Models;

public class LeaveRequestInfo
{
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int EmployeeId { get; set; }
    [Required, Length(3, 50)] public string EmployeeFirstName { get; set; } = null!; 
    [Required, Length(3, 50)] public string EmployeeLastName { get; set; } = null!;  
    public LeaveType LeaveType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public LeaveStatus Status { get; set; }
    [MaxLength(2000)] public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }

}
