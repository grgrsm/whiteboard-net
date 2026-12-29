using Microsoft.AspNetCore.Mvc;
using WhiteBoardMVP.Models;
using WhiteBoardMVP.Services;

namespace WhiteBoardMVP.Controllers
{
    public class UserController : Controller
    {
        private readonly UserService _users;

        public UserController(UserService users) => _users = users;

        [HttpGet]
        public IActionResult Login() => View(new LoginViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _users.SignIn(HttpContext, model.UserName);
            return RedirectToAction("Index", "Board");
        }
    }
}
