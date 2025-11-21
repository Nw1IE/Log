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

namespace WpfApp1
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(3, 3);
        private readonly ReaderWriterLockSlim _rwLock = new ReaderWriterLockSlim();
        private CancellationTokenSource _cts;

        private string filePath = "FileName.txt";



        public MainWindow()
        {
            InitializeComponent();
            Log("Приложение инициализировано");
        }


        private void StartClick(object sender, RoutedEventArgs e)
        {
            _cts = new CancellationTokenSource();
            Log("Запуск 5 фоновых задач");

            for (int i = 1; i <= 5; i++)
            {
                int taskId = i;
                Task.Run(() => WriteToFileAsync(taskId, _cts.Token));
            }
        }



        private async Task WriteToFileAsync(int taskId, CancellationToken token)
        {
            Log($"[Задача {taskId}] Ожидание разрешения...");
            long start = Stopwatch.GetTimestamp();

            try
            {
                await _semaphore.WaitAsync(token);
                long end = Stopwatch.GetTimestamp();


                long waitMs = (end - start) * 1000 / Stopwatch.Frequency;



                Log($"[Задача {taskId}] Разрешение получено (ожидание: {waitMs} мс)");

                _rwLock.EnterWriteLock();
                try
                {
                    string content = $"[Задача {taskId}] Запись в файл в {DateTime.Now:HH:mm:ss}";
                    File.AppendAllText(filePath, content + Environment.NewLine);
                    Log($"[Задача {taskId}] Запись завершена");
                }
                finally
                {
                    _rwLock.ExitWriteLock();
                }

                await Task.Delay(2000, token);
            }
            catch (OperationCanceledException)
            {
                Log($"[Задача {taskId}] Операция отменена");
            }
            finally
            {
                _semaphore.Release();
                Log($"[Задача {taskId}] Разрешение освобождено");
            }
        }



        private void StopClick(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
            Log("Остановка фоновых задач");
        }


        private void ClearClick(object sender, RoutedEventArgs e)
        {
            try
            {
                _rwLock.EnterWriteLock();
                File.WriteAllText(filePath, string.Empty);
                Dispatcher.Invoke(() =>
                {
                    ListBox.Items.Add($"{DateTime.Now:HH:mm:ss} — Файл очищен");
                    ListBox.ScrollIntoView(ListBox.Items[ListBox.Items.Count - 1]);
                });
            }
            catch (Exception ex)
            {
                Log($"Ошибка при очистке файла: {ex.Message}");
            }
            finally
            {
                if (_rwLock.IsWriteLockHeld)
                    _rwLock.ExitWriteLock();
            }
        }


        private void Log(string message)
        {
            StreamWriter sw = new StreamWriter("FileName.txt");
            sw.WriteLine(message);
            sw.Close();

            string log = $"{DateTime.Now:HH:mm:ss} — {message}";
            File.WriteAllText(filePath, log);

            Dispatcher.Invoke(() =>
            {
                ListBox.Items.Add($"{DateTime.Now:HH:mm:ss} — {message}");
                ListBox.ScrollIntoView(ListBox.Items[ListBox.Items.Count - 1]);
            });

            _rwLock.EnterWriteLock();
            try
            {
                File.AppendAllText(filePath, log + Environment.NewLine);
            }
            finally
            {
                _rwLock.ExitWriteLock();
            }
        }

    }
}