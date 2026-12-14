using System.Windows;
using System.Windows.Threading;

namespace HelloWpf;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new();

    // 計算ロジックは別クラスへ（画面は表示とボタンだけ担当）
    private readonly PseudoSensor _sensor = new(target: 100, initialValue: 0);

    public MainWindow()
    {
        InitializeComponent();

        _timer.Interval = TimeSpan.FromMilliseconds(200);
        _timer.Tick += OnTimerTick;

        // 起動時の表示を合わせておく
        ValueText.Text = _sensor.Value.ToString("F1");
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        _timer.Start();
        StatusText.Text = "計測中...";
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
        StatusText.Text = "停止中";
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _sensor.Tick(); // 計算はセンサ側
        ValueText.Text = _sensor.Value.ToString("F1"); // 画面は結果を表示するだけ
    }
}
