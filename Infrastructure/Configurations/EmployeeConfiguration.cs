using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(f => f.FirstName).IsRequired().HasMaxLength(150);
        builder.Property(l => l.LastName).IsRequired().HasMaxLength(150);
        builder.HasIndex(e => e.Email).IsUnique();
        builder.Property(p => p.Phone).HasMaxLength(30);
        builder.Property(s => s.Salary).HasPrecision(18,2);
    }
}
