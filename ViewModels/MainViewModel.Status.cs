namespace ZWall.ViewModels;

public partial class MainViewModel
{
    private string _statusMessage = string.Empty;
    private string _statusSeverity = "Info"; // "Success", "Info", "Warning", "Error"
    private bool _isStatusVisible;
    private readonly System.Windows.Threading.DispatcherTimer _toastTimer;
    private Func<Task>? _lastFailedAction;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string StatusSeverity
    {
        get => _statusSeverity;
        set => SetProperty(ref _statusSeverity, value);
    }

    public bool IsStatusVisible
    {
        get => _isStatusVisible;
        set => SetProperty(ref _isStatusVisible, value);
    }

    public bool HasRetryAction => _lastFailedAction != null;

    public void ShowToast(string message, string severity = "Success", Func<Task>? retryAction = null)
    {
        _toastTimer.Stop();

        StatusMessage = message;
        StatusSeverity = severity;
        IsStatusVisible = true;
        _lastFailedAction = retryAction;
        OnPropertyChanged(nameof(HasRetryAction));

        if (string.Equals(severity, "Success", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(severity, "Info", StringComparison.OrdinalIgnoreCase))
        {
            _toastTimer.Start();
        }
    }

    private void OnToastTimerTick(object? sender, EventArgs e) => DismissStatus();

    private void DismissStatus()
    {
        _toastTimer.Stop();
        IsStatusVisible = false;
        _lastFailedAction = null;
        OnPropertyChanged(nameof(HasRetryAction));
    }

    private async Task RetryLastActionAsync()
    {
        var action = _lastFailedAction;
        if (action == null) return;

        _lastFailedAction = null;
        OnPropertyChanged(nameof(HasRetryAction));
        await action();
    }
}
