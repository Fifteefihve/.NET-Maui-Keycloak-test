using Duende.IdentityModel.OidcClient;
using MauiKeycloakApp.Auth;
using MauiKeycloakApp.Pages;
using Microsoft.Extensions.Logging;

namespace MauiKeycloakApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Authentication
        builder.Services.AddSingleton(new OidcClient(new OidcClientOptions
        {
            Authority = AuthConfig.Authority,
            ClientId = AuthConfig.ClientId,
            Scope = AuthConfig.Scope,
            RedirectUri = AuthConfig.RedirectUri,
            PostLogoutRedirectUri = AuthConfig.RedirectUri,
            Browser = new WebAuthenticatorBrowser(),
            Policy = new Policy
            {
                Discovery = { RequireHttps = AuthConfig.RequireHttps }
            }
        }));
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
