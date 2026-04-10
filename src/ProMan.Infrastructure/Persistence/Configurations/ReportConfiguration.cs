using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.ProjectId).IsRequired();

        builder.Property(r => r.ReportType)
            .IsRequired()
            .HasMaxLength(30)
            .HasConversion<string>();

        builder.Property(r => r.ReportContent)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(r => r.GeneratedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(r => r.CreatedAt).HasColumnType("datetime2");
        builder.Property(r => r.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(r => r.ProjectId);
        builder.HasIndex(r => new { r.ProjectId, r.ReportType });
    }
}
