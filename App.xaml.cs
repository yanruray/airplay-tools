using System.Windows;

namespace AirPlayTools
{
    public partial class App : Application
    {
        public App()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                try
                {
                    var path = AirPlayTools.MainWindow.LogFilePath + ".crash";
                    System.IO.File.AppendAllText(path, $"{DateTime.Now:O} {e.ExceptionObject}{Environment.NewLine}");
                }
                catch (System.IO.IOException) { }
                catch (UnauthorizedAccessException) { }
            };
        }
    }
}
