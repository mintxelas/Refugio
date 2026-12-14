using Microsoft.EntityFrameworkCore;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Infrastructure.Data;

public class ShelterDbContext(DbContextOptions<ShelterDbContext> options) : DbContext(options)
{
    public DbSet<Dog> Dogs => Set<Dog>();
    public DbSet<DogPhoto> DogPhotos => Set<DogPhoto>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<Adoption> Adoptions => Set<Adoption>();
    public DbSet<ShelterTask> Tasks => Set<ShelterTask>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpensePhoto> ExpensePhotos => Set<ExpensePhoto>();
    public DbSet<Volunteer> Volunteers => Set<Volunteer>();
    public DbSet<ShelterEvent> Events => Set<ShelterEvent>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<ShelterSettings> Settings => Set<ShelterSettings>();

    private readonly HashSet<object> _hardDeletes = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Removes <paramref name="entity"/> for real on the next save. Only this entity (and what it
    /// cascades to) skips the SoftDeleteInterceptor; other removals in the same save stay soft.
    /// </summary>
    public void HardDelete(object entity)
    {
        _hardDeletes.Add(entity);
        Remove(entity);
    }

    internal bool IsMarkedForHardDelete(object entity) => _hardDeletes.Contains(entity);

    internal void ClearHardDeletes() => _hardDeletes.Clear();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.AddInterceptors(new SoftDeleteInterceptor());

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Dog>().Property(d => d.WeightKg).HasColumnType("decimal(5,2)");
        mb.Entity<Donation>().Property(d => d.Amount).HasColumnType("decimal(10,2)");
        mb.Entity<Expense>().Property(e => e.Amount).HasColumnType("decimal(10,2)");
        mb.Entity<Goal>().Property(g => g.TargetAmount).HasColumnType("decimal(10,2)");
        mb.Entity<Goal>().Property(g => g.CurrentAmount).HasColumnType("decimal(10,2)");
        mb.Entity<Dog>().Property(d => d.Status).HasConversion<string>();
        mb.Entity<Adoption>().Property(a => a.Type).HasConversion<string>();
        mb.Entity<Adoption>().Property(a => a.Status).HasConversion<string>();
        mb.Entity<Adoption>().Property(a => a.PreAdoptionFeePaymentMethod).HasConversion<string>();
        mb.Entity<Adoption>().Property(a => a.AdoptionFeePaymentMethod).HasConversion<string>();
        mb.Entity<Donation>().Property(d => d.Category).HasConversion<string>();
        mb.Entity<Expense>().Property(e => e.Category).HasConversion<string>();
        mb.Entity<Volunteer>().Property(v => v.Status).HasConversion<string>();
        mb.Entity<Volunteer>().HasIndex(v => v.Email).IsUnique();
        mb.Entity<ShelterTask>().HasOne(t => t.AssignedVolunteer).WithMany().HasForeignKey(t => t.AssignedVolunteerId).OnDelete(DeleteBehavior.SetNull);
        mb.Entity<DogPhoto>().HasOne(p => p.Dog).WithMany(d => d.Photos).HasForeignKey(p => p.DogId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<ExpensePhoto>().HasOne(p => p.Expense).WithMany(e => e.Photos).HasForeignKey(p => p.ExpenseId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Expense>().OwnsMany(e => e.TaxLines, tax =>
        {
            tax.ToTable("ExpenseTaxLines");
            tax.WithOwner().HasForeignKey("ExpenseId");
            tax.Property<int>("Id");
            tax.HasKey("Id");
            tax.Property(t => t.IvaRate).HasConversion(p => p.Value, v => new Percentage(v)).HasColumnType("decimal(5,2)");
            tax.Property(t => t.TaxBase).HasConversion(m => m.Value, v => new Money(v)).HasColumnType("decimal(10,2)");
            tax.Property(t => t.IvaAmount).HasConversion(m => m.Value, v => new Money(v)).HasColumnType("decimal(10,2)");
        });

        // Soft-delete global query filters
        mb.Entity<Dog>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<DogPhoto>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<MedicalRecord>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Medication>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Adoption>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Donation>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Expense>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<ExpensePhoto>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Volunteer>().HasQueryFilter(e => e.DeletedAt == null);
        mb.Entity<Goal>().HasQueryFilter(e => e.DeletedAt == null);
    }
}
