<<<<<<< HEAD
﻿using Darna.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
=======
using Darna.Models;
>>>>>>> feature/properties-search
using Microsoft.EntityFrameworkCore;

namespace Darna.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Report> Reports { get; set; }
        public DbSet<Property> Properties { get; set; }   // créé par la Personne 2
        // Les autres DbSet (Reservations, Payments...) seront ajoutés par les autres membres

        // ----- Personne 5 : avis, messagerie, notifications -----
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);   // OBLIGATOIRE avec Identity

            // Un message a 2 liens vers la table des utilisateurs (expéditeur + destinataire).
            // SQL Server refuse 2 suppressions en cascade vers la même table : on met Restrict.
            builder.Entity<Message>()
                .HasOne(m => m.Sender).WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Receiver).WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // Si un utilisateur est supprimé, ses avis et notifications le sont aussi
            builder.Entity<Review>()
                .HasOne(r => r.Author).WithMany()
                .HasForeignKey(r => r.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Review>()
                .HasOne(r => r.Property).WithMany()
                .HasForeignKey(r => r.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Notification>()
                .HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<Property> Properties => Set<Property>();
        public DbSet<Contract> Contracts => Set<Contract>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Owner> Owners => Set<Owner>();
        public DbSet<PropertyType> PropertyTypes => Set<PropertyType>();
        public DbSet<Feature> Features => Set<Feature>();
        public DbSet<PropertyImage> PropertyImages => Set<PropertyImage>();
        public DbSet<Favorite> Favorites => Set<Favorite>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Montants en dinars : 3 chiffres après la virgule
            modelBuilder.Entity<Contract>().Property(c => c.MonthlyRent).HasPrecision(10, 3);
            modelBuilder.Entity<Contract>().Property(c => c.DepositAmount).HasPrecision(10, 3);
            modelBuilder.Entity<Payment>().Property(p => p.Amount).HasPrecision(10, 3);
            modelBuilder.Entity<Property>().Property(p => p.MonthlyRent).HasPrecision(10, 3);

            // Restrict : on ne supprime jamais des paiements par accident
            modelBuilder.Entity<Contract>().HasOne(c => c.Tenant).WithMany()
                .HasForeignKey(c => c.TenantId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Contract>().HasOne(c => c.Property).WithMany()
                .HasForeignKey(c => c.PropertyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Payment>().HasOne(p => p.Contract).WithMany()
                .HasForeignKey(p => p.ContractId).OnDelete(DeleteBehavior.Restrict);

            // ---------- Logements ----------
            modelBuilder.Entity<Property>().HasOne(p => p.Owner).WithMany()
                .HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Property>().HasOne(p => p.PropertyType).WithMany()
                .HasForeignKey(p => p.PropertyTypeId).OnDelete(DeleteBehavior.Restrict);

            // Un logement a plusieurs caractéristiques (table de liaison PropertyFeatures)
            modelBuilder.Entity<Property>().HasMany(p => p.Features).WithMany()
                .UsingEntity(j => j.ToTable("PropertyFeatures"));

            // Les images disparaissent avec leur logement
            modelBuilder.Entity<PropertyImage>().HasOne(i => i.Property).WithMany(p => p.Images)
                .HasForeignKey(i => i.PropertyId).OnDelete(DeleteBehavior.Cascade);

            // Favoris : un locataire ne peut pas mettre deux fois le même logement
            modelBuilder.Entity<Favorite>().HasOne(f => f.Tenant).WithMany()
                .HasForeignKey(f => f.TenantId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Favorite>().HasOne(f => f.Property).WithMany()
                .HasForeignKey(f => f.PropertyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Favorite>().HasIndex(f => new { f.TenantId, f.PropertyId }).IsUnique();

            // Types de biens et caractéristiques proposés par défaut
            modelBuilder.Entity<PropertyType>().HasData(
                new PropertyType { Id = 1, Name = "Appartement" },
                new PropertyType { Id = 2, Name = "Maison" },
                new PropertyType { Id = 3, Name = "Studio" },
                new PropertyType { Id = 4, Name = "Villa" },
                new PropertyType { Id = 5, Name = "Chambre" },
                new PropertyType { Id = 6, Name = "Local commercial" });

            modelBuilder.Entity<Feature>().HasData(
                new Feature { Id = 1, Name = "Wi-Fi" },
                new Feature { Id = 2, Name = "Climatisation" },
                new Feature { Id = 3, Name = "Chauffage" },
                new Feature { Id = 4, Name = "Balcon" },
                new Feature { Id = 5, Name = "Terrasse" },
                new Feature { Id = 6, Name = "Parking" },
                new Feature { Id = 7, Name = "Ascenseur" },
                new Feature { Id = 8, Name = "Cuisine équipée" },
                new Feature { Id = 9, Name = "Meublé" },
                new Feature { Id = 10, Name = "Jardin" },
                new Feature { Id = 11, Name = "Piscine" });
        }
    }
}
