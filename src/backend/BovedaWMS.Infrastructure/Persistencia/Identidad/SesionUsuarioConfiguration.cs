using BovedaWMS.Domain.Identidad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BovedaWMS.Infrastructure.Persistencia.Identidad;

public class SesionUsuarioConfiguration : IEntityTypeConfiguration<SesionUsuario>
{
    public void Configure(EntityTypeBuilder<SesionUsuario> builder)
    {
        builder.ToTable("sesiones_usuario");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.UsuarioId);
        builder.HasIndex(s => new { s.UsuarioId, s.RevocadoEn });
        builder.Property(s => s.RevocadoMotivo).HasMaxLength(30);

        builder.HasOne(s => s.Usuario)
            .WithMany()
            .HasForeignKey(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SesionTokenConfiguration : IEntityTypeConfiguration<SesionToken>
{
    public void Configure(EntityTypeBuilder<SesionToken> builder)
    {
        builder.ToTable("sesiones_token");
        builder.HasKey(t => t.Id);
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => new { t.SesionId, t.EmitidoEn });
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();

        builder.HasOne(t => t.Sesion)
            .WithMany(s => s.Tokens)
            .HasForeignKey(t => t.SesionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
