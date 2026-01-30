using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> builder)
    {
        builder.ToTable("group_members");

        builder.HasKey(gm => gm.Id);

        builder.Property(gm => gm.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(gm => gm.GroupId)
            .HasColumnName("group_id")
            .IsRequired();

        builder.Property(gm => gm.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        // Unique constraint for group-user combination
        builder.HasIndex(gm => new { gm.GroupId, gm.UserId })
            .IsUnique();

        builder.Property(gm => gm.Role)
            .HasColumnName("role")
            .HasConversion<int>()
            .HasDefaultValue(MemberRole.Member);

        builder.Property(gm => gm.JoinedAt)
            .HasColumnName("joined_at")
            .HasDefaultValueSql("now()");

        builder.Property(gm => gm.InvitedBy)
            .HasColumnName("invited_by");

        builder.Property(gm => gm.IsMuted)
            .HasColumnName("is_muted")
            .HasDefaultValue(false);

        builder.Property(gm => gm.MutedUntil)
            .HasColumnName("muted_until");

        builder.Property(gm => gm.LastReadAt)
            .HasColumnName("last_read_at");

        builder.Property(gm => gm.LastReadMessageId)
            .HasColumnName("last_read_message_id");

        builder.Property(gm => gm.NotificationsEnabled)
            .HasColumnName("notifications_enabled")
            .HasDefaultValue(true);

        builder.Property(gm => gm.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Relationships
        builder.HasOne(gm => gm.Group)
            .WithMany(g => g.Members)
            .HasForeignKey(gm => gm.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(gm => gm.User)
            .WithMany(u => u.GroupMemberships)
            .HasForeignKey(gm => gm.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(gm => gm.InvitedByUser)
            .WithMany()
            .HasForeignKey(gm => gm.InvitedBy)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(gm => gm.LastReadMessage)
            .WithMany()
            .HasForeignKey(gm => gm.LastReadMessageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
