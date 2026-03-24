using EContract_blockChain_demo.Models;
using Microsoft.EntityFrameworkCore;

namespace EContract_blockChain_demo.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ContractRecord> ContractRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContractRecord>().HasKey(e => e.ContractId);
        base.OnModelCreating(modelBuilder);
    }
}
