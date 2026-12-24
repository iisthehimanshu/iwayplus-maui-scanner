using Foundation;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;
using WebKit;

namespace Iwayplus.Maui.Scanner;

internal sealed class WebBridge : IDisposable
{
	readonly WKWebView _web;
	readonly WKUserContentController _content;
	readonly NSObject _screenReaderObserver;
	readonly NavigationUIDelegate _uiDelegate;
	readonly PageDelegate _pageDelegate;

	public WebBridge(WebView view, Action<string> onCommand, Action onScreenReaderChanged, Action onPageLost)
	{
		var handler = (IWebViewHandler)view.Handler!;
		_web = handler.PlatformView;
		_content = _web.Configuration.UserContentController;

		_uiDelegate = new NavigationUIDelegate(handler);
		_web.UIDelegate = _uiDelegate;
		_pageDelegate = new PageDelegate(handler, onPageLost);
		_web.NavigationDelegate = _pageDelegate;
		_content.AddScriptMessageHandler(new CommandHandler(onCommand), BridgeScript.HostChannelName);
		_content.AddUserScript(new WKUserScript(
			new NSString(HostShim + BridgeScript.Bootstrap), WKUserScriptInjectionTime.AtDocumentStart, true));

		_screenReaderObserver = NSNotificationCenter.DefaultCenter.AddObserver(
			UIView.VoiceOverStatusDidChangeNotification, _ => onScreenReaderChanged());
	}

	const string HostShim =
		"window." + BridgeScript.HostChannelName + " = window.webkit.messageHandlers." + BridgeScript.HostChannelName + ";\n";

	public bool ScreenReaderOn => UIAccessibility.IsVoiceOverRunning;

	public void Run(string script) => _web.EvaluateJavaScript(script, null!);

	public void Dispose()
	{
		NSNotificationCenter.DefaultCenter.RemoveObserver(_screenReaderObserver);
		_content.RemoveScriptMessageHandler(BridgeScript.HostChannelName);
		_content.RemoveAllUserScripts();
	}
}

internal sealed class CommandHandler(Action<string> onCommand) : NSObject, IWKScriptMessageHandler
{
	public void DidReceiveScriptMessage(WKUserContentController controller, WKScriptMessage message)
	{
		if (message.FrameInfo.MainFrame && message.Body is NSString body)
			onCommand(body.ToString());
	}
}

internal sealed class PageDelegate(IWebViewHandler handler, Action onPageLost) : MauiWebViewNavigationDelegate(handler)
{
	[Export("webViewWebContentProcessDidTerminate:")]
	public void PageProcessTerminated(WKWebView webView) => onPageLost();
}

internal sealed class NavigationUIDelegate(IWebViewHandler handler) : MauiWebViewUIDelegate(handler)
{
	public override async void RequestMediaCapturePermission(
		WKWebView webView,
		WKSecurityOrigin origin,
		WKFrameInfo frame,
		WKMediaCaptureType type,
		Action<WKPermissionDecision> decisionHandler)
	{
		if (type != WKMediaCaptureType.Camera
			|| !string.Equals(origin.Host, webView.Url?.Host, StringComparison.OrdinalIgnoreCase))
		{
			decisionHandler(WKPermissionDecision.Prompt);
			return;
		}

		decisionHandler(await IwayplusScanner.RequestCameraPermissionAsync()
			? WKPermissionDecision.Grant
			: WKPermissionDecision.Deny);
	}
}
