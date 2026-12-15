using FlixFind.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlixFind.Data.Configurations;

public sealed class UserServiceConfiguration : IEntityTypeConfiguration<UserService>
{
    public void Configure(EntityTypeBuilder<UserService> b)
    {
        b.ToTable("user_service", UserConfiguration.Schema);

        b.HasKey(x => new { x.UserId, x.ServiceId }).HasName("pk_user_service");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ServiceId).HasColumnName("service_id");

        b.HasOne<User>().WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_user_service_user")
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<StreamingService>().WithMany()
            .HasForeignKey(x => x.ServiceId)
            .HasConstraintName("fk_user_service_service")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.ServiceId).HasDatabaseName("ix_user_service_service");   // alert fan-out
    }
}
