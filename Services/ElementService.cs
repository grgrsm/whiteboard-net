using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
using WhiteBoardMVP.Hubs;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Services;

public class ElementService
{
    private readonly AppDbContext _db;

    private readonly ActionService _actions;

    public ElementService(AppDbContext db, ActionService actions)
    {
        _db = db;
        _actions = actions;
    }
    public async Task<List<Line>> GetLinesAsync(Guid boardId)
    {
        var elements = await _db.Elements
            .Where(e => e.BoardId == boardId && !e.IsDeleted)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();

        return elements.Select(e => JsonSerializer.Deserialize<Line>(e.Data)!).ToList();
    }

    public async Task AddLineAsync(Guid boardId, Line line, string userId)
    {
        var element = new Element
        {
            Id = line.Id,
            BoardId = boardId,
            Data = JsonSerializer.Serialize(line),
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        _db.Elements.Add(element);
        await _actions.RecordAsync(element, userId, "Add line", null, element.Data);
        await _db.SaveChangesAsync();
    }
}
