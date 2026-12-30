using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Element> Elements => Set<Element>();
    public DbSet<BoardAction> Actions => Set<BoardAction>();
    public DbSet<HistoryItem> History => Set<HistoryItem>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Element>().Property(e => e.Data).HasColumnType("jsonb");
    }
}
