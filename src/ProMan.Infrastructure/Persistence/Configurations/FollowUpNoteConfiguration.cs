using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProMan.Domain.Entities;

namespace ProMan.Infrastructure.Persistence.Configurations;

public class FollowUpNoteConfiguration : IEntityTypeConfiguration<FollowUpNote>
{
    public void Configure(EntityTypeBuilder<FollowUpNote> builder)
    {
        builder.ToTable("FollowUpNotes");

        builder.HasKey(fn => fn.Id);

        builder.Property(fn => fn.MemberId).IsRequired();

        builder.Property(fn => fn.Title)
            .HasMaxLength(200);

        builder.Property(fn => fn.Content)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(fn => fn.CreatedAt).HasColumnType("datetime2");
        builder.Property(fn => fn.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(fn => fn.MemberId);
    }
}
