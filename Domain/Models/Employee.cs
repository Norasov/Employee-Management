using System.ComponentModel.DataAnnotations;

namespace Domain.Models;

public class Employee
{
    public int Id {get;set;}
    public string FirstName {get;set;}=null!;
    public string LastName {get;set;}=null!;
    public string Email {get;set;}=null!;
    public string? Phone {get;set;}
    public DateTime HireDate {get;set;}
    public decimal Salary {get;set;}
    public bool IsActive {get;set;} = true;

    public Department Department {get;set;} =null!;
    [Required,Range(1,int.MaxValue)] public int DepartmentId {get;set;}

    public Position Position {get;set;}=null!;
    [Required,Range(1,int.MaxValue)] public int PositionId {get;set;}
}
