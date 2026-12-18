using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Metadata;

namespace StoreBillingDesktop.Shared.UI.Molecules;

public partial class ModalHost : UserControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<ModalHost, bool>(nameof(IsOpen));

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<ModalHost, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<double> ModalMinWidthProperty =
        AvaloniaProperty.Register<ModalHost, double>(nameof(ModalMinWidth), 420);

    public static readonly StyledProperty<double> ModalMaxWidthProperty =
        AvaloniaProperty.Register<ModalHost, double>(nameof(ModalMaxWidth), 640);

    public static readonly StyledProperty<ICommand?> CloseCommandProperty =
        AvaloniaProperty.Register<ModalHost, ICommand?>(nameof(CloseCommand));

    public static readonly StyledProperty<object?> ModalContentProperty =
        AvaloniaProperty.Register<ModalHost, object?>(nameof(ModalContent));

    public ModalHost()
    {
        InitializeComponent();
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public double ModalMinWidth
    {
        get => GetValue(ModalMinWidthProperty);
        set => SetValue(ModalMinWidthProperty, value);
    }

    public double ModalMaxWidth
    {
        get => GetValue(ModalMaxWidthProperty);
        set => SetValue(ModalMaxWidthProperty, value);
    }

    public ICommand? CloseCommand
    {
        get => GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    [Content]
    public object? ModalContent
    {
        get => GetValue(ModalContentProperty);
        set => SetValue(ModalContentProperty, value);
    }
}
