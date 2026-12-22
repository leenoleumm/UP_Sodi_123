using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

record ProductData(string Name, string Description, int Price, int CategoryId,
    string Photo, int Stock, int Pack, bool Active);
record Label(string Name);
record Opinion(string Text, int Stars);

static class Catalog
{
    public static void Map(WebApplication app, RouteGroupBuilder customer, RouteGroupBuilder admin)
    {
        app.MapGet("/categories", (MarketDb db) => db.Categories.OrderBy(c => c.Name).ToList());
        app.MapGet("/points", (MarketDb db) => db.Points.Where(p => p.Active).ToList());
        app.MapGet("/products", Products);
        app.MapGet("/products/{id}/reviews", (int id, MarketDb db) =>
            db.Reviews.Where(r => r.ProductId == id)
                .Select(r => new { r.Id, r.User.Login, r.Stars, r.Text }).ToList());
        customer.MapPut("/products/{id}/review", ReviewProduct);
        admin.MapDelete("/reviews/{id}", (int id, MarketDb db) =>
        {
            var review = db.Reviews.Find(id);
            if (review == null) return Results.NotFound();
            db.Reviews.Remove(review);
            db.SaveChanges();
            return Results.Ok();
        });
        admin.MapPut("/products/{id}", SaveProduct);
        admin.MapPut("/categories/{id}", SaveCategory);
        admin.MapPut("/points/{id}", SavePoint);
        admin.MapDelete("/points/{id}", (int id, MarketDb db) =>
        {
            var point = db.Points.Find(id);
            if (point == null) return Results.NotFound();
            point.Active = false;
            db.SaveChanges();
            return Results.Ok();
        });
    }

    static IResult Products(MarketDb db, string? search, int? category, int? min, int? max)
    {
        if (min < 0 || max < 0 || min > max) return Results.BadRequest("Проверьте диапазон цен.");
        var query = db.Products.AsQueryable();
        if (category != null) query = query.Where(p => p.CategoryId == category);
        if (min != null) query = query.Where(p => p.Price >= min);
        if (max != null) query = query.Where(p => p.Price <= max);
        var list = query.OrderBy(p => p.Id).Select(p => new
        {
            p.Id, p.Name, p.Description, p.Photo, p.Price, p.Stock, p.Active, p.Pack,
            p.CategoryId, Category = p.Category.Name,
            Rating = db.Reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Stars)
        }).ToList();
        if (!string.IsNullOrWhiteSpace(search))
            list = list.Where(p => p.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        return Results.Ok(list);
    }

    static IResult ReviewProduct(int id, Opinion data, ClaimsPrincipal user, MarketDb db)
    {
        if (data.Stars < 1 || data.Stars > 5 || string.IsNullOrWhiteSpace(data.Text))
            return Results.BadRequest("Нужен отзыв и оценка от 1 до 5.");
        if (db.Products.Find(id) == null) return Results.NotFound();
        int uid = user.Id();
        var row = db.Reviews.SingleOrDefault(r => r.ProductId == id && r.UserId == uid);
        if (row == null)
        {
            row = new Review { UserId = uid, ProductId = id };
            db.Reviews.Add(row);
        }
        row.Text = data.Text.Trim();
        row.Stars = data.Stars;
        db.SaveChanges();
        return Results.Ok(new { row.Id });
    }

    static IResult SaveProduct(int id, ProductData data, MarketDb db)
    {
        if (string.IsNullOrWhiteSpace(data.Name) || string.IsNullOrWhiteSpace(data.Description)
            || data.Price <= 0 || data.Stock < 0 || data.Pack < 1 || db.Categories.Find(data.CategoryId) == null
            || string.IsNullOrWhiteSpace(data.Photo) || data.Photo.IndexOfAny(new[] {'/', '\\', ':'}) >= 0
            || !new[] { ".jpg", ".jpeg", ".png" }.Contains(Path.GetExtension(data.Photo).ToLowerInvariant()))
            return Results.BadRequest("Проверьте данные товара.");
        var p = id == 0 ? new Product() : db.Products.Find(id);
        if (p == null) return Results.NotFound();
        p.Name = data.Name.Trim();
        p.Description = data.Description.Trim();
        p.Price = data.Price;
        p.CategoryId = data.CategoryId;
        p.Photo = data.Photo;
        p.Stock = data.Stock;
        p.Pack = data.Pack;
        p.Active = data.Active;
        if (id == 0) db.Products.Add(p);
        db.SaveChanges();
        return Results.Ok(new { p.Id });
    }

    static IResult SaveCategory(int id, Label data, MarketDb db)
    {
        if (string.IsNullOrWhiteSpace(data.Name)) return Results.BadRequest("Введите название.");
        var category = id == 0 ? new Category() : db.Categories.Find(id);
        if (category == null) return Results.NotFound();
        category.Name = data.Name.Trim();
        if (id == 0) db.Categories.Add(category);
        db.SaveChanges();
        return Results.Ok(new { category.Id });
    }

    static IResult SavePoint(int id, Label data, MarketDb db)
    {
        if (string.IsNullOrWhiteSpace(data.Name)) return Results.BadRequest("Введите адрес.");
        // Старую запись сохраняем для истории уже выданных заказов.
        if (id != 0)
        {
            var old = db.Points.Find(id);
            if (old == null) return Results.NotFound();
            old.Active = false;
        }
        var point = new Point { Address = data.Name.Trim() };
        db.Points.Add(point);
        db.SaveChanges();
        return Results.Ok(new { point.Id });
    }
}
