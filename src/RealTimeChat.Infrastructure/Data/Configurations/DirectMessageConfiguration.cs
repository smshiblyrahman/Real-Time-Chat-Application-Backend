using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class DirectMessageConfiguration : IEntityTypeConfiguration<DirectMessage>
{
    public void Configure(EntityTypeBuilder<DirectMessage> builder)
    {
        builder.ToTable("direct_messages");

        builder.HasKey(dm => dm.Id);

        builder.Property(dm => dm.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(dm => dm.SenderId)
            .HasColumnName("sender_id")
            .IsRequired();

        builder.Property(dm => dm.ReceiverId)
            .HasColumnName("receiver_id")
            .IsRequired();

        builder.Property(dm => dm.Content)
            .HasColumnName("content")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(dm => dm.Type)
            .HasColumnName("type")
            .HasConversion<int>()
            .HasDefaultValue(MessageType.Text);

        builder.Property(dm => dm.ReplyToMessageId)
            .HasColumnName("reply_to_message_id");

        builder.Property(dm => dm.IsEdited)
            .HasColumnName("is_edited")
            .HasDefaultValue(false);

        builder.Property(dm => dm.EditedAt)
            .HasColumnName("edited_at");

        builder.Property(dm => dm.IsReadByReceiver)
            .HasColumnName("is_read_by_receiver")
            .HasDefaultValue(false);

        builder.Property(dm => dm.ReadAt)
            .HasColumnName("read_at");

        builder.Property(dm => dm.ConversationId)
            .HasColumnName("conversation_id")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(dm => dm.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        builder.Property(dm => dm.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(dm => dm.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false);

        // Relationships
        builder.HasOne(dm => dm.Sender)
            .WithMany(u => u.SentDirectMessages)
            .HasForeignKey(dm => dm.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dm => dm.Receiver)
            .WithMany(u => u.ReceivedDirectMessages)
            .HasForeignKey(dm => dm.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(dm => dm.ReplyToMessage)
            .WithMany(dm => dm.Replies)
            .HasForeignKey(dm => dm.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // Indexes
        builder.HasIndex(dm => dm.ConversationId);
        builder.HasIndex(dm => new { dm.ConversationId, dm.CreatedAt });
        builder.HasIndex(dm => dm.SenderId);
        builder.HasIndex(dm => dm.ReceiverId);
        builder.HasIndex(dm => new { dm.ReceiverId, dm.IsReadByReceiver });
    }
}
