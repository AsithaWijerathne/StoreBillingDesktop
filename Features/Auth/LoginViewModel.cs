using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StoreBilling.Application.DTOs;
using StoreBilling.Application.UseCases.Auth;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop.Features.Auth;

/// <summary>
/// Feature ViewModel for 8-digit Employee ID authentication.
/// </summary>
public sealed partial class LoginViewModel(AuthenticatePinUseCase authenticatePin) : ViewModelBase
{
    [ObservableProperty]
    private string _pin = string.Empty;

    [ObservableProperty]
    private string _message = "Enter your 8-digit Employee ID to access the terminal.";

    [ObservableProperty]
    private bool _isFocused = true;

    public event Action<AuthResultDto>? Authenticated;

    [RelayCommand]
    public async Task LoginAsync()
    {
        var result = await authenticatePin.ExecuteAsync(Pin);
        Pin = string.Empty;

        if (result.IsFailure)
        {
            Message = $"❌ {result.Error.Message}";
            return;
        }

        Message = string.Empty;
        Authenticated?.Invoke(result.Value);
    }

    [RelayCommand]
    public void ClearPin()
    {
        Pin = string.Empty;
        IsFocused = true;
    }
}
