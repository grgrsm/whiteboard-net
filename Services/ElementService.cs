using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
using WhiteBoardMVP.Hubs;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Services;

public class ElementService
{
    private readonly AppDbContext _db;

    public ElementService(AppDbContext db) => _db = db;

    public async Task<List<Line>> GetLinesAsync(Guid boardId)
    {
        var elements = await _db.Elements
            .Where(e => e.BoardId == boardId)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();

        return elements.Select(e => JsonSerializer.Deserialize<Line>(e.Data)!).ToList();
    }

    public async Task AddLineAsync(Guid boardId, Line line, string userId)
    {
        _db.Elements.Add(new Element
        {
            Id = line.Id,
            BoardId = boardId,
            Data = JsonSerializer.Serialize(line),
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
