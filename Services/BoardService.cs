using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Services;

public class BoardService
{
    private readonly AppDbContext _db;

    public BoardService(AppDbContext db) => _db = db;

    public Task<List<Board>> GetAllAsync() =>
        _db.Boards.OrderByDescending(b => b.CreatedAt).ToListAsync();

    public async Task CreateAsync(string name)
    {
        _db.Boards.Add(new Board { Name = name, CreatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }

    public Task<Board?> GetByIdAsync(Guid id) =>
        _db.Boards.FirstOrDefaultAsync(b => b.Id == id);

    public async Task SaveThumbnailAsync(Guid id, string? image)
    {
        var board = await GetByIdAsync(id);
        if (board == null) return;

        board.Thumbnail = image;
        await _db.SaveChangesAsync();
    }
}
