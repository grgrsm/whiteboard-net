using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using WhiteBoardMVP.Models;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Hubs;

public record Line(Guid Id, double[] Points, string Color);

public class BoardHub : Hub
{
    // changes are processed one at a time
    private static readonly SemaphoreSlim Gate = new(1);

    private readonly ElementService _elements;
    private readonly ActionService _actions;
    private readonly UserService _users;

    public BoardHub(ElementService elements, ActionService actions, UserService users)
    {
        _elements = elements;
        _actions = actions;
        _users = users;
    }

    private string UserId =>
        _users.GetUser(Context.GetHttpContext()!)?.Id
        ?? throw new HubException("Please enter your nickname again");

    public async Task<List<Line>> JoinBoard(Guid boardId)
    {
        // join first, so no new line is missed while loading
        await Groups.AddToGroupAsync(Context.ConnectionId, boardId.ToString());
        return await _elements.GetLinesAsync(boardId);
    }

    public async Task DrawLine(Guid boardId, Line line)
    {
        await Gate.WaitAsync();
        try
        {
            await _elements.AddLineAsync(boardId, line, UserId);
            await Clients.OthersInGroup(boardId.ToString()).SendAsync("LineDrawn", line);
        }
        finally { Gate.Release(); }
    }

    public Task Undo(Guid boardId) => Change(boardId, () => _actions.UndoAsync(boardId, UserId));

    public Task Redo(Guid boardId) => Change(boardId, () => _actions.RedoAsync(boardId, UserId));

    public Task<UndoInfo> GetUndoInfo(Guid boardId) => _actions.GetInfoAsync(boardId, UserId);

    private async Task Change(Guid boardId, Func<Task<Element?>> change)
    {
        await Gate.WaitAsync();
        try
        {
            var element = await change();
            if (element == null) return;

            var line = element.IsDeleted ? null : JsonSerializer.Deserialize<Line>(element.Data);
            await Clients.Group(boardId.ToString()).SendAsync("ElementChanged", element.Id, line);
        }
        finally { Gate.Release(); }
    }
}
