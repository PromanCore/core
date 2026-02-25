using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(rt => rt.Id);

        builder.Property(rt => rt.TokenValue)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(rt => rt.UserId).IsRequired();

        builder.Property(rt => rt.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(rt => rt.IsRevoked)
            .HasDefaultValue(false);

        builder.Property(rt => rt.RevokedAt)
            .HasColumnType("datetime2");

        builder.Property(rt => rt.CreatedAt).HasColumnType("datetime2");
        builder.Property(rt => rt.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(rt => rt.UserId);
        builder.HasIndex(rt => rt.TokenValue);
    }
}
