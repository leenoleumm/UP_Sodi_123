using System;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace UP_Sodi_123
{
    public partial class MainWindow
    {
        async Task Add(int id, bool move)
        {
            await Api("cart/" + id, "PUT", new { quantity = 1, add = true, move });
            Info.Text = "Добавлено в корзину";
        }

        async Task Cart()
        {
            Start("Корзина");
            var list = await Api("cart");
            if (!list.HasValues) { Text(Page, "Корзина пока пуста."); return; }
            long total = 0;
            bool ready = true;
            foreach (var p in list)
            {
                int count = (int)p["quantity"];
                long sum = count * (long)p["price"];
                total += sum;
                ready &= Available(p) && count <= (int)p["stock"];
                var box = Card(Page);
                Text(box, p["name"] + "   ·   " + Stock(p), 18);
                var row = Row(box);
                Text(row, $"{p["price"]} ₽ × {count} = {sum} ₽     ");
                string path = "cart/" + p["id"];
                Btn(row, "−", () => SetCount(path, count - 1)).IsEnabled = count > 1;
                Btn(row, "+", () => SetCount(path, count + 1)).IsEnabled = count < (int)p["stock"] && Available(p);
                Btn(row, "Удалить", () => SetCount(path, 0));
            }
            Text(Page, "Итого: " + total + " ₽", 23);
            if (!ready) Text(Page, "Уменьшите количество или удалите недоступные товары.");
            Btn(Page, "Оформить всю корзину", () => Checkout(null, total), true).IsEnabled = ready;
        }

        async Task SetCount(string path, int quantity)
        {
            await Api(path, "PUT", new { quantity });
            await Cart();
        }

        async Task Checkout(int? productId, long total)
        {
            Start("Оформление заказа");
            var points = await Api("points");
            var box = Card(Page, 580);
            Text(box, "К оплате: " + total + " ₽", 22);
            var method = Choices(box, "Способ получения", 400);
            method.Items.Add("Самовывоз");
            if (total > 600) method.Items.Add("Доставка по адресу");
            else Text(box, "Доставка доступна при сумме больше 600 ₽.");
            var pickup = new StackPanel();
            var delivery = new StackPanel();
            box.Children.Add(pickup);
            box.Children.Add(delivery);
            var point = Choices(pickup, "Пункт выдачи", 530);
            foreach (var item in points) point.Items.Add((string)item["address"]);
            if (points.HasValues) point.SelectedIndex = 0;
            else Text(pickup, "Сейчас нет доступных ПВЗ.");
            var address = Field(delivery, "Адрес доставки");
            method.SelectionChanged += (s, e) =>
            {
                pickup.Visibility = method.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
                delivery.Visibility = method.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
            };
            method.SelectedIndex = 0;
            Btn(box, "Подтвердить заказ", async () =>
            {
                bool ship = method.SelectedIndex == 1;
                if (!ship && point.SelectedIndex < 0) throw new Exception("Выберите пункт выдачи.");
                var result = await Api("orders", "POST", new
                {
                    productId, expectedTotal = total,
                    pointId = ship ? (int?)null : (int)points[point.SelectedIndex]["id"],
                    address = ship ? address.Text : null
                });
                await History();
                Info.Text = "Оформлен заказ №" + result["id"];
            }, true);
        }

        async Task History(bool all = false, bool oldest = false)
        {
            Start(all ? "Все заказы" : "Мои заказы");
            var list = await Api(all ? "admin/all-orders" : "orders?oldest=" + oldest);
            if (!all) Btn(Page, oldest ? "Сначала новые" : "Сначала старые", () => History(false, !oldest));
            if (!list.HasValues) Text(Page, "Заказов пока нет.");
            foreach (var o in list)
            {
                var box = Card(Page);
                var date = ((DateTime)o["created"]).ToLocalTime();
                Text(box, $"№{o["id"]}   ·   {date:g}   ·   {o["status"]}   ·   {o["total"]} ₽", 19);
                Text(box, (all ? o["login"] + "   ·   " : "") + o["destination"]);
                Btn(box, "Состав заказа", () => OrderDetails(o, all, oldest));
            }
        }

        async Task OrderDetails(JToken order, bool all, bool oldest)
        {
            Start("Заказ №" + order["id"]);
            Text(Page, order["status"] + "   ·   " + order["destination"]);
            var box = Card(Page);
            foreach (var line in order["lines"])
                Text(box, $"{line["title"]}   ·   {line["price"]} ₽ × {line["quantity"]} = {(long)line["price"] * (int)line["quantity"]} ₽");
            Text(box, "Итого: " + order["total"] + " ₽", 21);
            if (all)
            {
                var states = Choices(box, "Статус заказа", 320);
                foreach (var state in await Api("admin/states")) states.Items.Add((string)state);
                states.SelectedItem = (string)order["status"];
                Btn(box, "Сохранить статус", async () =>
                {
                    await Api("admin/orders/" + order["id"], "PUT", new { name = states.SelectedItem });
                    await History(true);
                }, true);
            }
            Btn(Page, "К списку заказов", () => History(all, oldest));
        }
    }
}
