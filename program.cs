using TaskManager.Data;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
// Session setup
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// SQLite database
builder.Services.AddSingleton(new DatabaseHelper("taskmanager.db"));
var app = builder.Build();
app.UseStaticFiles();
app.UseSession();
app.MapControllers();
app.Run();