using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class UserBlockConfiguration : IEntityTypeConfiguration<UserBlock>
{
    public void Configure(EntityTypeBuilder<UserBlock> builder)
    {
        builder.ToTable("user_blocks");

        builder.HasKey(ub => ub.Id);

        builder.Property(ub => ub.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(ub => ub.BlockerId)
            .HasColumnName("blocker_id")
            .IsRequired();

        builder.Property(ub => ub.BlockedUserId)
            .HasColumnName("blocked_user_id")
            .IsRequired();

        builder.Property(ub => ub.Reason)
            .HasColumnName("reason")
            .HasMaxLength(500);

        builder.Property(ub => ub.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Unique constraint
        builder.HasIndex(ub => new { ub.BlockerId, ub.BlockedUserId })
            .IsUnique();

        // Relationships
        builder.HasOne(ub => ub.Blocker)
            .WithMany(u => u.BlockedUsers)
            .HasForeignKey(ub => ub.BlockerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ub => ub.BlockedUser)
            .WithMany(u => u.BlockedByUsers)
            .HasForeignKey(ub => ub.BlockedUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
