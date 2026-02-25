using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class FailedLoginAttemptConfiguration : IEntityTypeConfiguration<FailedLoginAttempt>
{
    public void Configure(EntityTypeBuilder<FailedLoginAttempt> builder)
    {
        builder.ToTable("FailedLoginAttempts");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.UserId).IsRequired();

        builder.Property(f => f.AttemptedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(f => f.IpAddress)
            .HasMaxLength(45);

        builder.Property(f => f.CreatedAt).HasColumnType("datetime2");
        builder.Property(f => f.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(f => new { f.UserId, f.AttemptedAt });
    }
}
