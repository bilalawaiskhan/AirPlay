// Only sends a refresh hint. Every circuit reloads through its own authorization checks.
public sealed class Updates
{
    public event Action? Changed;
    public void Signal() => Changed?.Invoke();
}
