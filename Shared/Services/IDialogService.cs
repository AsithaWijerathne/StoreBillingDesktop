using System.ComponentModel;

namespace StoreBillingDesktop.Shared.Services;

/// <summary>
/// Manages stacked modal dialogs so Escape and close actions behave consistently.
/// </summary>
public interface IDialogService : INotifyPropertyChanged
{
    ViewModelBase? ActiveModal { get; }

    bool HasOpenModal { get; }

    void Show(ViewModelBase modalViewModel);

    bool CloseTop();

    void CloseAll();
}
