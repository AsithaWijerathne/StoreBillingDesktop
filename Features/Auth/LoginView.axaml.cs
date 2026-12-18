using Avalonia.Controls;
using Avalonia.Input;

namespace StoreBillingDesktop.Features.Auth;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void PinBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LoginViewModel vm)
        {
            _ = vm.LoginAsync();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && DataContext is LoginViewModel vmEsc)
        {
            vmEsc.ClearPin();
            e.Handled = true;
        }
    }
}
