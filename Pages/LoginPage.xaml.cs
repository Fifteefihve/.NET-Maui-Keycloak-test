using MauiKeycloakApp.Auth;

namespace MauiKeycloakApp.Pages;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth;
    private bool _triedRestore;

    public LoginPage(AuthService auth)
    {
        InitializeComponent();
        _auth = auth;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // On first launch, try to sign in silently with a saved refresh token.
        if (_triedRestore) return;
        _triedRestore = true;

        SetBusy(true);
        try
        {
            if (await _auth.TryRestoreSessionAsync())
                await Shell.Current.GoToAsync("//main");
        }
        catch
        {
            // Network down, Keycloak unreachable, etc. → just show the login button.
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        SetBusy(true);

        try
        {
            var (success, error) = await _auth.LoginAsync();
            if (success)
            {
                await Shell.Current.GoToAsync("//main");
            }
            else if (error is not null)
            {
                ShowError(error);
            }
        }
        catch (Exception ex)
        {
            ShowError($"Could not reach the login server: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = Busy.IsVisible = busy;
        LoginButton.IsEnabled = !busy;
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
