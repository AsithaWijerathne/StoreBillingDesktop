using System.ComponentModel;

namespace StoreBillingDesktop.Shared.Services;

/// <summary>
/// Manages active feature-page navigation for the desktop shell.
/// </summary>
public interface INavigationService : INotifyPropertyChanged
{
    ViewModelBase? CurrentViewModel { get; }

    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;
}
