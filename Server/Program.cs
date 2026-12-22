using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5094");
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddDbContext<MarketDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<PasswordHasher<User>>();
builder.Services.AddAuthentication("Bearer").AddBearerToken("Bearer");
builder.Services.AddAuthorization(o => o.AddPolicy("Admin", p => p.RequireRole("Admin")));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<MarketDb>().Initialize(app.Configuration["AdminPassword"]);

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => "GG.MOW API");
app.MapPost("/register", (Credentials data, MarketDb db, PasswordHasher<User> hasher) =>
{
    if (string.IsNullOrWhiteSpace(data.Login) || data.Login.Length > 100 || string.IsNullOrWhiteSpace(data.Password)
        || data.Password.Length < 8 || data.Password != data.Repeat)
        return Results.BadRequest("Проверьте логин и повтор пароля. Пароль от 8 символов.");
    using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
    var user = new User { Login = data.Login.Trim() };
    if (db.Users.Any(x => x.Login == user.Login)) return Results.Conflict("Логин занят.");
    user.Hash = hasher.HashPassword(user, data.Password);
    db.Users.Add(user);
    db.SaveChanges();
    tx.Commit();
    return Results.Ok(user);
});

app.MapPost("/login", (Credentials data, MarketDb db, PasswordHasher<User> hasher) =>
{
    var user = db.Users.SingleOrDefault(x => x.Login == (data.Login ?? "").Trim());
    if (user == null || string.IsNullOrEmpty(data.Password) ||
        hasher.VerifyHashedPassword(user, user.Hash, data.Password) == PasswordVerificationResult.Failed)
        return Results.Unauthorized();
    var claims = new[] {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Role, user.Role)
    };
    return Results.SignIn(new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")),
        authenticationScheme: "Bearer");
});

var customer = app.MapGroup("").RequireAuthorization();
var admin = app.MapGroup("/admin").RequireAuthorization("Admin");
customer.MapGet("/me", (ClaimsPrincipal user, MarketDb db) => db.Users.Find(user.Id()));
Catalog.Map(app, customer, admin);
Shopping.Map(customer);
Orders.Map(customer, admin);
Console.WriteLine("GG.MOW API   http://127.0.0.1:5094");
app.Run();

record Credentials(string Login, string Password, string? Repeat);
static class IdentityHelper
{
    public static int Id(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
