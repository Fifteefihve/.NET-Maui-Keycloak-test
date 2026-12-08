using Android.App;
using Android.Content;
using Android.Content.PM;
using MauiKeycloakApp.Auth;

namespace MauiKeycloakApp;

[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true,
    Theme = "@style/Maui.MainTheme.NoActionBar")]
[IntentFilter(new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = AuthConfig.CallbackScheme)]
public class WebAuthenticationCallbackActivity : WebAuthenticatorCallbackActivity
{
}