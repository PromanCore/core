using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class AnalysisResultConfiguration : IEntityTypeConfiguration<AnalysisResult>
{
    public void Configure(EntityTypeBuilder<AnalysisResult> builder)
    {
        builder.ToTable("AnalysisResults");

        builder.HasKey(ar => ar.Id);

        builder.Property(ar => ar.ProjectId).IsRequired();

        builder.Property(ar => ar.AnalysisType)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(ar => ar.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(ar => ar.Version).IsRequired();

        builder.Property(ar => ar.ResultData)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(ar => ar.PartialResponse)
            .HasDefaultValue(false);

        builder.Property(ar => ar.DataSourcesUsed)
            .HasColumnType("nvarchar(max)");

        builder.Property(ar => ar.CreatedAt).HasColumnType("datetime2");
        builder.Property(ar => ar.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(ar => new { ar.ProjectId, ar.AnalysisType });
        builder.HasIndex(ar => new { ar.ProjectId, ar.MemberId, ar.AnalysisType });
    }
}
