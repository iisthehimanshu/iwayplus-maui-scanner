namespace Iwayplus.Maui.Scanner;

public class IwayplusNavigation : ContentView
{
	public static readonly BindableProperty UrlProperty = BindableProperty.Create(
		nameof(Url), typeof(string), typeof(IwayplusNavigation),
		propertyChanged: (view, _, _) => ((IwayplusNavigation)view).Load());

	public static readonly BindableProperty ConfigProperty = BindableProperty.Create(
		nameof(Config), typeof(ScannerConfig), typeof(IwayplusNavigation),
		propertyChanged: (view, _, value) =>
		{
			if (((IwayplusNavigation)view)._session is { } session)
				session.Config = (ScannerConfig?)value;
		});

	public static readonly BindableProperty AutoRequestPermissionsProperty = BindableProperty.Create(
		nameof(AutoRequestPermissions), typeof(bool), typeof(IwayplusNavigation), true);

	readonly WebView _web = new();
	WebBridge? _bridge;
	BridgeSession? _session;
	Window? _window;
	bool _foreground = true;

	public IwayplusNavigation()
	{
		_web.HandlerChanged += (_, _) => Attach();
		_web.HandlerChanging += (_, args) =>
		{
			if (args.OldHandler is not null)
				Detach();
		};
		_web.Navigated += (_, _) => _bridge?.Run(BridgeScript.Bootstrap);
		Loaded += (_, _) =>
		{
			WatchWindow(Window);
			UpdateActive();
		};
		Unloaded += (_, _) =>
		{
			WatchWindow(null);
			UpdateActive();
		};
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		Content = _web;
	}

	public event EventHandler? CloseRequested;

	public event EventHandler<IwayplusCommandEventArgs>? CommandReceived;

	public event EventHandler<bool>? PermissionResult;

	public string? Url
	{
		get => (string?)GetValue(UrlProperty);
		set => SetValue(UrlProperty, value);
	}

	public ScannerConfig? Config
	{
		get => (ScannerConfig?)GetValue(ConfigProperty);
		set => SetValue(ConfigProperty, value);
	}

	public bool AutoRequestPermissions
	{
		get => (bool)GetValue(AutoRequestPermissionsProperty);
		set => SetValue(AutoRequestPermissionsProperty, value);
	}

	public void Reload() => _web.Reload();

	public void StopScanning() => _session?.StopScanning();

	void Attach()
	{
		if (_web.Handler is null || _bridge is not null)
			return;

		_session = new BridgeSession(IwayplusScanner.Backend)
		{
			Config = Config,
			Ready = ReportScreenReader,
			Close = () => CloseRequested?.Invoke(this, EventArgs.Empty),
			HostCommand = RaiseCommand,
		};
		_bridge = new WebBridge(_web, _session.Handle, ReportScreenReader, RecoverPage);
		IwayplusScanner.EventReceived += Relay;
		UpdateActive();
		Load();

		if (AutoRequestPermissions)
			_ = RequestPermissionsAsync();
	}

	void Detach()
	{
		IwayplusScanner.EventReceived -= Relay;
		_session?.End();
		_session = null;
		_bridge?.Dispose();
		_bridge = null;
	}

	async Task RequestPermissionsAsync()
	{
		var granted = await IwayplusScanner.RequestPermissionsAsync();
		if (granted)
			_session?.RestartStreams();
		PermissionResult?.Invoke(this, granted);
	}

	void Load()
	{
		if (_bridge is not null && !string.IsNullOrEmpty(Url))
			_web.Source = new UrlWebViewSource { Url = Url };
	}

	void RecoverPage()
	{
		StopScanning();
		Load();
	}

	void Relay(string json) => _bridge?.Run(BridgeScript.Relay(json));

	void ReportScreenReader()
	{
		if (_bridge is { } bridge)
			bridge.Run(BridgeScript.ScreenReader(bridge.ScreenReaderOn));
	}

	bool RaiseCommand(string name, string json)
	{
		var args = new IwayplusCommandEventArgs(name, json);
		CommandReceived?.Invoke(this, args);
		return args.Handled;
	}

	void WatchWindow(Window? window)
	{
		if (_window is not null)
		{
			_window.Stopped -= OnStopped;
			_window.Resumed -= OnResumed;
			_window.Destroying -= OnDestroying;
		}
		_window = window;
		_foreground = true;
		if (_window is not null)
		{
			_window.Stopped += OnStopped;
			_window.Resumed += OnResumed;
			_window.Destroying += OnDestroying;
		}
	}

	void OnStopped(object? sender, EventArgs args)
	{
		_foreground = false;
		UpdateActive();
	}

	void OnResumed(object? sender, EventArgs args)
	{
		_foreground = true;
		UpdateActive();
	}

	void OnDestroying(object? sender, EventArgs args) => _web.Handler?.DisconnectHandler();

	void UpdateActive() => _session?.SetActive(IsLoaded && _foreground);
}
