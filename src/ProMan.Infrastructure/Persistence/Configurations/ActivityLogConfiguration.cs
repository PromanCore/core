using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");

        builder.HasKey(al => al.Id);

        builder.Property(al => al.ProjectId).IsRequired();

        builder.Property(al => al.ActivityType)
            .IsRequired()
            .HasMaxLength(50)
            .HasConversion<string>();

        builder.Property(al => al.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(al => al.Metadata)
            .HasColumnType("nvarchar(max)");

        builder.Property(al => al.PerformedBy).IsRequired();

        builder.Property(al => al.Timestamp)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(al => al.CreatedAt).HasColumnType("datetime2");
        builder.Property(al => al.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(al => new { al.ProjectId, al.Timestamp })
            .IsDescending(false, true);

        builder.HasOne(al => al.PerformedByUser)
            .WithMany()
            .HasForeignKey(al => al.PerformedBy)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
