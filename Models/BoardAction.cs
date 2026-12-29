namespace WhiteBoardMVP.Models;

public class BoardAction
{
    public Guid Id { get; set; }
    public Guid ElementId { get; set; }
    public Element Element { get; set; } = null!;
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public Guid? PreviousStateId { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
    public bool IsUndone { get; set; }
    public bool RedoCleared { get; set; }
    public DateTime? UndoneAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
