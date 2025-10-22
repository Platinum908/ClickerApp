using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ClickerApp
{
    public partial class MainWindow : Window
    {
        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint cButtons, uint dwExtraInfo);

        private const uint MOUSEEVENTF_LEFTDOWN = 0x02;
        private const uint MOUSEEVENTF_LEFTUP = 0x04;

        private ObservableCollection<ClickItem> _clicks = new ObservableCollection<ClickItem>();
        private CancellationTokenSource _cts;
        private int _completedCycles = 0;
        private int _totalCycles = 1;

        public MainWindow()
        {
            InitializeComponent();
            DgClicks.ItemsSource = _clicks;
        }

        private void BtnAddCurrent_Click(object sender, RoutedEventArgs e)
        {
            var pos = GetCursorPosition();
            _clicks.Add(new ClickItem { X = pos.X, Y = pos.Y, DelayMs = 500 });
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            StartClicker();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            StopClicker();
        }

        private void StartClicker()
        {
            if (_clicks.Count == 0)
            {
                StatusText.Text = "Очередь пуста!";
                return;
            }

            if (!int.TryParse(TxtRepeats.Text, out _totalCycles) || _totalCycles <= 0)
            {
                StatusText.Text = "Неверное число повторов!";
                return;
            }

            _completedCycles = 0;
            UpdateCompletedText();

            _cts = new CancellationTokenSource();
            Task.Run(async () =>
            {
                try
                {
                    while (_completedCycles < _totalCycles && !_cts.Token.IsCancellationRequested)
                    {
                        foreach (var click in _clicks)
                        {
                            if (_cts.Token.IsCancellationRequested) break;

                            SetCursorPos(click.X, click.Y);
                            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
                            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);

                            await Task.Delay(click.DelayMs, _cts.Token);
                        }
                        _completedCycles++;
                        Dispatcher.Invoke(UpdateCompletedText);
                    }
                    Dispatcher.Invoke(() => StatusText.Text = "Готово");
                }
                catch (OperationCanceledException)
                {
                    Dispatcher.Invoke(() => StatusText.Text = "Остановлено");
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() => StatusText.Text = $"Ошибка: {ex.Message}");
                }
            }, _cts.Token);
        }

        private void StopClicker()
        {
            _cts?.Cancel();
        }

        private void UpdateCompletedText()
        {
            TxtCompleted.Text = _completedCycles.ToString();
        }

        private void DgClicks_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
            {
                if (DgClicks.SelectedItem is ClickItem item)
                {
                    _clicks.Remove(item);
                }
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.F1:
                    BtnAddCurrent_Click(null, null);
                    break;
                case Key.F2:
                    BtnStart_Click(null, null);
                    break;
                case Key.F3:
                    BtnStop_Click(null, null);
                    break;
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        struct POINT
        {
            public int X;
            public int Y;
        }

        private (int X, int Y) GetCursorPosition()
        {
            GetCursorPos(out POINT p);
            return (p.X, p.Y);
        }
    }

    public class ClickItem : INotifyPropertyChanged
    {
        private int _x;
        private int _y;
        private int _delayMs;

        public int X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }

        public int Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }

        public int DelayMs
        {
            get => _delayMs;
            set { _delayMs = value < 1 ? 1 : value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
