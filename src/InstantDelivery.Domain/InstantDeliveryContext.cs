using InstantDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Domain
{
    /// <summary>
    /// Kontekst danych
    /// </summary>
    public class InstantDeliveryContext : DbContext
    {
        /// <summary>
        /// Konstruktor kontekstu bazy danych.
        /// </summary>
        public InstantDeliveryContext(DbContextOptions<InstantDeliveryContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Tabela pracowników.
        /// </summary>
        public DbSet<Employee> Employees { get; set; }

        /// <summary>
        /// Tabela klientów
        /// </summary>
        public DbSet<Customer> Customers { get; set; }

        /// <summary>
        /// Tabela pojazdów.
        /// </summary>
        public DbSet<Vehicle> Vehicles { get; set; }

        /// <summary>
        /// Tabela przesyłek.
        /// </summary>
        public DbSet<Package> Packages { get; set; }

        /// <summary>
        /// Tabela modeli pojazdów.
        /// </summary>
        public DbSet<VehicleModel> VehicleModels { get; set; }

        /// <summary>
        /// Tabela zdarzeń związanych z paczkami
        /// </summary>
        public DbSet<PackageEvent> PackageEvents { get; set; }

        /// <summary>
        /// Tabela użytkowników (AspNetUsers).
        /// </summary>
        public DbSet<User> Users { get; set; }

        /// <summary>
        /// Tabela ról (AspNetRoles).
        /// </summary>
        public DbSet<AccountRole> Roles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 老库的表、列、外键、删除行为都以冻结的数据库为准，见 DomainCheck。
            // 没有开 lazy loading：要带出的关系都在查询里用 Include 写明。

            modelBuilder.Entity<Employee>(e =>
            {
                e.ComplexProperty(x => x.PlaceOfResidence).IsRequired();
                e.Property(x => x.DateOfBirth).HasColumnType("datetime");
                e.Property(x => x.HireDate).HasColumnType("datetime");
                e.Property(x => x.Salary).HasPrecision(18, 2);
                e.HasOne(x => x.Vehicle).WithMany().HasForeignKey("Vehicle_Id").OnDelete(DeleteBehavior.SetNull);
                e.HasOne(x => x.User).WithMany().HasForeignKey("User_Id").OnDelete(DeleteBehavior.ClientSetNull);
                e.Property<string>("User_Id").HasMaxLength(128);
                e.HasMany(x => x.Packages).WithOne().HasForeignKey("Employee_Id").OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Customer>(c =>
            {
                c.ComplexProperty(x => x.PlaceOfResidence).IsRequired();
                c.Property(x => x.DateOfBirth).HasColumnType("datetime");
                c.HasOne(x => x.User).WithMany().HasForeignKey("User_Id").OnDelete(DeleteBehavior.ClientSetNull);
                c.Property<string>("User_Id").HasMaxLength(128);
                c.HasMany(x => x.Packages).WithOne().HasForeignKey("Customer_Id").OnDelete(DeleteBehavior.ClientSetNull);
            });

            modelBuilder.Entity<Package>(p =>
            {
                p.ComplexProperty(x => x.ShippingAddress).IsRequired();
                p.Property(x => x.Weight).HasPrecision(18, 2);
                p.Property(x => x.Cost).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Vehicle>(v =>
            {
                v.HasOne(x => x.VehicleModel).WithMany().HasForeignKey("VehicleModel_Id").OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<PackageEvent>(h =>
            {
                h.ToTable("PackageHistory");
                h.Property(x => x.Date).HasColumnType("datetime");
                h.HasOne(x => x.Package).WithMany().HasForeignKey("Package_Id").OnDelete(DeleteBehavior.SetNull);
                h.HasOne(x => x.Employee).WithMany().HasForeignKey("Employee_Id").OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<User>(u =>
            {
                u.ToTable("AspNetUsers");
                u.HasKey(x => x.Id);
                u.Property(x => x.Id).HasMaxLength(128);
                u.Property(x => x.UserName).HasMaxLength(256).IsRequired();
                u.HasIndex(x => x.UserName).IsUnique().HasDatabaseName("UserNameIndex");
                u.Property(x => x.Email).HasMaxLength(256);
                u.Property(x => x.LockoutEndDateUtc).HasColumnType("datetime");
                u.HasMany(x => x.Roles).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                u.HasMany(x => x.Claims).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                u.HasMany(x => x.Logins).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AccountRole>(r =>
            {
                r.ToTable("AspNetRoles");
                r.HasKey(x => x.Id);
                r.Property(x => x.Id).HasMaxLength(128);
                r.Property(x => x.Name).HasMaxLength(256).IsRequired();
                r.HasIndex(x => x.Name).IsUnique().HasDatabaseName("RoleNameIndex");
            });

            modelBuilder.Entity<AccountUserRole>(r =>
            {
                r.ToTable("AspNetUserRoles");
                r.HasKey(x => new { x.UserId, x.RoleId });
                r.Property(x => x.UserId).HasMaxLength(128).IsRequired();
                r.Property(x => x.RoleId).HasMaxLength(128).IsRequired();
                r.HasOne<AccountRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AccountUserClaim>(c =>
            {
                c.ToTable("AspNetUserClaims");
                c.Property(x => x.UserId).HasMaxLength(128).IsRequired();
            });

            modelBuilder.Entity<AccountUserLogin>(l =>
            {
                l.ToTable("AspNetUserLogins");
                l.HasKey(x => new { x.LoginProvider, x.ProviderKey, x.UserId });
                l.Property(x => x.LoginProvider).HasMaxLength(128).IsRequired();
                l.Property(x => x.ProviderKey).HasMaxLength(128).IsRequired();
                l.Property(x => x.UserId).HasMaxLength(128).IsRequired();
            });
        }
    }
}
