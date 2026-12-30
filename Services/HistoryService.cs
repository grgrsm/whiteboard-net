using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Services;

public class HistoryService
{
    private readonly AppDbContext _db;

    public HistoryService(AppDbContext db) => _db = db;

    public async Task AddAsync(Guid boardId, string message)
    {
        _db.History.Add(new HistoryItem { BoardId = boardId, Message = message });
        await _db.SaveChangesAsync();
    }

    // the last 100 messages, oldest first
    public async Task<List<string>> GetAsync(Guid boardId)
    {
        var messages = await _db.History
            .Where(h => h.BoardId == boardId)
            .OrderByDescending(h => h.Id)
            .Take(100)
            .Select(h => h.Message)
            .ToListAsync();

        messages.Reverse();
        return messages;
    }
}
