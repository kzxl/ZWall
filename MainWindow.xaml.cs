using System.ComponentModel;
using System.Windows;
using ZWall.ViewModels;

namespace ZWall;

public partial class MainWindow : Window
{
    private bool _isRealClose;

    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        DataContext = viewModel;
        Closed += Window_Closed;
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        // MainViewModel.Dispose() is idempotent, so a second call from App shutdown is safe.
        if (DataContext is IDisposable disposable)
            disposable.Dispose();
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (!_isRealClose)
        {
            e.Cancel = true;
            Hide();
            ((App)System.Windows.Application.Current).TrimWorkingSetMemory();
        }
    }

    public void ForceClose()
    {
        _isRealClose = true;
        Close();
    }
}