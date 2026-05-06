using System;
using System.Threading.Tasks;

/// <summary>
/// Interface for actions that can be executed
/// </summary>
public interface IActionable {
    string Id { get; }
    Task ExecuteAsync();
    void Cancel();
}

/// <summary>
/// Base class for actions providing a unique random identifier.
/// </summary>
public abstract class BaseAction : IActionable {
    public string Id { get; private set; }
    protected bool isCancelled = false;

    protected BaseAction() {
        Id = Guid.NewGuid().ToString("N");
    }

    public abstract Task ExecuteAsync();
    public void Cancel() {
        isCancelled = true;
        OnCancel();
    }

    protected abstract void OnCancel();
}

