#if !ANDROID && !IOS
namespace Iwayplus.Maui.Scanner;

public static partial class IwayplusScanner
{
	private static partial IScannerBackend CreateBackend() =>
		throw new PlatformNotSupportedException("Iwayplus.Maui.Scanner does not support this platform.");

	private static partial Task<bool> RequestPlatformPermissionsAsync() => Task.FromResult(false);
}

internal sealed class WebBridge : IDisposable
{
	public WebBridge(WebView view, Action<string> onCommand, Action onScreenReaderChanged, Action onPageLost) =>
		throw new PlatformNotSupportedException("Iwayplus.Maui.Scanner does not support this platform.");

	public bool ScreenReaderOn => false;

	public void Run(string script) { }

	public void Dispose() { }
}
#endif
