# MauiKeycloakApp

A .NET MAUI starter app with Keycloak login. The login page opens Keycloak's own sign-in page in the system browser (OpenID Connect, Authorization Code + PKCE). If the user signs in successfully they land on the main page; otherwise they stay on the login page.

Targets: Android, iOS, Mac Catalyst (.NET 10).

## 1. Set up Keycloak

In the Keycloak admin console, in your realm:

1. **Clients → Create client**
   - Client type: `OpenID Connect`
   - Client ID: `maui-app`
2. **Capability config**
   - Client authentication: **Off** (mobile apps are public clients; never put a client secret in an app)
   - Standard flow: **On**, Direct access grants: Off
3. **Login settings**
   - Valid redirect URIs: `mauikeycloakapp://callback`
   - Valid post logout redirect URIs: `mauikeycloakapp://callback`
4. **Advanced → Proof Key for Code Exchange Code Challenge Method:** `S256`
5. Create a test user (Users → Add user → Credentials → set password, Temporary: off).

## 2. Configure the app

Edit `Auth/AuthConfig.cs`:

| Setting | Example |
|---|---|
| `Authority` | `https://keycloak.example.com/realms/myrealm` |
| `ClientId` | `maui-app` |
| `CallbackScheme` | `mauikeycloakapp` |

If you change `CallbackScheme`, also change it in `Platforms/iOS/Info.plist` and `Platforms/MacCatalyst/Info.plist` (Android picks it up from `AuthConfig` automatically), and in Keycloak's redirect URIs.

### Local Keycloak (Docker) for development

```bash
docker run -p 8080:8080 -e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
  quay.io/keycloak/keycloak start-dev
```

Then:
- Android emulator: `Authority = "http://10.0.2.2:8080/realms/myrealm"` (`localhost` inside the emulator is the emulator itself)
- iOS simulator / Mac: `http://localhost:8080/realms/myrealm`
- Set `RequireHttps = false` in `AuthConfig.cs`
- Android: add `android:usesCleartextTraffic="true"` to `<application>` in `AndroidManifest.xml`

Revert all three before shipping.

## 3. Run

```bash
dotnet workload install maui     # once
dotnet build -t:Run -f net10.0-android
```

Or open the folder in Visual Studio / Rider and pick a target.

## How it works

```
LoginPage ──tap──▶ AuthService.LoginAsync()
                     │  OidcClient builds the authorize URL (PKCE)
                     ▼
              WebAuthenticatorBrowser ──▶ system browser ──▶ Keycloak login page
                                                         │ user signs in
              mauikeycloakapp://callback?code=… ◀────────┘
                     │  OidcClient exchanges code for tokens, validates id_token
                     ▼
              Shell.GoToAsync("//main") ──▶ MainPage
```

| File | Purpose |
|---|---|
| `Auth/AuthConfig.cs` | Keycloak URL, client ID, redirect scheme |
| `Auth/AuthService.cs` | Login, logout, silent session restore, access-token refresh |
| `Auth/WebAuthenticatorBrowser.cs` | Connects OidcClient to MAUI's `WebAuthenticator` |
| `Pages/LoginPage` | Sign-in button; tries silent restore on startup |
| `Pages/MainPage` | Protected page; shows user claims and a sign-out button |
| `Platforms/Android/WebAuthenticationCallbackActivity.cs` | Catches the redirect on Android |

**Staying signed in:** the refresh token is stored in `SecureStorage` (Keychain / Android Keystore). On the next launch `LoginPage` uses it to sign in silently. Requesting `offline_access` makes this last longer; remove it from `Scope` if you want users to log in every time.

**Calling your API:** use `await authService.GetAccessTokenAsync()` and send it as `Authorization: Bearer <token>`. It refreshes the token automatically when it's about to expire.

## Expanding the app

- Add pages: create a `ContentPage`, register it in `MauiProgram.cs`, then add it to `AppShell.xaml` (e.g. replace the `main` `ShellContent` with a `TabBar` holding several tabs).
- Any page that needs the user takes `AuthService` in its constructor (dependency injection).
- Roles: Keycloak puts realm roles in the access token (`realm_access.roles`). To get them as claims in `CurrentUser`, add a "User Realm Role" mapper to the client with "Add to userinfo" and "Add to ID token" on.
- MVVM: if you prefer ViewModels, add `CommunityToolkit.Mvvm` and move the page logic into ViewModels.

## Windows

MAUI's `WebAuthenticator` does not support Windows, so the Windows target is left out. To add it, use a community library such as `WinUIEx` (`WebAuthenticator.AuthenticateAsync`) inside `WebAuthenticatorBrowser` behind `#if WINDOWS`, and register the protocol in `Package.appxmanifest`.
