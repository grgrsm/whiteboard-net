namespace WhiteBoardMVP.Services;

public record CurrentUser(string Id, string Name);

public class UserService
{
    public CurrentUser? GetUser(HttpContext context)
    {
        var id = context.Request.Cookies["userId"];
        var name = context.Request.Cookies["userName"];

        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name))
            return null;

        return new CurrentUser(id, name);
    }

    public void SignIn(HttpContext context, string name)
    {
        var id = context.Request.Cookies["userId"] ?? Guid.NewGuid().ToString();
        var options = new CookieOptions { HttpOnly = true, IsEssential = true };

        context.Response.Cookies.Append("userId", id, options);
        context.Response.Cookies.Append("userName", name.Trim(), options);
    }
}