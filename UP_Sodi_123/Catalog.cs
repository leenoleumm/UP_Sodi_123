using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UP_Sodi_123
{
    public partial class MainWindow
    {
        string search = "", low = "", high = "";
        int category;

        async Task Catalog(bool favorites = false)
        {
            Start(favorites ? "Избранное" : "Каталог");
            string url = "products?";
            if (!favorites)
            {
                var filters = Row(Page);
                var term = Field(filters, "Название", search, 235);
                var groups = Choices(filters, "Категория");
                var ids = new System.Collections.Generic.List<int> { 0 };
                groups.Items.Add("Все категории");
                foreach (var c in await Api("categories"))
                {
                    groups.Items.Add((string)c["name"]);
                    ids.Add((int)c["id"]);
                }
                groups.SelectedIndex = Math.Max(0, ids.IndexOf(category));
                var min = Field(filters, "От, ₽", low, 108);
                var max = Field(filters, "До, ₽", high, 108);
                var buttons = Row(Page);
                Btn(buttons, "Найти", async () =>
                {
                    if ((min.Text != "" && !int.TryParse(min.Text, out _)) ||
                        (max.Text != "" && !int.TryParse(max.Text, out _)))
                        throw new Exception("Цены указываются целыми числами.");
                    search = term.Text;
                    low = min.Text;
                    high = max.Text;
                    category = ids[groups.SelectedIndex];
                    await Catalog();
                }, true);
                Btn(buttons, "Сбросить", async () =>
                {
                    search = low = high = "";
                    category = 0;
                    await Catalog();
                });
                url += "search=" + Uri.EscapeDataString(search);
                if (category > 0) url += "&category=" + category;
                if (low != "") url += "&min=" + Uri.EscapeDataString(low);
                if (high != "") url += "&max=" + Uri.EscapeDataString(high);
            }
            var saved = signed ? (await Api("favorites")).Values<int>().ToList() : new System.Collections.Generic.List<int>();
            var grid = Row(Page);
            foreach (var p in await Api(url))
            {
                int id = (int)p["id"];
                bool liked = saved.Contains(id);
                if (favorites && !liked) continue;
                var card = Card(grid, 260);
                Photo(card, (string)p["photo"], 148);
                Text(card, p["category"] + "   ·   " + Rating(p), 13);
                Text(card, (string)p["name"], 18);
                Text(card, p["price"] + " ₽   ·   " + Stock(p));
                var row = Row(card);
                Btn(row, "Подробнее", () => Details(p));
                if (signed)
                {
                    Btn(row, liked ? "♥" : "♡", async () =>
                    {
                        await Api("favorites/" + id, liked ? "DELETE" : "PUT");
                        await Catalog(favorites);
                    }).ToolTip = liked ? "Убрать из избранного" : "Добавить в избранное";
                    Btn(card, favorites ? "Перенести в корзину" : "В корзину", async () =>
                    {
                        await Add(id, favorites);
                        if (favorites) await Catalog(true);
                        Info.Text = "Добавлено в корзину";
                    }, true).IsEnabled = Available(p);
                }
            }
            if (grid.Children.Count == 0) Text(Page, favorites ? "Список пока пуст." : "Ничего не найдено.");
        }

        static bool Available(JToken p) => (bool)p["active"] && (int)p["stock"] > 0;
        static string Stock(JToken p) => Available(p) ? "В наличии: " + p["stock"] : "Недоступно";
        static string Rating(JToken p) => p["rating"].Type == JTokenType.Null ? "Нет оценок" :
            "★ " + ((double)p["rating"]).ToString("0.0");

        async Task Details(JToken p)
        {
            Start((string)p["name"]);
            int id = (int)p["id"];
            var row = Row(Page);
            Photo(Card(row, 350), (string)p["photo"], 245);
            var box = Card(row, 460);
            Text(box, p["category"] + "   ·   " + Rating(p));
            Text(box, (string)p["description"]);
            Text(box, "В упаковке: " + p["pack"] + " шт.   ·   " + Stock(p));
            Text(box, p["price"] + " ₽", 23);
            if (signed)
            {
                var buttons = Row(box);
                Btn(buttons, "Купить сразу", () => Checkout(id, (long)p["price"]), true).IsEnabled = Available(p);
                Btn(buttons, "В корзину", () => Add(id, false)).IsEnabled = Available(p);
            }
            else Btn(box, "Войти для покупки", () => Auth(false), true);
            Text(Page, "Отзывы", 21);
            if (signed)
            {
                var form = Row(Page);
                var score = Choices(form, "Оценка", 120);
                for (int i = 1; i <= 5; i++) score.Items.Add(i);
                score.SelectedIndex = 4;
                var comment = Field(form, "Ваш отзыв", "", 530);
                Btn(Page, "Сохранить мой отзыв", async () =>
                {
                    await Api($"products/{id}/review", "PUT", new { stars = score.SelectedItem, text = comment.Text });
                    await Reload(id);
                });
            }
            var reviews = await Api($"products/{id}/reviews");
            if (!reviews.HasValues) Text(Page, "Отзывов пока нет.");
            foreach (var r in reviews)
            {
                var item = Card(Page);
                Text(item, r["login"] + "   ·   ★ " + r["stars"], 17);
                Text(item, (string)r["text"]);
                if (admin) Btn(item, "Удалить отзыв", async () =>
                {
                    await Api("admin/reviews/" + r["id"], "DELETE");
                    await Reload(id);
                });
            }
        }

        async Task Reload(int id)
        {
            var list = await Api("products");
            await Details(list.First(p => (int)p["id"] == id));
        }
    }
}
