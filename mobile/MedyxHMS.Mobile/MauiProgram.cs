using MedyxHMS.Mobile.Core;

namespace MedyxHMS.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton<IKeyStore, PhoneKeyStore>();
        builder.Services.AddSingleton(s => new MedyxClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }, s.GetRequiredService<IKeyStore>()));
        return builder.Build();
    }
}

/// <summary>Android Keystore or iOS Keychain. A store that cannot be read (after a restore, for example) means signing in again.</summary>
public sealed class PhoneKeyStore : IKeyStore
{
    public async Task<string?> GetAsync(string name)
    {
        try { return await SecureStorage.Default.GetAsync(name); }
        catch (Exception) { SecureStorage.Default.RemoveAll(); return null; }
    }
    public Task SetAsync(string name, string value) => SecureStorage.Default.SetAsync(name, value);
    public void Remove(string name) => SecureStorage.Default.Remove(name);
}

public class App : Application
{
    /// <summary>A phone that was put away for so long asks for the password again.</summary>
    private static readonly TimeSpan AwayLimit = TimeSpan.FromMinutes(15);
    private readonly MedyxClient _client;
    private DateTime? _away;

    public App(MedyxClient client)
    {
        _client = client;
        _client.Ended += () => MainThread.BeginInvokeOnMainThread(() => Show(new SignInPage(_client, "Please sign in again. Your sign-in on this phone has ended.")));
    }

    protected override Window CreateWindow(IActivationState? state)
    {
        // After a restart of the app the password is needed: the key of the device is not a proof of who holds the phone.
        var window = new Window(new NavigationPage(new SignInPage(_client)) { BarBackgroundColor = Look.Dark, BarTextColor = Colors.White });
        window.Stopped += (_, _) => _away = DateTime.UtcNow;
        window.Resumed += async (_, _) =>
        {
            if (_away is { } since && DateTime.UtcNow - since > AwayLimit && window.Page is NavigationPage { RootPage: not SignInPage })
            {
                Show(new SignInPage(_client));
                await _client.SignOutAsync();
            }
            _away = null;
        };
        return window;
    }

    public static void Show(Page page)
    {
        if (Current?.Windows.FirstOrDefault() is { } window) window.Page = new NavigationPage(page) { BarBackgroundColor = Look.Dark, BarTextColor = Colors.White };
    }
}
