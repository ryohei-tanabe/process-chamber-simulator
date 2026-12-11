using System.Windows;

namespace HelloWpf;

// このファイル = 画面の裏側の C# コード
public partial class MainWindow : Window
{
    // 今どちらの文言かを覚えておくフラグ
    private bool _isChanged;

    public MainWindow()
    {
        // XAML の内容を読み込んでウィンドウを組み立てる
        InitializeComponent();
    }

    // ボタンが押されたときに呼ばれる（XAML の Click と名前を合わせる）
    private void ChangeMessage_Click(object sender, RoutedEventArgs e)
    {
        if (_isChanged)
        {
            MessageText.Text = "Hello, World!";
            _isChanged = false;
        }
        else
        {
            MessageText.Text = "ボタンが押されました!";
            _isChanged = true;
        }
    }
}
