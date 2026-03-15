using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("Skills");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.MemberId).IsRequired();

        builder.Property(s => s.SkillName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.ProficiencyLevel)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(s => s.CreatedAt).HasColumnType("datetime2");
        builder.Property(s => s.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(s => new { s.MemberId, s.SkillName }).IsUnique();
    }
}
