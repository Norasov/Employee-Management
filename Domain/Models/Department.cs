using System.ComponentModel.DataAnnotations;

namespace Domain.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    [MaxLength(2000)] public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
}
