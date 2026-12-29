namespace WhiteBoardMVP.Models;

public class Element
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board? Board { get; set; }
    public string Data { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? StateId { get; set; }
}
