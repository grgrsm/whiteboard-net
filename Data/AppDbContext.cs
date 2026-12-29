using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Board> Boards => Set<Board>();
}
