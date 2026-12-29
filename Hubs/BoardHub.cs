using Microsoft.AspNetCore.SignalR;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Hubs;

public record Line(Guid Id, double[] Points, string Color);

public class BoardHub : Hub
{
    private readonly ElementService _elements;
    private readonly UserService _users;

    public BoardHub(ElementService elements, UserService users)
    {
        _elements = elements;
        _users = users;
    }

    public async Task<List<Line>> JoinBoard(Guid boardId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, boardId.ToString());
        return await _elements.GetLinesAsync(boardId);
    }

    public async Task DrawLine(Guid boardId, Line line)
    {
        var user = _users.GetUser(Context.GetHttpContext()!);
        if (user == null)
            throw new HubException("Please enter your nickname again");

        await _elements.AddLineAsync(boardId, line, user.Id);
        await Clients.OthersInGroup(boardId.ToString()).SendAsync("LineDrawn", line);
    }
}
