using EMS.Models;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions; // Assurez-vous d'avoir ce using pour MySqlServerVersion
using System;

namespace EMS.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // 1. Convention C#: Nommer le DbSet au pluriel.
        public DbSet<Employee> Employees { get; set; } = default!;
        public DbSet<Activity> Activities { get; set; } = default!; // Renommé 'Activities' pour la convention
        public DbSet<Project> Projects { get; set; } = default!;

        // 2. Correction cruciale: Forcer le mapping de la table au singulier 'Activity'
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Correction pour s'assurer que le modèle Activity est mappé à la table 'Activity' (au singulier).
            modelBuilder.Entity<Activity>().ToTable("Activity");

            // Optionnel : Forcer le nom de la table Employee pour être sûr
            modelBuilder.Entity<Employee>().ToTable("Employees");
            modelBuilder.Entity<Project>().ToTable("Project");

            base.OnModelCreating(modelBuilder);
        }

        // Optionnel : configuration par défaut pour EF CLI
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseMySql(
                    "server=localhost;database=emsdb;user=root;password=root",
                    new MySqlServerVersion(new Version(8, 0, 36))
                );
            }
        }
    }
}