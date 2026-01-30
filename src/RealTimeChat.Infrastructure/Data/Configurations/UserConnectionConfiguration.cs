using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealTimeChat.Core.Entities;

namespace RealTimeChat.Infrastructure.Data.Configurations;

public class UserConnectionConfiguration : IEntityTypeConfiguration<UserConnection>
{
    public void Configure(EntityTypeBuilder<UserConnection> builder)
    {
        builder.ToTable("user_connections");

        builder.HasKey(uc => uc.Id);

        builder.Property(uc => uc.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(uc => uc.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(uc => uc.ConnectionId)
            .HasColumnName("connection_id")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(uc => uc.ConnectionId)
            .IsUnique();

        builder.Property(uc => uc.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(100);

        builder.Property(uc => uc.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(50);

        builder.Property(uc => uc.ConnectedAt)
            .HasColumnName("connected_at")
            .HasDefaultValueSql("now()");

        builder.Property(uc => uc.DisconnectedAt)
            .HasColumnName("disconnected_at");

        builder.Property(uc => uc.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.Property(uc => uc.DeviceType)
            .HasColumnName("device_type")
            .HasMaxLength(50);

        builder.Property(uc => uc.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        // Relationships
        builder.HasOne(uc => uc.User)
            .WithMany(u => u.Connections)
            .HasForeignKey(uc => uc.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(uc => uc.UserId);
        builder.HasIndex(uc => new { uc.UserId, uc.IsActive });
    }
}
