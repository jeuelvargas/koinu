namespace Koinu.Services;

public enum ToastKind { Success, Error }

/// <summary>ActionText + Action add a button to the toast, e.g. "Undo".</summary>
public record ToastMessage(Guid Id, string Text, ToastKind Kind, string? ActionText = null, Func<Task>? Action = null);

/// <summary>Small messages at the top of the screen ("Expense saved").</summary>
public class ToastService
{
    public event Action<ToastMessage>? Shown;

    public void Success(string text) => Shown?.Invoke(new ToastMessage(Guid.NewGuid(), text, ToastKind.Success));
    public void Error(string text) => Shown?.Invoke(new ToastMessage(Guid.NewGuid(), text, ToastKind.Error));

    /// <summary>A success toast with a button, e.g. Toast.Success("Fare ₱20 added", "Undo", UndoAsync).</summary>
    public void Success(string text, string actionText, Func<Task> action) =>
        Shown?.Invoke(new ToastMessage(Guid.NewGuid(), text, ToastKind.Success, actionText, action));
}
