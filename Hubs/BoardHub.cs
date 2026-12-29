using Microsoft.AspNetCore.SignalR;

namespace WhiteBoardMVP.Hubs;

public record Line(double[] Points, string Color);

public class BoardHub : Hub
{
    public Task JoinBoard(string boardId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, boardId);

    public Task DrawLine(string boardId, Line line) =>
        Clients.OthersInGroup(boardId).SendAsync("LineDrawn", line);
}
