using System.Diagnostics;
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

namespace WpfApp25
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(3, 3);
        private readonly ReaderWriterLockSlim _rwLock = new ReaderWriterLockSlim();
        private CancellationTokenSource _cts;

        private const string FilePath = "FileName.txt";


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
                    File.AppendAllText(FilePath, content + Environment.NewLine);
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
            // Полный путь к файлу для очищения 
            string filePath = @"C:\Users\Admin\Source\Repos\Loge\WpfApp25\FileName.txt";

            // Идет как бы перезапись файла
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                
            }
        }


        private void Log(string message)
        {
            string logMessage = $"{DateTime.Now:HH:mm:ss} — {message}";

            // Идет запись в файл
            try
            {
                File.AppendAllText(@"C:\Users\Admin\Source\Repos\Loge\WpfApp25\FileName.txt",
                                  logMessage + Environment.NewLine);
            }
            catch (Exception ex)
            {
              
                Debug.WriteLine($"Ошибка записи в первый файл: {ex.Message}");
            }

            _rwLock.EnterWriteLock();
            try
            {
                File.AppendAllText(FilePath, logMessage + Environment.NewLine);
            }
            finally
            {
                _rwLock.ExitWriteLock();
            }

            Dispatcher.Invoke(() =>
            {
                ListBox.Items.Add(logMessage);
                ListBox.ScrollIntoView(ListBox.Items[ListBox.Items.Count - 1]);
            });
        }
    }
}