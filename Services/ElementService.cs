using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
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

    public async Task<List<Shape>> GetShapesAsync(Guid boardId)
    {
        var elements = await _db.Elements
            .Where(e => e.BoardId == boardId && !e.IsDeleted)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();

        return elements.Select(e => JsonSerializer.Deserialize<Shape>(e.Data)!).ToList();
    }

    public async Task AddAsync(Guid boardId, Shape shape, string userId)
    {
        var element = new Element
        {
            Id = shape.Id,
            BoardId = boardId,
            Data = JsonSerializer.Serialize(shape),
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        _db.Elements.Add(element);
        await _actions.RecordAsync(element, userId, "Add " + Name(shape), null, element.Data);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> MoveAsync(Guid boardId, Guid id, double x, double y, string userId)
    {
        var element = await FindAsync(boardId, id);
        if (element == null) return false;

        var before = element.Data;
        var shape = JsonSerializer.Deserialize<Shape>(before)!;
        element.Data = JsonSerializer.Serialize(shape with { X = x, Y = y });

        await _actions.RecordAsync(element, userId, "Move " + Name(shape), before, element.Data);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid boardId, Guid id, string userId)
    {
        var element = await FindAsync(boardId, id);
        if (element == null) return false;

        var shape = JsonSerializer.Deserialize<Shape>(element.Data)!;
        element.IsDeleted = true;

        await _actions.RecordAsync(element, userId, "Delete " + Name(shape), element.Data, null);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<Shape?> GetShapeAsync(Guid boardId, Guid id)
    {
        var element = await FindAsync(boardId, id);
        return element == null ? null : JsonSerializer.Deserialize<Shape>(element.Data);
    }

    private Task<Element?> FindAsync(Guid boardId, Guid id) =>
        _db.Elements.FirstOrDefaultAsync(e => e.Id == id && e.BoardId == boardId && !e.IsDeleted);

    // lines saved in the previous step have no type
    private static string Name(Shape shape) => shape.Type switch
    {
        "rectangle" or "circle" or "text" => shape.Type,
        _ => "line"
    };
}
