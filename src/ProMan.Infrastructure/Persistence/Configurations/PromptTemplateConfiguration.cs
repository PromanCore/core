using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class PromptTemplateConfiguration : IEntityTypeConfiguration<PromptTemplate>
{
    public void Configure(EntityTypeBuilder<PromptTemplate> builder)
    {
        builder.ToTable("PromptTemplates");

        builder.HasKey(pt => pt.Id);

        builder.Property(pt => pt.TemplateName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(pt => pt.TemplateType)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(pt => pt.TemplateContent)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(pt => pt.Version).IsRequired();

        builder.Property(pt => pt.IsActive)
            .HasDefaultValue(true);

        builder.Property(pt => pt.CreatedAt).HasColumnType("datetime2");
        builder.Property(pt => pt.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(pt => new { pt.TemplateType, pt.Version }).IsUnique();
    }
}
