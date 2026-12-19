using System.Windows;

namespace MoyuFlow.Desktop;

public partial class ExitDialog : Window
{
    // 演示版公开显示口令，仅用于防止误退出。
    private const string ExitCode = "409666";

    public ExitDialog()
    {
        InitializeComponent();
        Hint.Text = $"请输入退出密码（密码为 {ExitCode}）";
    }

    private void Confirm(object sender, RoutedEventArgs e)
    {
        if (Entry.Password == ExitCode)
        {
            DialogResult = true;
            return;
        }

        Error.Text = Entry.Password.Length == 0 ? "请输入退出密码。" : "密码不正确，请重新输入。";
        Entry.Clear();
        Entry.Focus();
    }
}
