using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.UseCases.Auth;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Auth;

/// <summary>
/// Feature ViewModel for terminal PIN authentication.
/// </summary>
public sealed partial class LoginViewModel(AuthenticatePinUseCase authenticatePin) : ViewModelBase
{
    [ObservableProperty]
    private string _pin = string.Empty;

    [ObservableProperty]
    private string _message = "Enter your secure PIN to access the terminal.";

    [ObservableProperty]
    private bool _isFocused = true;

    public event Action<bool>? Authenticated;

    [RelayCommand]
    public void Login()
    {
        var result = authenticatePin.Execute(Pin);
        Pin = string.Empty;

        if (result.IsFailure)
        {
            Message = $"❌ {result.Error.Message}";
            return;
        }

        Message = string.Empty;
        Authenticated?.Invoke(result.Value.IsAdmin);
    }

    [RelayCommand]
    public void ClearPin()
    {
        Pin = string.Empty;
        IsFocused = true;
    }
}
