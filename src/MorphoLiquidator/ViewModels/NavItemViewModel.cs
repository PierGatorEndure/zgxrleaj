using CommunityToolkit.Mvvm.ComponentModel;
using MorphoLiquidator.Models;

namespace MorphoLiquidator.ViewModels;

public partial class NavItemViewModel : ObservableObject
{
    public PageKey Key { get; }
    public string Label { get; }
    public string Glyph { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDimmed))]
    private bool _isSelected;

    [ObservableProperty] private int _badge;

    public bool IsDimmed => !IsSelected;

    public NavItemViewModel(PageKey key, string label, string glyph)
    {
        Key = key;
        Label = label;
        Glyph = glyph;
    }
}
