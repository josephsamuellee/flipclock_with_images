namespace FlipClockScreensaver;

internal sealed class ScreensaverApplicationContext : ApplicationContext
{
    private readonly IReadOnlyList<ScreensaverForm> _forms;
    private bool _isExiting;

    public ScreensaverApplicationContext(IReadOnlyList<ScreensaverForm> forms)
    {
        _forms = forms;

        foreach (var form in forms)
        {
            form.ExitRequested += OnExitRequested;
            form.FormClosed += OnFormClosed;
            form.Show();
        }
    }

    private void OnExitRequested(object? sender, EventArgs e)
    {
        ExitAllForms();
    }

    private void OnFormClosed(object? sender, FormClosedEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        if (_forms.All(form => form.IsDisposed))
        {
            ExitThread();
        }
    }

    private void ExitAllForms()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;

        foreach (var form in _forms)
        {
            if (!form.IsDisposed)
            {
                form.Close();
            }
        }

        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var form in _forms)
            {
                form.ExitRequested -= OnExitRequested;
                form.FormClosed -= OnFormClosed;
                form.Dispose();
            }
        }

        base.Dispose(disposing);
    }
}
