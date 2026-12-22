using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

record Checkout(int? ProductId, int? PointId, string? Address, long ExpectedTotal);

static class Orders
{
    static readonly string[] States = { "Оформлен", "В обработке", "Передан в доставку",
        "Готов к выдаче", "Получен", "Отменён" };

    public static void Map(RouteGroupBuilder customer, RouteGroupBuilder admin)
    {
        customer.MapPost("/orders", Create);
        customer.MapGet("/orders", (MarketDb db, ClaimsPrincipal user, bool? oldest) =>
            History(db, user.Id(), oldest == true));
        admin.MapGet("/all-orders", (MarketDb db) => History(db, null, false));
        admin.MapGet("/states", () => States);
        admin.MapPut("/orders/{id}", ChangeStatus);
    }

    static IResult Create(Checkout data, ClaimsPrincipal user, MarketDb db)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        int uid = user.Id();
        var order = new Order { UserId = uid };
        List<CartRow> rows;
        if (data.ProductId is int id)
        {
            var product = db.Products.Find(id);
            if (product == null) return Results.NotFound();
            rows = new() { new CartRow { Product = product, Quantity = 1 } };
        }
        else
        {
            rows = db.Cart.Include(x => x.Product).Where(x => x.UserId == uid).ToList();
            if (rows.Count == 0) return Results.BadRequest("Корзина пуста.");
            db.Cart.RemoveRange(rows);
        }

        foreach (var row in rows)
        {
            var p = row.Product;
            if (!p.Active || p.Stock < row.Quantity)
                return Results.Conflict("Недоступен товар: " + p.Name);
            p.Stock -= row.Quantity;
            order.Total += (long)p.Price * row.Quantity;
            order.Lines.Add(new OrderLine
            {
                ProductId = p.Id, Price = p.Price, Quantity = row.Quantity, Title = p.Name
            });
        }
        if (order.Total != data.ExpectedTotal)
            return Results.Conflict("Сумма изменилась. Откройте заказ заново.");

        if (data.PointId != null)
        {
            if (!string.IsNullOrWhiteSpace(data.Address) ||
                !db.Points.Any(p => p.Active && p.Id == data.PointId))
                return Results.BadRequest("Выберите действующий ПВЗ.");
            order.PointId = data.PointId;
        }
        else
        {
            if (order.Total <= 600 || string.IsNullOrWhiteSpace(data.Address))
                return Results.BadRequest("Для доставки нужен адрес и сумма больше 600 ₽.");
            order.Address = data.Address.Trim();
        }
        db.Orders.Add(order);
        db.SaveChanges();
        tx.Commit();
        return Results.Ok(new { order.Id, order.Total });
    }

    static IResult History(MarketDb db, int? uid, bool oldest)
    {
        var query = db.Orders.AsQueryable();
        if (uid != null) query = query.Where(o => o.UserId == uid);
        var sorted = oldest ? query.OrderBy(o => o.Created) : query.OrderByDescending(o => o.Created);
        return Results.Ok(sorted.Select(o => new
        {
            o.Id, o.User.Login, o.Created, o.Status, o.Total,
            Destination = o.PointId == null ? "Доставка: " + o.Address : "ПВЗ: " + o.Point!.Address,
            Lines = o.Lines.Select(l => new { l.Title, l.Price, l.Quantity })
        }).ToList());
    }

    static IResult ChangeStatus(int id, Label data, MarketDb db)
    {
        if (!States.Contains(data.Name)) return Results.BadRequest("Неизвестный статус.");
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var order = db.Orders.Include(o => o.Lines).ThenInclude(l => l.Product)
            .SingleOrDefault(o => o.Id == id);
        if (order == null) return Results.NotFound();
        if (order.Status == "Отменён" || order.Status == "Получен")
            return Results.Conflict("Заказ уже закрыт.");
        if (data.Name == "Отменён")
            foreach (var line in order.Lines) line.Product.Stock += line.Quantity;
        order.Status = data.Name;
        db.SaveChanges();
        tx.Commit();
        return Results.Ok();
    }
}
