using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class MessageAttachmentConfiguration : IEntityTypeConfiguration<MessageAttachment>
{
    public void Configure(EntityTypeBuilder<MessageAttachment> builder)
    {
        builder.ToTable("message_attachments");

        builder.HasKey(ma => ma.Id);

        builder.Property(ma => ma.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(ma => ma.MessageId)
            .HasColumnName("message_id");

        builder.Property(ma => ma.DirectMessageId)
            .HasColumnName("direct_message_id");

        builder.Property(ma => ma.FileName)
            .HasColumnName("file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(ma => ma.FileUrl)
            .HasColumnName("file_url")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(ma => ma.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(100);

        builder.Property(ma => ma.FileSize)
            .HasColumnName("file_size");

        builder.Property(ma => ma.Width)
            .HasColumnName("width");

        builder.Property(ma => ma.Height)
            .HasColumnName("height");

        builder.Property(ma => ma.Duration)
            .HasColumnName("duration");

        builder.Property(ma => ma.ThumbnailUrl)
            .HasColumnName("thumbnail_url")
            .HasMaxLength(500);

        builder.Property(ma => ma.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Relationships
        builder.HasOne(ma => ma.Message)
            .WithMany(m => m.Attachments)
            .HasForeignKey(ma => ma.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ma => ma.DirectMessage)
            .WithMany(dm => dm.Attachments)
            .HasForeignKey(ma => ma.DirectMessageId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(ma => ma.MessageId);
        builder.HasIndex(ma => ma.DirectMessageId);
    }
}
