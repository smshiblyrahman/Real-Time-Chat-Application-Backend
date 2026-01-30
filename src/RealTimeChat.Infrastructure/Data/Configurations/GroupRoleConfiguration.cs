using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class GroupRoleConfiguration : IEntityTypeConfiguration<GroupRole>
{
    public void Configure(EntityTypeBuilder<GroupRole> builder)
    {
        builder.ToTable("group_roles");

        builder.HasKey(gr => gr.Id);

        builder.Property(gr => gr.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(gr => gr.GroupId)
            .HasColumnName("group_id")
            .IsRequired();

        builder.Property(gr => gr.Name)
            .HasColumnName("name")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(gr => gr.Color)
            .HasColumnName("color")
            .HasMaxLength(10);

        builder.Property(gr => gr.Position)
            .HasColumnName("position");

        builder.Property(gr => gr.CanSendMessages)
            .HasColumnName("can_send_messages")
            .HasDefaultValue(true);

        builder.Property(gr => gr.CanDeleteMessages)
            .HasColumnName("can_delete_messages")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CanPinMessages)
            .HasColumnName("can_pin_messages")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CanKickMembers)
            .HasColumnName("can_kick_members")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CanBanMembers)
            .HasColumnName("can_ban_members")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CanInviteMembers)
            .HasColumnName("can_invite_members")
            .HasDefaultValue(true);

        builder.Property(gr => gr.CanManageRoles)
            .HasColumnName("can_manage_roles")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CanManageGroup)
            .HasColumnName("can_manage_group")
            .HasDefaultValue(false);

        builder.Property(gr => gr.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Unique constraint for role name within group
        builder.HasIndex(gr => new { gr.GroupId, gr.Name })
            .IsUnique();

        // Relationships
        builder.HasOne(gr => gr.Group)
            .WithMany(g => g.Roles)
            .HasForeignKey(gr => gr.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
