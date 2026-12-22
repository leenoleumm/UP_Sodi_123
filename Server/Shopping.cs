using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

record Amount(int Quantity, bool Add = false, bool Move = false);

static class Shopping
{
    public static void Map(RouteGroupBuilder customer)
    {
        customer.MapGet("/favorites", (ClaimsPrincipal user, MarketDb db) =>
            db.Favorites.Where(f => f.UserId == user.Id()).Select(f => f.ProductId).ToList());
        customer.MapPut("/favorites/{id}", (int id, ClaimsPrincipal user, MarketDb db) =>
        {
            if (db.Products.Find(id) == null) return Results.NotFound();
            if (db.Favorites.Find(user.Id(), id) == null)
                db.Favorites.Add(new Favorite { UserId = user.Id(), ProductId = id });
            db.SaveChanges();
            return Results.Ok();
        });
        customer.MapDelete("/favorites/{id}", (int id, ClaimsPrincipal user, MarketDb db) =>
        {
            var row = db.Favorites.Find(user.Id(), id);
            if (row != null) db.Favorites.Remove(row);
            db.SaveChanges();
            return Results.Ok();
        });
        customer.MapGet("/cart", (ClaimsPrincipal user, MarketDb db) =>
            db.Cart.Where(c => c.UserId == user.Id()).Select(c => new
            {
                c.Product.Id, c.Product.Name, c.Product.Price, c.Quantity,
                c.Product.Stock, c.Product.Active, c.Product.Photo
            }).ToList());
        customer.MapPut("/cart/{id}", UpdateCart);
    }

    static IResult UpdateCart(int id, Amount data, MarketDb db, ClaimsPrincipal user)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var p = db.Products.Find(id);
        if (p == null) return Results.NotFound();
        var row = db.Cart.Find(user.Id(), id);
        long count = (long)data.Quantity + (data.Add ? row?.Quantity ?? 0 : 0);
        if (data.Quantity < 0) return Results.BadRequest("Проверьте количество.");
        if (count == 0)
        {
            if (row != null) db.Cart.Remove(row);
        }
        else
        {
            if (!p.Active || count > p.Stock) return Results.Conflict("Недостаточно товара.");
            if (row == null)
            {
                row = new CartRow { ProductId = id, UserId = user.Id() };
                db.Cart.Add(row);
            }
            row.Quantity = (int)count;
            var favorite = db.Favorites.Find(user.Id(), id);
            if (data.Move && favorite != null) db.Favorites.Remove(favorite);
        }
        db.SaveChanges();
        tx.Commit();
        return Results.Ok();
    }
}
