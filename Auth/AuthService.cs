using System.Security.Claims;
using Duende.IdentityModel.OidcClient;

namespace MauiKeycloakApp.Auth;

/// <summary>
/// Handles login, logout, session restore and access-token refresh against Keycloak.
/// Registered as a singleton in MauiProgram.
/// </summary>
public class AuthService
{
    private const string RefreshTokenKey = "auth_refresh_token";
    private const string IdTokenKey = "auth_id_token";

    private readonly OidcClient _oidcClient;

    private string? _accessToken;
    private DateTimeOffset _accessTokenExpiration;
    private string? _refreshToken;
    private string? _idToken;

    public AuthService(OidcClient oidcClient)
    {
        _oidcClient = oidcClient;
    }

    /// <summary>The signed-in user's claims (name, email, sub, ...). Null when signed out.</summary>
    public ClaimsPrincipal? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public string DisplayName =>
        CurrentUser?.FindFirst("name")?.Value
        ?? CurrentUser?.FindFirst("preferred_username")?.Value
        ?? "User";

    /// <summary>Opens the Keycloak login page in the system browser.</summary>
    public async Task<(bool Success, string? Error)> LoginAsync()
    {
        var result = await _oidcClient.LoginAsync(new LoginRequest());

        if (result.IsError)
            return (false, result.Error == "UserCancel" ? null : result.ErrorDescription ?? result.Error);

        CurrentUser = result.User;
        _accessToken = result.AccessToken;
        _accessTokenExpiration = result.AccessTokenExpiration;
        _refreshToken = result.RefreshToken;
        _idToken = result.IdentityToken;
        await PersistTokensAsync();

        return (true, null);
    }

    /// <summary>
    /// Tries to sign the user in silently using a stored refresh token.
    /// Returns false if there is no stored session or it has expired.
    /// </summary>
    public async Task<bool> TryRestoreSessionAsync()
    {
        _refreshToken = await SecureStorage.Default.GetAsync(RefreshTokenKey);
        _idToken = await SecureStorage.Default.GetAsync(IdTokenKey);
        if (string.IsNullOrEmpty(_refreshToken))
            return false;

        if (!await RefreshAsync())
        {
            await ClearSessionAsync();
            return false;
        }

        var userInfo = await _oidcClient.GetUserInfoAsync(_accessToken!);
        if (userInfo.IsError)
        {
            await ClearSessionAsync();
            return false;
        }

        CurrentUser = new ClaimsPrincipal(new ClaimsIdentity(userInfo.Claims, "oidc", "name", "role"));
        return true;
    }

    /// <summary>
    /// Returns a valid access token for calling your APIs (Authorization: Bearer ...),
    /// refreshing it first if it is about to expire. Null if the session is gone.
    /// </summary>
    public async Task<string?> GetAccessTokenAsync()
    {
        if (_accessToken is not null && _accessTokenExpiration > DateTimeOffset.UtcNow.AddMinutes(1))
            return _accessToken;

        return await RefreshAsync() ? _accessToken : null;
    }

    /// <summary>Ends the Keycloak session and clears local tokens.</summary>
    public async Task LogoutAsync()
    {
        try
        {
            // Opens the browser briefly to end the SSO session in Keycloak.
            await _oidcClient.LogoutAsync(new LogoutRequest { IdTokenHint = _idToken });
        }
        catch
        {
            // Ignore browser/network errors; we still clear the local session.
        }

        await ClearSessionAsync();
    }

    private async Task<bool> RefreshAsync()
    {
        if (string.IsNullOrEmpty(_refreshToken))
            return false;

        var result = await _oidcClient.RefreshTokenAsync(_refreshToken);
        if (result.IsError)
            return false;

        _accessToken = result.AccessToken;
        _accessTokenExpiration = result.AccessTokenExpiration;
        _refreshToken = result.RefreshToken ?? _refreshToken;
        _idToken = result.IdentityToken ?? _idToken;
        await PersistTokensAsync();
        return true;
    }

    private async Task PersistTokensAsync()
    {
        if (!string.IsNullOrEmpty(_refreshToken))
            await SecureStorage.Default.SetAsync(RefreshTokenKey, _refreshToken);
        if (!string.IsNullOrEmpty(_idToken))
            await SecureStorage.Default.SetAsync(IdTokenKey, _idToken);
    }

    private Task ClearSessionAsync()
    {
        CurrentUser = null;
        _accessToken = null;
        _refreshToken = null;
        _idToken = null;
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(IdTokenKey);
        return Task.CompletedTask;
    }
}
