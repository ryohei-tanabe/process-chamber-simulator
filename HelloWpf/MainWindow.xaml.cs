using System.Windows;
using System.Windows.Threading;

namespace HelloWpf;

public partial class MainWindow : Window
{
    // 一定間隔で Tick イベントを起こすタイマー（WPF 用）
    private readonly DispatcherTimer _timer = new();

    // 画面に出す疑似センサ値
    private double _value;

    public MainWindow()
    {
        InitializeComponent();

        // 0.2秒ごとに OnTimerTick を呼ぶ設定
        _timer.Interval = TimeSpan.FromMilliseconds(200);
        _timer.Tick += OnTimerTick;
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

    // タイマーが時間になったときに呼ばれる
    private void OnTimerTick(object? sender, EventArgs e)
    {
        // 目標 100 に少しずつ近づく + 小さな乱数（簡易チャンバの原型）
        _value += (100 - _value) * 0.1 + (Random.Shared.NextDouble() - 0.5);
        ValueText.Text = _value.ToString("F1");
    }
}
