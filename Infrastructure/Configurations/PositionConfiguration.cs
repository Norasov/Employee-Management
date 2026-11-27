using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.HasIndex(p => p.Title).IsUnique();
        builder.Property(p => p.MinSalary).HasPrecision(18,2);
        builder.Property(p => p.MaxSalary).HasPrecision(18,2);
    }

}
