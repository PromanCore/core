using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens");

        builder.HasKey(prt => prt.Id);

        builder.Property(prt => prt.TokenHash)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(prt => prt.UserId).IsRequired();

        builder.Property(prt => prt.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(prt => prt.IsUsed)
            .HasDefaultValue(false);

        builder.Property(prt => prt.CreatedAt).HasColumnType("datetime2");
        builder.Property(prt => prt.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(prt => prt.UserId);
        builder.HasIndex(prt => prt.TokenHash);
    }
}
