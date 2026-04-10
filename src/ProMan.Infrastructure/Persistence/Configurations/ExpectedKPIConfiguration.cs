using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class ExpectedKPIConfiguration : IEntityTypeConfiguration<ExpectedKPI>
{
    public void Configure(EntityTypeBuilder<ExpectedKPI> builder)
    {
        builder.ToTable("ExpectedKPIs");

        builder.HasKey(k => k.Id);

        builder.Property(k => k.SuccessInputDataId).IsRequired();

        builder.Property(k => k.KpiName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(k => k.TargetValue)
            .HasMaxLength(100);

        builder.Property(k => k.Unit)
            .HasMaxLength(50);

        builder.Property(k => k.CreatedAt).HasColumnType("datetime2");
        builder.Property(k => k.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(k => k.SuccessInputDataId);
    }
}
