using System.ComponentModel.DataAnnotations;

namespace Domain.Models;

public class EmployeeInfo
{
    public int Id { get; set; }
    [Required, Length(2,150)] public string FirstName {get;set;}=null!;
    [Required, Length(2,150)] public string LastName {get;set;}=null!;
    [Required, Length(2,150)] public string Email {get;set;}=null!;
    [MaxLength(30)] public string? Phone {get;set;}
    public DateTime HireDate {get;set;}
    [Range(0,double.MaxValue)] public decimal Salary {get;set;}
    public bool IsActive {get;set;}
    public string DepartmentName { get; set; } = null!;
    public string PositionTitle { get; set; } = null!;
    public int DepartmentId { get; set; }
    public int PositionId { get; set; }
}
