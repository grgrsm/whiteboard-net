using Microsoft.AspNetCore.Mvc;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Controllers;

public class BoardController : Controller
{
    private readonly UserService _users;

    public BoardController(UserService users) => _users = users;

    public IActionResult Index()
    {
        var user = _users.GetUser(HttpContext);
        if (user == null)
            return RedirectToAction("Login", "User");

        return Content($"Hello, {user.Name}!");
    }
}