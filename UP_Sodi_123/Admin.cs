using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UP_Sodi_123
{
    public partial class MainWindow
    {
        async Task Manage()
        {
            Start("Управление магазином");
            var row = Row(Page);
            Btn(row, "Новый товар", () => Edit(null), true);
            Btn(row, "Категории", () => Labels(false));
            Btn(row, "Пункты выдачи", () => Labels(true));
            Btn(row, "Все заказы", () => History(true));
            foreach (var p in await Api("products"))
            {
                var box = Card(Page);
                Text(box, p["name"] + "   ·   " + p["price"] + " ₽   ·   " + Stock(p), 18);
                var actions = Row(box);
                Btn(actions, "Изменить", () => Edit(p));
                Btn(actions, "Отзывы", () => Details(p));
            }
        }

        async Task Labels(bool points)
        {
            string path = points ? "points" : "categories";
            Start(points ? "Пункты выдачи" : "Категории");
            var data = (JArray)await Api(path);
            data.Insert(0, new JObject { ["id"] = 0 });
            foreach (var item in data)
            {
                int id = (int)item["id"];
                var box = Card(Page, 590);
                var name = Field(box, points ? "Адрес ПВЗ" : "Название категории",
                    (string)item[points ? "address" : "name"] ?? "");
                var row = Row(box);
                Btn(row, id == 0 ? "Добавить" : "Сохранить", async () =>
                {
                    await Api($"admin/{path}/{id}", "PUT", new { name = name.Text });
                    await Labels(points);
                }, id == 0);
                if (points && id != 0) Btn(row, "Закрыть ПВЗ", async () =>
                {
                    await Api("admin/points/" + id, "DELETE");
                    await Labels(true);
                });
            }
        }

        async Task Edit(JToken p)
        {
            int id = p == null ? 0 : (int)p["id"];
            Start(id == 0 ? "Новый товар" : "Редактирование товара");
            var box = Card(Page, 650);
            var name = Field(box, "Название", (string)p?["name"]);
            var description = Field(box, "Описание", (string)p?["description"]);
            var group = Choices(box, "Категория", 380);
            var categories = await Api("categories");
            foreach (var c in categories) group.Items.Add((string)c["name"]);
            group.SelectedIndex = p == null ? 0 : categories.ToList().FindIndex(c => (int)c["id"] == (int)p["categoryId"]);
            var row = Row(box);
            var price = Field(row, "Цена, ₽", (string)p?["price"], 180);
            var stock = Field(row, "Остаток", (string)p?["stock"], 180);
            var pack = Field(row, "Штук в упаковке", (string)p?["pack"] ?? "1", 180);
            var active = new CheckBox { Content = "Доступен для покупки", IsChecked = p == null || (bool)p["active"] };
            box.Children.Add(active);
            Directory.CreateDirectory(photos);
            var image = Choices(box, "Фотография", 480);
            foreach (string file in Directory.GetFiles(photos))
                if (new[] { ".jpg", ".jpeg", ".png" }.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    image.Items.Add(Path.GetFileName(file));
            if (p != null) image.SelectedItem = (string)p["photo"];
            var preview = new StackPanel { Width = 180 };
            box.Children.Add(preview);
            image.SelectionChanged += (s, e) =>
            {
                preview.Children.Clear();
                if (image.SelectedItem != null) Photo(preview, (string)image.SelectedItem, 110);
            };
            if (image.SelectedItem != null) Photo(preview, (string)image.SelectedItem, 110);
            Btn(box, "Выбрать файл с компьютера", () =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Фотографии|*.jpg;*.jpeg;*.png" };
                if (dialog.ShowDialog() == true)
                {
                    string file = Guid.NewGuid().ToString("N") + Path.GetExtension(dialog.FileName);
                    File.Copy(dialog.FileName, Path.Combine(photos, file));
                    image.Items.Add(file);
                    image.SelectedItem = file;
                }
                return Task.CompletedTask;
            });
            Btn(box, "Сохранить", async () =>
            {
                if (group.SelectedIndex < 0 || image.SelectedIndex < 0)
                    throw new Exception("Укажите категорию и фото.");
                if (!int.TryParse(price.Text, out int cost) || !int.TryParse(stock.Text, out int left)
                    || !int.TryParse(pack.Text, out int count))
                    throw new Exception("Введите целые числа.");
                await Api("admin/products/" + id, "PUT", new
                {
                    name = name.Text, description = description.Text, price = cost, stock = left,
                    pack = count, active = active.IsChecked == true, photo = image.SelectedItem,
                    categoryId = (int)categories[group.SelectedIndex]["id"]
                });
                await Manage();
            }, true);
        }
    }
}
