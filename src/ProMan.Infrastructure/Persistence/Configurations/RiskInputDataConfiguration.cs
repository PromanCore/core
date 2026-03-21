using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class RiskInputDataConfiguration : IEntityTypeConfiguration<RiskInputData>
{
    public void Configure(EntityTypeBuilder<RiskInputData> builder)
    {
        builder.ToTable("RiskInputData");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.ProjectId).IsRequired();

        builder.Property(r => r.ProjectType)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.ProjectSize)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(r => r.IndustryDomain)
            .HasMaxLength(100);

        builder.Property(r => r.BudgetRange)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.TimelineDuration)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.ResourceAvailability)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.TeamExperienceLevel)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.TechnologyComplexity)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(r => r.ExternalDependenciesDescription)
            .HasMaxLength(1000);

        builder.Property(r => r.AdditionalContext)
            .HasMaxLength(2000);

        builder.Property(r => r.CreatedAt).HasColumnType("datetime2");
        builder.Property(r => r.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(r => r.ProjectId).IsUnique();
    }
}
