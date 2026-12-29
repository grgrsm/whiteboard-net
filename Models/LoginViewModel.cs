using System.ComponentModel.DataAnnotations;

namespace WhiteBoardMVP.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Your nickname")]
    [StringLength(30, ErrorMessage = "Maximum characters: 30")]
    public string UserName { get; set; } = "";
}