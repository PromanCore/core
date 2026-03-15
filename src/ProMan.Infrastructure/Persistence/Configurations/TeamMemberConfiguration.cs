using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("TeamMembers");

        builder.HasKey(tm => tm.Id);

        builder.Property(tm => tm.ProjectId).IsRequired();

        builder.Property(tm => tm.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(tm => tm.Role)
            .HasMaxLength(100);

        builder.Property(tm => tm.ExperienceLevel)
            .HasMaxLength(20)
            .HasConversion<string?>();

        builder.Property(tm => tm.CreatedAt).HasColumnType("datetime2");
        builder.Property(tm => tm.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(tm => tm.ProjectId);

        builder.HasMany(tm => tm.Skills)
            .WithOne(s => s.Member)
            .HasForeignKey(s => s.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(tm => tm.FollowUpNotes)
            .WithOne(fn => fn.Member)
            .HasForeignKey(fn => fn.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(tm => tm.AnalysisResults)
            .WithOne(ar => ar.Member)
            .HasForeignKey(ar => ar.MemberId)
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasMany(tm => tm.Reports)
            .WithOne(r => r.Member)
            .HasForeignKey(r => r.MemberId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
