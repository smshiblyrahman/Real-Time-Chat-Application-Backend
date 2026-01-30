using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class MessageReadConfiguration : IEntityTypeConfiguration<MessageRead>
{
    public void Configure(EntityTypeBuilder<MessageRead> builder)
    {
        builder.ToTable("message_reads");

        builder.HasKey(mr => mr.Id);

        builder.Property(mr => mr.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(mr => mr.MessageId)
            .HasColumnName("message_id")
            .IsRequired();

        builder.Property(mr => mr.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(mr => mr.ReadAt)
            .HasColumnName("read_at")
            .HasDefaultValueSql("now()");

        builder.Property(mr => mr.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Unique constraint - one read per user per message
        builder.HasIndex(mr => new { mr.MessageId, mr.UserId })
            .IsUnique();

        // Relationships
        builder.HasOne(mr => mr.Message)
            .WithMany(m => m.ReadReceipts)
            .HasForeignKey(mr => mr.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(mr => mr.User)
            .WithMany()
            .HasForeignKey(mr => mr.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
