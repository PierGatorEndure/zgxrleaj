using System.Collections.ObjectModel;
using System.Windows;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.Services;

/// Raises transient notifications for the shell to render. Thread-safe: any
/// collection mutation is marshaled to the UI thread.
public class ToastService
{
    public ObservableCollection<ToastItem> Items { get; } = new();

    public void Show(string message, ToastKind kind = ToastKind.Info, string? title = null)
    {
        var toast = new ToastItem { Message = message };
        switch (kind)
        {
            case ToastKind.Success:
                toast.Title = title ?? "Done";
                toast.Glyph = "\uE73E";
                toast.Accent = "#22C55E";
                break;
            case ToastKind.Warning:
                toast.Title = title ?? "Heads up";
                toast.Glyph = "\uE7BA";
                toast.Accent = "#F59E0B";
                break;
            case ToastKind.Error:
                toast.Title = title ?? "Error";
                toast.Glyph = "\uE783";
                toast.Accent = "#EF4444";
                break;
            default:
                toast.Title = title ?? "Notice";
                toast.Glyph = "\uE946";
                toast.Accent = "#4F7CFF";
                break;
        }

        Run(() => Items.Add(toast));
        _ = DismissAsync(toast, kind == ToastKind.Error ? 6000 : 3800);
    }

    public void Dismiss(ToastItem toast) => Run(() =>
    {
        toast.IsClosing = true;
        Items.Remove(toast);
    });

    private async Task DismissAsync(ToastItem toast, int ms)
    {
        await Task.Delay(ms);
        Run(() => Items.Remove(toast));
    }

    private static void Run(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d == null || d.CheckAccess()) a();
        else d.Invoke(a);
    }
}
