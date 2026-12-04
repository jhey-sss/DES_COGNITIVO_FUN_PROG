using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace DES_COGNITIVO_FUN_PROG.Models;

public partial class GestionEventosContext : DbContext
{
    public GestionEventosContext()
    {
    }

    public GestionEventosContext(DbContextOptions<GestionEventosContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Administrador> Administradors { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<EstadoEvento> EstadoEventos { get; set; }

    public virtual DbSet<Evento> Eventos { get; set; }

    public virtual DbSet<Invitado> Invitados { get; set; }

    public virtual DbSet<Mesa> Mesas { get; set; }

    public virtual DbSet<PlanoMesa> PlanoMesas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Administrador>(entity =>
        {
            entity.HasKey(e => e.IdAdmin);

            entity.ToTable("Administrador");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.ContraseñaHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Correo)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Usuario)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente);

            entity.ToTable("Cliente");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.Correo)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.NumeroIdentidad)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("numero_identidad");
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .IsUnicode(false);
        });

        modelBuilder.Entity<EstadoEvento>(entity =>
        {
            entity.HasKey(e => e.IdEstado);

            entity.ToTable("Estado_Evento");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.EstadoEvento1)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EstadoEvento");
        });

        modelBuilder.Entity<Evento>(entity =>
        {
            entity.HasKey(e => e.IdEvento);

            entity.ToTable("Evento");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.CodigoEvento)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Lugar)
                .HasMaxLength(250)
                .IsUnicode(false);
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Presupuesto).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Eventos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Evento_Cliente");

            entity.HasOne(d => d.IdEstadoNavigation).WithMany(p => p.Eventos)
                .HasForeignKey(d => d.IdEstado)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Evento_Estado");
        });

        modelBuilder.Entity<Invitado>(entity =>
        {
            entity.HasKey(e => e.IdInvitado);

            entity.ToTable("Invitado");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.Correo)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Dni)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("DNI");
            entity.Property(e => e.Nombres)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.NumAcompañantes).HasDefaultValue(0);
            entity.Property(e => e.RestriccionesAlimentarias)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.IdEventoNavigation).WithMany(p => p.Invitados)
                .HasForeignKey(d => d.IdEvento)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Invitado_Evento");

            entity.HasOne(d => d.IdMesaNavigation).WithMany(p => p.Invitados)
                .HasForeignKey(d => d.IdMesa)
                .HasConstraintName("FK_Invitado_Mesa");
        });

        modelBuilder.Entity<Mesa>(entity =>
        {
            entity.HasKey(e => e.IdMesa);

            entity.ToTable("Mesa");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.NombreMesa)
                .HasMaxLength(100)
                .IsUnicode(false);

            entity.HasOne(d => d.IdEventoNavigation).WithMany(p => p.Mesas)
                .HasForeignKey(d => d.IdEvento)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Mesa_Evento");
        });

        modelBuilder.Entity<PlanoMesa>(entity =>
        {
            entity.HasKey(e => e.IdPlanoMesa);

            entity.ToTable("PlanoMesa");

            // una mesa tiene un solo registro de plano
            entity.HasIndex(e => e.IdMesa, "UQ_PlanoMesa_IdMesa").IsUnique();

            entity.Property(e => e.PosX).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.PosY).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.Forma)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.ColorMantelNombre).HasMaxLength(50);
            entity.Property(e => e.ColorMantelHex)
                .HasMaxLength(7)
                .IsUnicode(false);
            entity.Property(e => e.ColorServilletaNombre).HasMaxLength(50);
            entity.Property(e => e.ColorServilletaHex)
                .HasMaxLength(7)
                .IsUnicode(false);
            entity.Property(e => e.FechaActualizacion).HasPrecision(0);

            entity.HasOne(d => d.IdMesaNavigation).WithOne(p => p.PlanoMesa)
                .HasForeignKey<PlanoMesa>(d => d.IdMesa)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PlanoMesa_Mesa");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
