using System.Windows;
using ZWall.Services;

namespace ZWall.Views;

/// <summary>Masked text input for API keys with a show/hide toggle; <see cref="Value"/> binds two-way.</summary>
public partial class SecretBox : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(SecretBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    private bool _syncing;

    public SecretBox()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateRevealButton();
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private bool IsRevealed => PlainInput.Visibility == Visibility.Visible;

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SecretBox)d).SyncInputs(e.NewValue as string ?? string.Empty);

    private void SyncInputs(string value)
    {
        if (_syncing) return;
        _syncing = true;
        try
        {
            if (MaskedInput.Password != value) MaskedInput.Password = value;
            if (PlainInput.Text != value) PlainInput.Text = value;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnMaskedInputChanged(object sender, RoutedEventArgs e) => PushValue(MaskedInput.Password);

    private void OnPlainInputChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => PushValue(PlainInput.Text);

    private void PushValue(string value)
    {
        if (_syncing) return;
        Value = value;
    }

    private void OnRevealClick(object sender, RoutedEventArgs e)
    {
        var reveal = !IsRevealed;
        PlainInput.Visibility = reveal ? Visibility.Visible : Visibility.Collapsed;
        MaskedInput.Visibility = reveal ? Visibility.Collapsed : Visibility.Visible;
        UpdateRevealButton();
    }

    private void UpdateRevealButton() =>
        RevealButton.Content = LocalizationManager.Get(IsRevealed ? "UI_HideSecret" : "UI_ShowSecret");
}
