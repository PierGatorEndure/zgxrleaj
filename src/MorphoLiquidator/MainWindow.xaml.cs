using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MorphoLiquidator.ViewModels;

namespace MorphoLiquidator;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        // ignore drags started on interactive children
        if (e.OriginalSource is DependencyObject src && IsInteractive(src)) return;
        try { DragMove(); } catch (InvalidOperationException) { /* mouse already released */ }
    }

    private static bool IsInteractive(DependencyObject src)
    {
        var d = src;
        while (d != null)
        {
            switch (d)
            {
                case ButtonBase:
                case TextBoxBase:
                case ComboBox:
                    return true;
            }
            d = VisualTreeHelper.GetParent(d);
        }
        return false;
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
