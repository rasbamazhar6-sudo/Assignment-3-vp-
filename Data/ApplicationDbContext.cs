using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LeaveManagementSystem.Models;

namespace LeaveManagementSystem.Data
{
    public class ApplicationDbContext: IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options): base(options) { }

        public DbSet<EmployeeModel> Employees { get; set; } = null!;
        public DbSet<LeaveModel> Leaves { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure Employee-Leave relationship
            builder.Entity<LeaveModel>()
                .HasOne(l => l.Employee)
                .WithMany(e => e.Leaves)
                .HasForeignKey(l => l.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure indexes - filter out nulls for unique constraints
            builder.Entity<EmployeeModel>()
                .HasIndex(e => e.Email)
                .IsUnique()
                .HasFilter("[Email] IS NOT NULL");

            builder.Entity<EmployeeModel>()
                .HasIndex(e => e.CNIC)
                .IsUnique()
                .HasFilter("[CNIC] IS NOT NULL");

            // Configure string properties to be non-nullable in database where required
            builder.Entity<EmployeeModel>(entity =>
            {
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.CNIC).IsRequired();
                entity.Property(e => e.Email).IsRequired();
            });

            builder.Entity<LeaveModel>(entity =>
            {
                entity.Property(e => e.LeaveType).IsRequired();
                entity.Property(e => e.Status).IsRequired().HasDefaultValue("Pending");
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETDATE()");
            });
        }
    }
}
