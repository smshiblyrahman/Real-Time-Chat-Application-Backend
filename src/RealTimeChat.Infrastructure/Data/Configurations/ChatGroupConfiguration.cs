using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class ChatGroupConfiguration : IEntityTypeConfiguration<ChatGroup>
{
    public void Configure(EntityTypeBuilder<ChatGroup> builder)
    {
        builder.ToTable("chat_groups");

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(g => g.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(g => g.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(g => g.AvatarUrl)
            .HasColumnName("avatar_url")
            .HasMaxLength(500);

        builder.Property(g => g.Type)
            .HasColumnName("type")
            .HasConversion<int>()
            .HasDefaultValue(GroupType.Public);

        builder.Property(g => g.OwnerId)
            .HasColumnName("owner_id")
            .IsRequired();

        builder.Property(g => g.MaxMembers)
            .HasColumnName("max_members")
            .HasDefaultValue(1000);

        builder.Property(g => g.IsArchived)
            .HasColumnName("is_archived")
            .HasDefaultValue(false);

        builder.Property(g => g.ArchivedAt)
            .HasColumnName("archived_at");

        builder.Property(g => g.InviteCode)
            .HasColumnName("invite_code")
            .HasMaxLength(50);

        builder.HasIndex(g => g.InviteCode)
            .IsUnique()
            .HasFilter("invite_code IS NOT NULL");

        builder.Property(g => g.InviteCodeExpiresAt)
            .HasColumnName("invite_code_expires_at");

        builder.Property(g => g.AllowMemberInvites)
            .HasColumnName("allow_member_invites")
            .HasDefaultValue(true);

        builder.Property(g => g.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        builder.Property(g => g.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(g => g.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false);

        // Relationships
        builder.HasOne(g => g.Owner)
            .WithMany()
            .HasForeignKey(g => g.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(g => g.Name);
        builder.HasIndex(g => g.Type);
        builder.HasIndex(g => g.OwnerId);
    }
}
