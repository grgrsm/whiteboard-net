namespace WhiteBoardMVP.Models;

public class HistoryItem
{
    public long Id { get; set; }
    public Guid BoardId { get; set; }
    public string Message { get; set; } = "";
}
