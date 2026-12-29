using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;
using WhiteBoardMVP.Models;

namespace WhiteBoardMVP.Services;

public record UndoInfo(string? Undo, string? Redo);

public class ActionService
{
    private readonly AppDbContext _db;

    public ActionService(AppDbContext db) => _db = db;

    // remembers a change
    public async Task RecordAsync(Element element, string userId, string title, string? before, string? after)
    {
        var action = new BoardAction
        {
            Id = Guid.NewGuid(),
            Element = element,
            UserId = userId,
            Title = title,
            PreviousStateId = element.StateId,
            Before = before,
            After = after,
            CreatedAt = DateTime.UtcNow
        };
        _db.Actions.Add(action);
        element.StateId = action.Id;

        // a new action clears the redo stack
        var undone = await UserActions(element.BoardId, userId)
            .Where(a => a.IsUndone && !a.RedoCleared)
            .ToListAsync();
        undone.ForEach(a => a.RedoCleared = true);
    }

    // returns the changed element, or null if there is nothing to undo/redo
    public async Task<Element?> UndoAsync(Guid boardId, string userId)
    {
        var action = await FindUndoAsync(boardId, userId);
        if (action == null) return null;

        action.IsUndone = true;
        action.UndoneAt = DateTime.UtcNow;
        return await ApplyAsync(action.Element, action.Before, action.PreviousStateId);
    }

    public async Task<Element?> RedoAsync(Guid boardId, string userId)
    {
        var action = await FindRedoAsync(boardId, userId);
        if (action == null) return null;

        action.IsUndone = false;
        return await ApplyAsync(action.Element, action.After, action.Id);
    }

    public async Task<UndoInfo> GetInfoAsync(Guid boardId, string userId)
    {
        var undo = await FindUndoAsync(boardId, userId);
        var redo = await FindRedoAsync(boardId, userId);
        return new UndoInfo(undo?.Title, redo?.Title);
    }

    private async Task<Element> ApplyAsync(Element element, string? data, Guid? stateId)
    {
        if (data != null) element.Data = data;
        element.IsDeleted = data == null;
        element.StateId = stateId;
        await _db.SaveChangesAsync();
        return element;
    }

    private IQueryable<BoardAction> UserActions(Guid boardId, string userId) =>
        _db.Actions.Include(a => a.Element)
            .Where(a => a.Element.BoardId == boardId && a.UserId == userId);

    private Task<BoardAction?> FindUndoAsync(Guid boardId, string userId) =>
        UserActions(boardId, userId)
            .Where(a => !a.IsUndone && a.Element.StateId == a.Id)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();

    private Task<BoardAction?> FindRedoAsync(Guid boardId, string userId) =>
        UserActions(boardId, userId)
            .Where(a => a.IsUndone && !a.RedoCleared && a.Element.StateId == a.PreviousStateId)
            .OrderByDescending(a => a.UndoneAt)
            .FirstOrDefaultAsync();
}
