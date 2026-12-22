using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;

[Index(nameof(Login), IsUnique = true)]
public class User
{
    public int Id { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string Login { get; set; } = "";
    [JsonIgnore] public string Hash { get; set; } = "";
    public string Role { get; set; } = "Customer";
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Product
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Photo { get; set; } = "";
    public int Price { get; set; }
    public int Pack { get; set; }
    public int Stock { get; set; }
    public bool Active { get; set; }
}

public class Point
{
    public int Id { get; set; }
    public string Address { get; set; } = "";
    public bool Active { get; set; } = true;
}

[PrimaryKey(nameof(UserId), nameof(ProductId))]
public class CartRow
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
}

[PrimaryKey(nameof(UserId), nameof(ProductId))]
public class Favorite
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}

[Index(nameof(UserId), nameof(ProductId), IsUnique = true)]
public class Review
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Text { get; set; } = "";
    public int Stars { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Оформлен";
    public int? PointId { get; set; }
    public Point? Point { get; set; }
    public string? Address { get; set; }
    public long Total { get; set; }
    public List<OrderLine> Lines { get; set; } = new();
}

[PrimaryKey(nameof(OrderId), nameof(ProductId))]
public class OrderLine
{
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Title { get; set; } = "";
    public int Price { get; set; }
    public int Quantity { get; set; }
}

public class MarketDb(DbContextOptions<MarketDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Point> Points => Set<Point>();
    public DbSet<CartRow> Cart => Set<CartRow>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> Lines => Set<OrderLine>();

    public void Initialize(string? password)
    {
        Database.EnsureCreated();
        if (Users.Any()) return;
        if (string.IsNullOrWhiteSpace(password))
        {
            password = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(10));
            Console.WriteLine("Первый запуск. Сохраните пароль admin: " + password);
        }
        if (password.Length < 8) throw new Exception("AdminPassword должен содержать минимум 8 символов.");
        var admin = new User { Login = "admin", Role = "Admin" };
        admin.Hash = new PasswordHasher<User>().HashPassword(admin, password);
        Users.Add(admin);

        var home = new Category { Name = "Для дома" };
        var tech = new Category { Name = "Техника" };
        var style = new Category { Name = "Аксессуары" };
        var study = new Category { Name = "Книги и творчество" };
        AddItem(home, "Кофе в зёрнах", 600, "coffee", "Средняя обжарка, 250 г");
        AddItem(tech, "Наушники Beat", 1990, "headphones", "Беспроводные, до 20 часов музыки");
        AddItem(style, "Часы Mono", 1250, "watch", "Белый ремешок и стальной корпус");
        AddItem(study, "Цветные карандаши", 290, "pencil", "Мягкий грифель, деревянный корпус", 12);
        AddItem(tech, "Камера Instant", 4990, "camera", "Моментальная печать цветных снимков");
        AddItem(home, "Суккулент", 350, "plant", "Живое растение в керамическом кашпо");
        AddItem(style, "Очки Sun", 850, "glasses", "Солнцезащитные очки в тонкой оправе");
        AddItem(study, "Milk and Honey", 550, "book", "Сборник стихов на английском языке");
        Points.AddRange(new Point { Address = "Москва, ул. Тверская, 8" },
                        new Point { Address = "Москва, ул. Арбат, 14" });
        SaveChanges();
    }

    void AddItem(Category category, string name, int price, string photo, string text, int pack = 1)
    {
        Products.Add(new Product { Category = category, Name = name, Price = price,
            Description = text, Photo = photo + ".jpg", Pack = pack, Stock = 12, Active = true });
    }
}
