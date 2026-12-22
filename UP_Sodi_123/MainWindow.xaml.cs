using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UP_Sodi_123
{
    public partial class MainWindow : Window
    {
        readonly HttpClient http = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:5094/") };
        readonly string photos = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Photos");
        bool signed, admin;
        string login = "Гость";

        public MainWindow()
        {
            InitializeComponent();
            Loaded += async (s, e) =>
            {
                Navigation();
                await Run(async () =>
                {
                    Info.Text = "Подключение к серверу…";
                    for (int attempt = 0; attempt < 60; attempt++)
                    {
                        try
                        {
                            using (var response = await http.GetAsync("/"))
                                if (response.IsSuccessStatusCode) break;
                        }
                        catch (HttpRequestException) { /* API ещё запускается. */ }
                        await Task.Delay(500);
                    }
                    await Catalog();
                });
            };
        }

        async Task<JToken> Api(string url, string method = "GET", object data = null)
        {
            using (var request = new HttpRequestMessage(new HttpMethod(method), url))
            {
                if (data != null)
                    request.Content = new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");
                using (var response = await http.SendAsync(request))
                {
                    string text = await response.Content.ReadAsStringAsync();
                    if ((int)response.StatusCode == 401)
                        throw new Exception("Проверьте логин и пароль или войдите заново.");
                    if (!response.IsSuccessStatusCode)
                        throw new Exception(text.StartsWith("\"") ? JsonConvert.DeserializeObject<string>(text)
                            : "Ошибка запроса " + (int)response.StatusCode);
                    return text.Length == 0 ? null : JToken.Parse(text);
                }
            }
        }

        async Task Run(Func<Task> action)
        {
            try
            {
                IsEnabled = false;
                Info.Text = login;
                await action();
            }
            catch (HttpRequestException) { Info.Text = "Нет соединения. Запустите Server и нажмите «Каталог»."; }
            catch (Exception ex) { Info.Text = ex.Message; }
            finally { IsEnabled = true; }
        }

        void Navigation()
        {
            MenuBar.Children.Clear();
            Btn(MenuBar, "Каталог", () => Catalog());
            if (signed)
            {
                Btn(MenuBar, "Избранное", () => Catalog(true));
                Btn(MenuBar, "Корзина", Cart);
                Btn(MenuBar, "Заказы", () => History());
                if (admin) Btn(MenuBar, "Управление", Manage);
                Btn(MenuBar, "Выйти", async () =>
                {
                    http.DefaultRequestHeaders.Authorization = null;
                    signed = admin = false;
                    login = "Гость";
                    search = low = high = "";
                    category = 0;
                    Navigation();
                    await Catalog();
                });
            }
            else
            {
                Btn(MenuBar, "Войти", () => Auth(false));
                Btn(MenuBar, "Регистрация", () => Auth(true), true);
            }
        }

        Task Auth(bool register)
        {
            Start(register ? "Регистрация" : "Вход");
            var box = Card(Page, 420);
            var name = Field(box, "Логин");
            Text(box, "Пароль · от 8 символов");
            var pass = new PasswordBox { Padding = new Thickness(8) };
            box.Children.Add(pass);
            var repeat = new PasswordBox { Padding = new Thickness(8) };
            if (register)
            {
                Text(box, "Повторите пароль");
                box.Children.Add(repeat);
            }
            Btn(box, register ? "Создать аккаунт" : "Войти", async () =>
            {
                var data = new { login = name.Text, password = pass.Password, repeat = repeat.Password };
                if (register) await Api("register", "POST", data);
                var token = await Api("login", "POST", data);
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (string)token["accessToken"]);
                var me = await Api("me");
                signed = true;
                login = (string)me["login"];
                admin = (string)me["role"] == "Admin";
                Navigation();
                await Catalog();
            }, true);
            return Task.CompletedTask;
        }

        void Start(string title)
        {
            Page.Children.Clear();
            Scroll.ScrollToTop();
            Info.Text = login;
            Text(Page, title, 28);
        }

        static TextBlock Text(Panel panel, string value, int size = 15)
        {
            var t = new TextBlock { Text = value, FontSize = size, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 6, 6), FontWeight = size > 16 ? FontWeights.SemiBold : FontWeights.Normal };
            panel.Children.Add(t);
            return t;
        }

        Button Btn(Panel panel, string title, Func<Task> click, bool primary = false)
        {
            var b = new Button { Content = title };
            if (primary)
            {
                b.Background = new SolidColorBrush(Color.FromRgb(84, 64, 210));
                b.Foreground = Brushes.White;
            }
            b.Click += async (s, e) => await Run(click);
            panel.Children.Add(b);
            return b;
        }

        static WrapPanel Row(Panel panel)
        {
            var row = new WrapPanel();
            panel.Children.Add(row);
            return row;
        }

        static StackPanel Card(Panel panel, int width = 0)
        {
            var box = new StackPanel();
            var border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 10, 14, 4), Padding = new Thickness(16), Child = box };
            if (width > 0) { border.Width = width; border.HorizontalAlignment = HorizontalAlignment.Left; }
            panel.Children.Add(border);
            return box;
        }

        static TextBox Field(Panel panel, string label, string value = "", int width = 0)
        {
            var stack = new StackPanel();
            if (width > 0) stack.Width = width;
            panel.Children.Add(stack);
            Text(stack, label, 13);
            var field = new TextBox { Text = value };
            stack.Children.Add(field);
            return field;
        }

        static ComboBox Choices(Panel panel, string label, int width = 230)
        {
            var stack = new StackPanel { Width = width };
            panel.Children.Add(stack);
            Text(stack, label, 13);
            var c = new ComboBox { Padding = new Thickness(8), Margin = new Thickness(0, 4, 10, 6) };
            stack.Children.Add(c);
            return c;
        }

        void Photo(Panel panel, string name, int height)
        {
            string path = Path.Combine(photos, Path.GetFileName(name));
            if (!File.Exists(path)) { Text(panel, "Фото не найдено"); return; }
            var pic = new BitmapImage();
            pic.BeginInit();
            pic.CacheOption = BitmapCacheOption.OnLoad;
            pic.UriSource = new Uri(path);
            pic.DecodePixelWidth = 640;
            pic.EndInit();
            panel.Children.Add(new Image { Source = pic, Height = height, Stretch = Stretch.UniformToFill,
                ClipToBounds = true });
        }
    }
}
