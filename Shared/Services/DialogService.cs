using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StoreBillingDesktop.Shared.Services;

/// <summary>
/// Stack-based modal dialog service for Feature ViewModels.
/// </summary>
public sealed partial class DialogService : ObservableObject, IDialogService
{
    private readonly Stack<ViewModelBase> _stack = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOpenModal))]
    private ViewModelBase? _activeModal;

    public bool HasOpenModal => ActiveModal is not null;

    public void Show(ViewModelBase modalViewModel)
    {
        _stack.Push(modalViewModel);
        ActiveModal = modalViewModel;
    }

    public bool CloseTop()
    {
        if (_stack.Count == 0)
        {
            return false;
        }

        _stack.Pop();
        ActiveModal = _stack.Count > 0 ? _stack.Peek() : null;
        return true;
    }

    public void CloseAll()
    {
        _stack.Clear();
        ActiveModal = null;
    }
}
