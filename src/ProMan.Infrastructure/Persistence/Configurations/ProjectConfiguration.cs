using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;
using ProMan.Domain.Enums;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.OwnerId).IsRequired();

        builder.Property(p => p.ProjectName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Description)
            .HasMaxLength(2000);

        builder.Property(p => p.ProjectType)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(p => p.IndustryDomain)
            .HasMaxLength(100);

        builder.Property(p => p.StartDate)
            .HasColumnType("date");

        builder.Property(p => p.ExpectedEndDate)
            .HasColumnType("date");

        builder.Property(p => p.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue(ProjectStatus.Active)
            .HasConversion<string>();

        builder.Property(p => p.TeamMemberCount)
            .HasDefaultValue(0);

        builder.Property(p => p.ArchivedAt)
            .HasColumnType("datetime2");

        builder.Property(p => p.CreatedAt).HasColumnType("datetime2");
        builder.Property(p => p.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(p => p.OwnerId);
        builder.HasIndex(p => new { p.OwnerId, p.Status });

        builder.HasMany(p => p.TeamMembers)
            .WithOne(tm => tm.Project)
            .HasForeignKey(tm => tm.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.RiskInputData)
            .WithOne(r => r.Project)
            .HasForeignKey<RiskInputData>(r => r.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.SuccessInputData)
            .WithOne(s => s.Project)
            .HasForeignKey<SuccessInputData>(s => s.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.AnalysisResults)
            .WithOne(ar => ar.Project)
            .HasForeignKey(ar => ar.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Reports)
            .WithOne(r => r.Project)
            .HasForeignKey(r => r.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.ActivityLogs)
            .WithOne(al => al.Project)
            .HasForeignKey(al => al.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
