using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using QuailFarm.Models;

namespace QuailFarm.Data
{

    public class FarmDbContext : DbContext
    {
        public DbSet<FarmRecordEntity> FarmRecords => Set<FarmRecordEntity>();

        private readonly string _dbPath;

        public FarmDbContext()
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "quail_farm.db");
        }

        public FarmDbContext(string dbPath)
        {
            _dbPath = dbPath;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<FarmRecordEntity>()
                .Property(e => e.EggCollectionTime)
                .HasConversion(
                    v => v.ToString(@"hh\:mm\:ss"),
                    v => TimeSpan.Parse(v));
        }

        public void EnsureDatabaseCreated()
        {
            Database.EnsureCreated();
        }
    }
}
