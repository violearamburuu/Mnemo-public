namespace Mnemo.Web.Services;

// Scoped, so it lives as long as the browser tab's circuit: a message raised by a page that is being
// closed (e.g. an upload cancelled by leaving the page) still shows on the next page.
public sealed class Toasts
{
    public event Action? Changed;

    public string? Message { get; private set; }

    public void Show(string message)
    {
        Message = message;
        Changed?.Invoke();
    }

    public void Dismiss()
    {
        Message = null;
        Changed?.Invoke();
    }
}
