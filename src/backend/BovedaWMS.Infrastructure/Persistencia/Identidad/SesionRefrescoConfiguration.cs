using BovedaWMS.Domain.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Identidad;

public class SesionRefrescoConfiguration : IEntityTypeConfiguration<SesionRefresco>
{
    public void Configure(EntityTypeBuilder<SesionRefresco> builder)
    {
        builder.ToTable("sesiones_refresco");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.TokenHash).IsUnique();
        builder.HasIndex(s => s.UsuarioId);
        builder.Property(s => s.TokenHash).HasMaxLength(128).IsRequired();

        builder.HasOne(s => s.Usuario)
            .WithMany()
            .HasForeignKey(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.ReemplazadoPor)
            .WithMany()
            .HasForeignKey(s => s.ReemplazadoPorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
