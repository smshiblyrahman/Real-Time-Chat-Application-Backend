using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(m => m.GroupId)
            .HasColumnName("group_id")
            .IsRequired();

        builder.Property(m => m.SenderId)
            .HasColumnName("sender_id")
            .IsRequired();

        builder.Property(m => m.Content)
            .HasColumnName("content")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(m => m.Type)
            .HasColumnName("type")
            .HasConversion<int>()
            .HasDefaultValue(MessageType.Text);

        builder.Property(m => m.ReplyToMessageId)
            .HasColumnName("reply_to_message_id");

        builder.Property(m => m.IsEdited)
            .HasColumnName("is_edited")
            .HasDefaultValue(false);

        builder.Property(m => m.EditedAt)
            .HasColumnName("edited_at");

        builder.Property(m => m.IsPinned)
            .HasColumnName("is_pinned")
            .HasDefaultValue(false);

        builder.Property(m => m.PinnedAt)
            .HasColumnName("pinned_at");

        builder.Property(m => m.PinnedBy)
            .HasColumnName("pinned_by");

        builder.Property(m => m.SystemMessageType)
            .HasColumnName("system_message_type")
            .HasMaxLength(50);

        builder.Property(m => m.SystemMessageData)
            .HasColumnName("system_message_data")
            .HasColumnType("jsonb");

        builder.Property(m => m.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        builder.Property(m => m.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(m => m.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false);

        builder.Property(m => m.DeletedAt)
            .HasColumnName("deleted_at");

        // Relationships
        builder.HasOne(m => m.Group)
            .WithMany(g => g.Messages)
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
            .WithMany(u => u.SentMessages)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.ReplyToMessage)
            .WithMany(m => m.Replies)
            .HasForeignKey(m => m.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // Indexes
        builder.HasIndex(m => m.GroupId);
        builder.HasIndex(m => m.SenderId);
        builder.HasIndex(m => m.CreatedAt);
        builder.HasIndex(m => new { m.GroupId, m.CreatedAt });
        builder.HasIndex(m => new { m.GroupId, m.IsPinned });
    }
}
