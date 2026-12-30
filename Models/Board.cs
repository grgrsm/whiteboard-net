using System.ComponentModel.DataAnnotations;

namespace WhiteBoardMVP.Models;

public class Board
{
    public Guid Id { get; set; }

    [MaxLength(50)]
    public string Name { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    // small JPEG preview for the board list (data URL)
    public string? Thumbnail { get; set; }
}
