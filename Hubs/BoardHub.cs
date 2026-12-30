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

    public BoardHub(ElementService elements, ActionService actions, UserService users, BoardService boards)
    {
        _elements = elements;
        _actions = actions;
        _users = users;
        _boards = boards;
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

    public Task AddShape(Guid boardId, Shape shape) => Locked(async () =>
    {
        await _elements.AddAsync(boardId, shape, UserId);
        await SendAsync(boardId, shape.Id, shape);
    });

    public Task MoveShape(Guid boardId, Guid id, double x, double y) => Locked(async () =>
    {
        if (await _elements.MoveAsync(boardId, id, x, y, UserId))
            await SendAsync(boardId, id, await _elements.GetShapeAsync(boardId, id));
    });

    public Task DeleteShape(Guid boardId, Guid id) => Locked(async () =>
    {
        if (await _elements.DeleteAsync(boardId, id, UserId))
            await SendAsync(boardId, id, null);
    });

    public Task Undo(Guid boardId) => Change(boardId, () => _actions.UndoAsync(boardId, UserId));

    public Task Redo(Guid boardId) => Change(boardId, () => _actions.RedoAsync(boardId, UserId));

    public Task<UndoInfo> GetUndoInfo(Guid boardId) => _actions.GetInfoAsync(boardId, UserId);

    // image is null when the board is empty
    public Task SaveThumbnail(Guid boardId, string? image)
    {
        if (image != null && (!image.StartsWith("data:image/jpeg;base64,") || image.Length > 100_000))
            throw new HubException("Bad image");

        return Locked(() => _boards.SaveThumbnailAsync(boardId, image));
    }

    private Task Change(Guid boardId, Func<Task<Element?>> change) => Locked(async () =>
    {
        var element = await change();
        if (element == null) return;

        var shape = element.IsDeleted ? null : JsonSerializer.Deserialize<Shape>(element.Data);
        await SendAsync(boardId, element.Id, shape);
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
