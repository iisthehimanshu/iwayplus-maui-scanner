using Android.Content;
using Android.Views.Accessibility;
using Android.Webkit;
using AndroidX.WebKit;
using Iwayplus.Maui.Scanner.Native;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Action = System.Action;
using AWebView = Android.Webkit.WebView;
using WebView = Microsoft.Maui.Controls.WebView;

namespace Iwayplus.Maui.Scanner;

internal sealed class WebBridge : IDisposable
{
	readonly AWebView _web;
	readonly AccessibilityManager? _accessibility;
	readonly TouchExplorationListener _screenReaderListener;

	public WebBridge(WebView view, Action<string> onCommand, Action onScreenReaderChanged, Action onPageLost)
	{
		var handler = (IWebViewHandler)view.Handler!;
		_web = handler.PlatformView;

		_web.Settings.MediaPlaybackRequiresUserGesture = false;
		_web.SetWebChromeClient(new NavigationChromeClient(handler));
		_web.AddJavascriptInterface(new WebHostChannel(new MessageListener(onCommand)), BridgeScript.HostChannelName);
		if (WebViewFeature.IsFeatureSupported(WebViewFeature.DocumentStartScript))
			WebViewCompat.AddDocumentStartJavaScript(_web, BridgeScript.Bootstrap, ["*"]);

		_accessibility = (AccessibilityManager?)_web.Context?.GetSystemService(Context.AccessibilityService);
		_screenReaderListener = new TouchExplorationListener(onScreenReaderChanged);
		_accessibility?.AddTouchExplorationStateChangeListener(_screenReaderListener);
	}

	public bool ScreenReaderOn => _accessibility?.IsTouchExplorationEnabled ?? false;

	public void Run(string script) => _web.EvaluateJavascript(script, null);

	public void Dispose()
	{
		_accessibility?.RemoveTouchExplorationStateChangeListener(_screenReaderListener);
		_web.RemoveJavascriptInterface(BridgeScript.HostChannelName);
	}
}

internal sealed class TouchExplorationListener(Action onChanged)
	: Java.Lang.Object, AccessibilityManager.ITouchExplorationStateChangeListener
{
	public void OnTouchExplorationStateChanged(bool enabled) => onChanged();
}

internal sealed class NavigationChromeClient(IWebViewHandler handler) : MauiWebChromeClient(handler)
{
	readonly WeakReference<AWebView> _web = new(handler.PlatformView);

	public override async void OnPermissionRequest(PermissionRequest? request)
	{
		if (request is null)
			return;

		var cameraOnly = request.GetResources() is { Length: > 0 } resources
			&& resources.All(resource => resource == PermissionRequest.ResourceVideoCapture);
		var allowed = cameraOnly && IsPageHost(request.Origin?.Host)
			&& await IwayplusScanner.RequestCameraPermissionAsync();

		if (allowed)
			request.Grant([PermissionRequest.ResourceVideoCapture]);
		else
			request.Deny();
	}

	public override void OnGeolocationPermissionsShowPrompt(string? origin, GeolocationPermissions.ICallback? callback) =>
		callback?.Invoke(origin, IsPageHost(global::Android.Net.Uri.Parse(origin)?.Host), false);

	bool IsPageHost(string? host) =>
		host is not null
		&& _web.TryGetTarget(out var web)
		&& web.Url is { } url
		&& string.Equals(global::Android.Net.Uri.Parse(url)?.Host, host, StringComparison.OrdinalIgnoreCase);
}
