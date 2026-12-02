using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MorphoLiquidator.Controls;

/// Centralized loading / error / empty overlay. Priority: error > loading > empty.
public partial class StateBlock : UserControl
{
    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.Register(
        nameof(IsLoading), typeof(bool), typeof(StateBlock), new PropertyMetadata(false, OnStateChanged));
    public static readonly DependencyProperty HasErrorProperty = DependencyProperty.Register(
        nameof(HasError), typeof(bool), typeof(StateBlock), new PropertyMetadata(false, OnStateChanged));
    public static readonly DependencyProperty IsEmptyProperty = DependencyProperty.Register(
        nameof(IsEmpty), typeof(bool), typeof(StateBlock), new PropertyMetadata(false, OnStateChanged));
    public static readonly DependencyProperty ErrorMessageProperty = DependencyProperty.Register(
        nameof(ErrorMessage), typeof(string), typeof(StateBlock), new PropertyMetadata("", OnTextChanged));
    public static readonly DependencyProperty EmptyMessageProperty = DependencyProperty.Register(
        nameof(EmptyMessage), typeof(string), typeof(StateBlock), new PropertyMetadata("No data to display.", OnTextChanged));
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(
        nameof(RetryCommand), typeof(ICommand), typeof(StateBlock), new PropertyMetadata(null));

    public bool IsLoading { get => (bool)GetValue(IsLoadingProperty); set => SetValue(IsLoadingProperty, value); }
    public bool HasError { get => (bool)GetValue(HasErrorProperty); set => SetValue(HasErrorProperty, value); }
    public bool IsEmpty { get => (bool)GetValue(IsEmptyProperty); set => SetValue(IsEmptyProperty, value); }
    public string ErrorMessage { get => (string)GetValue(ErrorMessageProperty); set => SetValue(ErrorMessageProperty, value); }
    public string EmptyMessage { get => (string)GetValue(EmptyMessageProperty); set => SetValue(EmptyMessageProperty, value); }
    public ICommand? RetryCommand { get => (ICommand)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }

    public StateBlock()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateVisual();
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StateBlock sb) sb.UpdateVisual();
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StateBlock sb) sb.ApplyText();
    }

    private void UpdateVisual()
    {
        if (LoadingPanel == null) return; // not yet initialized
        var showErr = HasError;
        var showLoad = !showErr && IsLoading;
        var showEmpty = !showErr && !showLoad && IsEmpty;

        ErrorPanel.Visibility = showErr ? Visibility.Visible : Visibility.Collapsed;
        LoadingPanel.Visibility = showLoad ? Visibility.Visible : Visibility.Collapsed;
        EmptyPanel.Visibility = showEmpty ? Visibility.Visible : Visibility.Collapsed;
        IsHitTestVisible = showErr || showLoad || showEmpty;
        Visibility = (showErr || showLoad || showEmpty) ? Visibility.Visible : Visibility.Collapsed;
        ApplyText();
    }

    private void ApplyText()
    {
        if (ErrorText != null) ErrorText.Text = string.IsNullOrEmpty(ErrorMessage) ? "Unexpected error." : ErrorMessage;
        if (EmptyText != null) EmptyText.Text = EmptyMessage;
    }
}
