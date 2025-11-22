using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using System.Diagnostics;

namespace WpfApp1
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly SemaphoreSlim _dbSemaphore = new SemaphoreSlim(4, 4);
        private readonly ReaderWriterLockSlim _configLock = new ReaderWriterLockSlim();
        private const string ConfigPath = "config.txt";

        public MainWindow()
        {
            InitializeComponent();
            Log("Приложение запущено");
        }


        private async void ConnectClick(object sender, RoutedEventArgs e)
        {
            Log("Попытка подключения к базе данных...");
            await Task.Run(async () =>
            {
                await _dbSemaphore.WaitAsync();
                Dispatcher.Invoke(() => ProgressBar.Value = 4 - _dbSemaphore.CurrentCount);
                Log("Подключение установлено");

                await Task.Delay(3000);

                _dbSemaphore.Release();
                Dispatcher.Invoke(() => ProgressBar.Value = 4 - _dbSemaphore.CurrentCount);
                Log("Подключение завершено");

                Dispatcher.Invoke(() =>
                {
                    ProgressBar.Value = ProgressBar.Maximum;
                });

                await Task.Delay(1000);

                Dispatcher.Invoke(() =>
                {
                    ProgressBar.Value = 4 - _dbSemaphore.CurrentCount;
                });
            });
        }


        private void ReadConfigClick(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                _configLock.EnterReadLock();
                try
                {
                    string config = File.Exists(ConfigPath) ? File.ReadAllText(ConfigPath) : "(пусто)";
                    Log($"Конфигурация прочитана: {config}");
                }
                finally
                {
                    _configLock.ExitReadLock();
                }
            });
        }
        //
        private void WriteConfigClick(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                _configLock.EnterWriteLock();
                try
                {
                    string newConfig = $"Обновлено в {DateTime.Now:HH:mm:ss}";
                    File.WriteAllText(ConfigPath, newConfig);
                    Log("Конфигурация обновлена");
                }
                finally
                {
                    _configLock.ExitWriteLock();
                }
            });
        }

        private void Log(string message)
        {
            string logMessage = $"{DateTime.Now:HH:mm:ss} — {message}";

            // Идет запись в файл
            try
            {
                File.AppendAllText(@"C:\Users\Admin\source\repos\WpfApp30\WpfApp30\config.txt",
                                  logMessage + Environment.NewLine);
            }
            catch (Exception ex)
            {

                Debug.WriteLine($"Ошибка записи в первый файл: {ex.Message}");
            }


           
            Dispatcher.Invoke(() =>
            {
                ListBox.Items.Add(logMessage);
                ListBox.ScrollIntoView(ListBox.Items[ListBox.Items.Count - 1]);
            });
        }
    }
}