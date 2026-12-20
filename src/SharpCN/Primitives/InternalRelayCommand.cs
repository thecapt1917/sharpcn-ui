using System.Windows.Input;

namespace SharpCN.Primitives;

/// <summary>
/// Lightweight internal <see cref="ICommand"/> implementation for built-in control commands.
/// </summary>
internal sealed class InternalRelayCommand<T>(Action<T?> execute) : ICommand
{
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => execute(parameter is T typed ? typed : default);
}
