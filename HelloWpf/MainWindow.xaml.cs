using System.Windows;

namespace HelloWpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Greet_Click(object sender, RoutedEventArgs e)
    {
        string name = NameInput.Text;

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageText.Text = "名前を入力してください";
            return;
        }

        string greeting = $"Hello, {name}!";
        MessageText.Text = greeting;

        // リストの末尾に1行追加する（画面下の履歴に残る）
        HistoryList.Items.Add(greeting);

        // 次の入力をしやすくするため、入力欄を空にする
        NameInput.Clear();
        NameInput.Focus();
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        HistoryList.Items.Clear();
        MessageText.Text = "履歴をクリアしました";
    }
}
