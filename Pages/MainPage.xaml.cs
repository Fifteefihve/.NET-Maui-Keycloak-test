using MauiKeycloakApp.Auth;

namespace MauiKeycloakApp.Pages;

public partial class MainPage : ContentPage
{
    private readonly AuthService _auth;

    public MainPage(AuthService auth)
    {
        InitializeComponent();
        _auth = auth;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Guard: never show this page without a session.
        if (!_auth.IsAuthenticated)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        GreetingLabel.Text = $"Hello, {_auth.DisplayName}!";
        ClaimsLabel.Text = string.Join(Environment.NewLine,
            _auth.CurrentUser!.Claims.Select(c => $"{c.Type}: {c.Value}"));
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _auth.LogoutAsync();
        await Shell.Current.GoToAsync("//login");
    }

    // Example of calling your own API with the user's token:
    //
    // var token = await _auth.GetAccessTokenAsync();
    // using var http = new HttpClient();
    // http.DefaultRequestHeaders.Authorization = new("Bearer", token);
    // var json = await http.GetStringAsync("https://api.example.com/me");
}
