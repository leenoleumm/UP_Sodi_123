using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UP_Sodi_123
{
    public partial class MainWindow
    {
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key != Key.F8 || e.IsRepeat) return;
            e.Handled = true;
            try
            {
                var view = (FrameworkElement)Content;
                var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight,
                    96, 96, PixelFormats.Pbgra32);
                bitmap.Render(view);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + ".png");
                using (var stream = File.Create(file)) encoder.Save(stream);
                Info.Text = "Снимок сохранён: " + file;
            }
            catch (Exception ex) { Info.Text = ex.Message; }
        }
    }
}
