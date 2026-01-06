using Microsoft.EntityFrameworkCore;

namespace AirflowDashboard.Api.Data;

/// <summary>
/// Database context for the Airflow Dashboard application.
/// </summary>
public class ApplicationDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the ApplicationDbContext.
    /// </summary>
    /// <param name="options">The options to be used by the DbContext.</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets or sets the processed data records.
    /// </summary>
    public DbSet<ProcessedDataRecord> ProcessedDataRecords { get; set; }

    /// <summary>
    /// Configures the model relationships and constraints.
    /// </summary>
    /// <param name="modelBuilder">The model builder instance.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProcessedDataRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.ProcessedAt).IsRequired();
            entity.Property(e => e.ExcelFileName).HasMaxLength(255);
        });
    }
}

