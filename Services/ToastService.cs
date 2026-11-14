namespace Koinu.Services;

public enum ToastKind { Success, Error }

public record ToastMessage(Guid Id, string Text, ToastKind Kind);

/// <summary>Small messages at the top of the screen ("Expense saved").</summary>
public class ToastService
{
    public event Action<ToastMessage>? Shown;

    public void Success(string text) => Shown?.Invoke(new ToastMessage(Guid.NewGuid(), text, ToastKind.Success));
    public void Error(string text) => Shown?.Invoke(new ToastMessage(Guid.NewGuid(), text, ToastKind.Error));
}
