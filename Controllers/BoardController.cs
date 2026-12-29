using Microsoft.AspNetCore.Mvc;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Controllers;

public class BoardController : Controller
{
    private readonly UserService _users;
    private readonly BoardService _boards;

    public BoardController(UserService users, BoardService boards)
    {
        _users = users;
        _boards = boards;
    }

    public async Task<IActionResult> Index()
    {
        var user = _users.GetUser(HttpContext);
        if (user == null)
            return RedirectToAction("Login", "User");

        ViewData["UserName"] = user.Name;
        return View(await _boards.GetAllAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? name)
    {
        if (_users.GetUser(HttpContext) == null)
            return RedirectToAction("Login", "User");

        name = name?.Trim();
        if (!string.IsNullOrEmpty(name) && name.Length <= 50)
            await _boards.CreateAsync(name);

        return RedirectToAction("Index");
    }
    public async Task<IActionResult> Draw(Guid id)
    {
        if (_users.GetUser(HttpContext) == null)
            return RedirectToAction("Login", "User");

        var board = await _boards.GetByIdAsync(id);
        if (board == null)
            return NotFound();

        return View(board);
    }
}
