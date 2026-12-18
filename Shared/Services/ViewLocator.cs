using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace StoreBillingDesktop.Shared.Services;

/// <summary>
/// Resolves Views for Feature ViewModels by replacing "ViewModel" with "View" in the type name.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
        {
            return null;
        }

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type is not null && Activator.CreateInstance(type) is Control control)
        {
            return control;
        }

        return new TextBlock { Text = $"View not found: {name}" };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
