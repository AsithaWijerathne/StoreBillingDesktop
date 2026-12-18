using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace StoreBillingDesktop.Shared.Behaviors;

/// <summary>
/// Attached properties for declarative focus management without code-behind FindControl coupling.
/// </summary>
public static class FocusBehavior
{
    public static readonly AttachedProperty<bool> FocusWhenTrueProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("FocusWhenTrue", typeof(FocusBehavior));

    public static readonly AttachedProperty<bool> SelectAllOnFocusProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("SelectAllOnFocus", typeof(FocusBehavior));

    static FocusBehavior()
    {
        FocusWhenTrueProperty.Changed.AddClassHandler<Control>((control, args) =>
        {
            if (args.NewValue is true)
            {
                PostFocus(control);
            }
        });
    }

    public static bool GetFocusWhenTrue(Control control) => control.GetValue(FocusWhenTrueProperty);

    public static void SetFocusWhenTrue(Control control, bool value) => control.SetValue(FocusWhenTrueProperty, value);

    public static bool GetSelectAllOnFocus(TextBox textBox) => textBox.GetValue(SelectAllOnFocusProperty);

    public static void SetSelectAllOnFocus(TextBox textBox, bool value) => textBox.SetValue(SelectAllOnFocusProperty, value);

    private static void PostFocus(Control control)
    {
        Dispatcher.UIThread.Post(() =>
        {
            control.Focus();
            if (control is TextBox textBox && GetSelectAllOnFocus(textBox))
            {
                textBox.SelectAll();
            }
        }, DispatcherPriority.Input);
    }
}
