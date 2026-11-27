using System.ComponentModel.DataAnnotations;

namespace Domain.Models;

public class Position
{
    public int Id {get;set;}
    public string Title {get;set;}=null!;
    [Range(0, double.MaxValue)] public decimal MinSalary {get;set;}
    [Range(0, double.MaxValue)] public decimal MaxSalary {get;set;}
}