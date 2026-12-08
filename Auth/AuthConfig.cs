namespace MauiKeycloakApp.Auth;

/// <summary>
/// Keycloak / OpenID Connect settings. Change these to match your Keycloak realm and client.
/// </summary>
public static class AuthConfig
{
    // Base URL of your realm: https://{host}/realms/{realm}
    // Android emulator tip: "localhost" on your PC is "10.0.2.2" inside the emulator.
    public const string Authority = "https://172.19.80.1:8080/realms/myrealm";
    public const bool RequireHttps = false;
    //public const string Authority = "https://keycloak.example.com/realms/myrealm";

    // Client ID of a *public* client in Keycloak (Client authentication = OFF, Standard flow = ON).
    public const string ClientId = "maui-app";

    // Custom URL scheme the browser redirects back to. Must be unique to your app and
    // listed in Keycloak under "Valid redirect URIs" and "Valid post logout redirect URIs".
    public const string CallbackScheme = "mauikeycloakapp";
    public const string RedirectUri = CallbackScheme + "://callback";

    // "offline_access" is optional; it gives a long-lived refresh token so users stay signed in.
    public const string Scope = "openid profile email offline_access";

    // Set to false ONLY for local development against an http:// Keycloak.
    //public const bool RequireHttps = true;
}
