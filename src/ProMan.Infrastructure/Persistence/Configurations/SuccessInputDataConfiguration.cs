using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class SuccessInputDataConfiguration : IEntityTypeConfiguration<SuccessInputData>
{
    public void Configure(EntityTypeBuilder<SuccessInputData> builder)
    {
        builder.ToTable("SuccessInputData");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.ProjectId).IsRequired();

        builder.Property(s => s.ProjectGoalsClarity).IsRequired();
        builder.Property(s => s.RequirementsStability).IsRequired();

        builder.Property(s => s.StakeholderInvolvement)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(s => s.RiskMitigationPlanning)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(s => s.HistoricalPerformance)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(s => s.AdditionalContext)
            .HasMaxLength(2000);

        builder.Property(s => s.CreatedAt).HasColumnType("datetime2");
        builder.Property(s => s.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(s => s.ProjectId).IsUnique();

        builder.HasMany(s => s.ExpectedKPIs)
            .WithOne(k => k.SuccessInputData)
            .HasForeignKey(k => k.SuccessInputDataId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
