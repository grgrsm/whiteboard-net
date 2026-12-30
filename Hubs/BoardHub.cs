using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using WhiteBoardMVP.Models;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Hubs;

public class BoardHub : Hub
{
    // changes are processed one at a time
    private static readonly SemaphoreSlim Gate = new(1);

    private readonly ElementService _elements;
    private readonly ActionService _actions;
    private readonly UserService _users;
    private readonly BoardService _boards;
    private readonly HistoryService _history;

    public BoardHub(ElementService elements, ActionService actions, UserService users, BoardService boards, HistoryService history)
    {
        _elements = elements;
        _actions = actions;
        _users = users;
        _boards = boards;
        _history = history;
    }

    private string UserId =>
        _users.GetUser(Context.GetHttpContext()!)?.Id
        ?? throw new HubException("Please enter your nickname again");

    public async Task<List<Shape>> JoinBoard(Guid boardId)
    {
        // join first, so no change is missed while loading
        await Groups.AddToGroupAsync(Context.ConnectionId, boardId.ToString());
        return await _elements.GetShapesAsync(boardId);
    }

    public Task<List<string>> GetHistory(Guid boardId) => _history.GetAsync(boardId);

    // saves a line like "Anna: Add circle" and shows it to everyone
    private async Task LogAsync(Guid boardId, string? title)
    {
        var name = _users.GetUser(Context.GetHttpContext()!)!.Name;
        var message = $"{name}: {title}";
        await _history.AddAsync(boardId, message);
        await Clients.Group(boardId.ToString()).SendAsync("HistoryAdded", message);
    }

    // title of the last change this user made
    private async Task<string?> LastTitleAsync(Guid boardId) =>
        (await _actions.GetInfoAsync(boardId, UserId)).Undo;

    public Task AddShape(Guid boardId, Shape shape) => Locked(async () =>
    {
        await _elements.AddAsync(boardId, shape, UserId);
        await SendAsync(boardId, shape.Id, shape);
        await LogAsync(boardId, await LastTitleAsync(boardId));
    });

    public Task MoveShape(Guid boardId, Guid id, double x, double y) => Locked(async () =>
    {
        if (!await _elements.MoveAsync(boardId, id, x, y, UserId)) return;

        await SendAsync(boardId, id, await _elements.GetShapeAsync(boardId, id));
        await LogAsync(boardId, await LastTitleAsync(boardId));
    });

    public Task DeleteShape(Guid boardId, Guid id) => Locked(async () =>
    {
        if (!await _elements.DeleteAsync(boardId, id, UserId)) return;

        await SendAsync(boardId, id, null);
        await LogAsync(boardId, await LastTitleAsync(boardId));
    });

    public Task Undo(Guid boardId) => Change(boardId, "Undo",
        () => _actions.UndoAsync(boardId, UserId));

    public Task Redo(Guid boardId) => Change(boardId, "Redo",
        () => _actions.RedoAsync(boardId, UserId));

    public Task<UndoInfo> GetUndoInfo(Guid boardId) => _actions.GetInfoAsync(boardId, UserId);

    // image is null when the board is empty
    public Task SaveThumbnail(Guid boardId, string? image)
    {
        if (image != null && (!image.StartsWith("data:image/jpeg;base64,") || image.Length > 100_000))
            throw new HubException("Bad image");

        return Locked(() => _boards.SaveThumbnailAsync(boardId, image));
    }

    private Task Change(Guid boardId, string word, Func<Task<Element?>> change) => Locked(async () =>
    {
        // read the title before the change is applied
        var info = await _actions.GetInfoAsync(boardId, UserId);
        var title = word == "Undo" ? info.Undo : info.Redo;

        var element = await change();
        if (element == null) return;

        var shape = element.IsDeleted ? null : JsonSerializer.Deserialize<Shape>(element.Data);
        await SendAsync(boardId, element.Id, shape);
        await LogAsync(boardId, $"{word}: {title}");
    });

    private Task SendAsync(Guid boardId, Guid id, Shape? shape) =>
        Clients.Group(boardId.ToString()).SendAsync("ElementChanged", id, shape);

    private static async Task Locked(Func<Task> work)
    {
        await Gate.WaitAsync();
        try { await work(); }
        finally { Gate.Release(); }
    }
}
