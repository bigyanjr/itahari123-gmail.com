using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UsersApp.Models;

namespace UsersApp.Data
{
    public class AppDbContext : IdentityDbContext<Users>
    {
        public AppDbContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<MoodEntry> MoodEntries { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<UserTheme> UserThemes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure many-to-many relationship between JournalEntry and Tag
            modelBuilder.Entity<JournalEntry>()
                .HasMany(e => e.Tags)
                .WithMany(t => t.JournalEntries)
                .UsingEntity<Dictionary<string, object>>(
                    "JournalEntryTag",
                    j => j.HasOne<Tag>().WithMany().HasForeignKey("TagId"),
                    j => j.HasOne<JournalEntry>().WithMany().HasForeignKey("JournalEntryId"),
                    j => j.ToTable("JournalEntryTags"));
        }
    }
}
