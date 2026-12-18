using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace StoreBillingDesktop.Shared.Services;

/// <summary>
/// DI-backed navigation service resolving Feature ViewModels on demand.
/// </summary>
public sealed partial class NavigationService(IServiceProvider services) : ObservableObject, INavigationService
{
    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase
    {
        CurrentViewModel = services.GetRequiredService<TViewModel>();
    }
}
