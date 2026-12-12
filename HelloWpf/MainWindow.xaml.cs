using System.Windows;

namespace HelloWpf;

// このファイル = 画面の裏側の C# コード
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // あいさつボタンが押されたとき
    private void Greet_Click(object sender, RoutedEventArgs e)
    {
        // TextBox に入っている文字を取り出す（コンソールの name 変数と同じ発想）
        string name = NameInput.Text;

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageText.Text = "名前を入力してください";
            return;
        }

        MessageText.Text = $"Hello, {name}!";
    }
}
