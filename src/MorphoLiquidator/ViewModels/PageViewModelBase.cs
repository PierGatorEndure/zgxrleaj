using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MorphoLiquidator.Services;

namespace MorphoLiquidator.ViewModels;

/// Common load lifecycle (loading / error / empty) shared by every page.
public abstract partial class PageViewModelBase : ObservableObject
{
    protected IMarketDataService Data { get; }
    protected ToastService Toasts { get; }

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool _isEmpty;

    protected PageViewModelBase(IMarketDataService data, ToastService toasts)
    {
        Data = data;
        Toasts = toasts;
    }

    public abstract string Title { get; }

    /// Loads page data. silent=true is used by background refresh: no loading
    /// overlay, and collections are updated in place rather than rebuilt.
    public abstract Task LoadAsync(bool silent = false);

    /// Runs a load body, guarding the shared loading/error flags.
    protected async Task RunLoad(Func<Task> body, bool silent = false)
    {
        if (!silent) IsLoading = true;
        HasError = false;
        ErrorMessage = string.Empty;
        try
        {
            await body();
        }
        catch (DataFeedException ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
        }
        catch (OperationCanceledException)
        {
            // user navigated away mid-load; ignore
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = "Unexpected error: " + ex.Message;
        }
        finally
        {
            if (!silent) IsLoading = false;
        }
    }

    [RelayCommand]
    private Task Reload() => LoadAsync(false);
}
