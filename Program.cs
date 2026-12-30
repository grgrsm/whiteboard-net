using WhiteBoardMVP.Hubs;
using WhiteBoardMVP.Services;
using Microsoft.EntityFrameworkCore;
using WhiteBoardMVP.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<UserService>();
// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<BoardService>();
builder.Services.AddScoped<ElementService>();
builder.Services.AddSignalR(options => options.MaximumReceiveMessageSize = 256 * 1024);
builder.Services.AddScoped<ActionService>();
builder.Services.AddScoped<HistoryService>();
var app = builder.Build();

// applies new migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Board}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapHub<BoardHub>("/boardHub");

app.Run();
