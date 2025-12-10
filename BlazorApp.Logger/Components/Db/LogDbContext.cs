
using BlazorApp.Logger.Client.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace BlazorApp.Logger.Components.Db
{
    public class LogDbContext : DbContext
    {
        public LogDbContext(DbContextOptions<LogDbContext> options) : base(options) { }

        public DbSet<LogEntity> Logs => Set<LogEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var dictionaryConverter = new ValueConverter<Dictionary<string, string>?, string?>(
                v => v == null ? null : JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrEmpty(v)
                     ? new Dictionary<string, string>()
                     : JsonSerializer.Deserialize<Dictionary<string, string>>(v, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            );

            modelBuilder.Entity<LogEntity>()
                .Property(e => e.Tags)
                .HasConversion(dictionaryConverter)
                .HasColumnType("TEXT"); // SQLite JSON TEXT kolonu
        }
    }
}
