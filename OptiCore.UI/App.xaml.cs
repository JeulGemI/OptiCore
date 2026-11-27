using System;
using System.IO;
using System.Windows;

namespace OptiCore.UI
{
    public partial class App : Application
    {
        private static readonly string DumpPath = @"
C:\Users\blues\Documents\OptiCore\crash_dump.log
";

        public App()
        {
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                try { File.AppendAllText(DumpPath, $"[AppDomain Unhandled] {DateTime.Now}\n{args.ExceptionObject}\n\n"); } catch { }
            };
            DispatcherUnhandledException += (s, args) =>
            {
                try { File.AppendAllText(DumpPath, $"[Dispatcher Unhandled] {DateTime.Now}\n{args.Exception}\n\n"); } catch { }
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            string[] themeFiles = { "Themes/BlackTheme.xaml", "Themes/VectorIcons.xaml", "Themes/CommonControls.xaml" };
            foreach (var file in themeFiles)
            {
                try
                {
                    var uri = new Uri($"pack://application:,,,/OptiCore.UI;component/{file}", UriKind.RelativeOrAbsolute);
                    Current.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = uri });
                }
                catch (Exception ex)
                {
                    try { File.AppendAllText(DumpPath, $"[Theme Load Failed: {file}] {DateTime.Now}\n{ex}\n\n"); } catch { }
                }
            }

            base.OnStartup(e);
        }
    }
}