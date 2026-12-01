using CommunityToolkit.Mvvm.ComponentModel;

namespace MorphoLiquidator.Models;

public enum ToastKind { Info, Success, Warning, Error }

public partial class ToastItem : ObservableObject
{
    public string Id { get; } = Guid.NewGuid().ToString("N");

    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private string _glyph = "\uE946";
    [ObservableProperty] private string _accent = "#4F7CFF";
    [ObservableProperty] private bool _isClosing;
}
