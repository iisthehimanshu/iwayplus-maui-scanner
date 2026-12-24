using System.Reflection;
using System.Text.Json;

namespace Iwayplus.Maui.Scanner;

public static partial class IwayplusScanner
{
	static readonly Lazy<IScannerBackend> LazyBackend = new(CreateBackend);

	public static event Action<string>? EventReceived;

	internal static IScannerBackend Backend => LazyBackend.Value;

	internal static string ModuleVersion { get; } =
		(typeof(IwayplusScanner).Assembly
			.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown")
		.Split('+')[0];

	public static Task ConfigureAsync(ScannerConfig config) =>
		MainThread.InvokeOnMainThreadAsync(() => Backend.Configure(config.ToJson()));

	public static Task StartAsync(params ScannerStream[] streams) =>
		MainThread.InvokeOnMainThreadAsync(() =>
		{
			foreach (var stream in streams)
				Backend.Start(stream);
		});

	public static Task StopAsync(params ScannerStream[] streams) =>
		MainThread.InvokeOnMainThreadAsync(() =>
		{
			foreach (var stream in streams)
				Backend.Stop(stream);
		});

	public static Task StopAllAsync() =>
		MainThread.InvokeOnMainThreadAsync(() => Backend.StopAll());

	public static Task<AdapterState> GetStateAsync() =>
		MainThread.InvokeOnMainThreadAsync(() =>
			JsonSerializer.Deserialize(Backend.GetState(), ScannerJson.Default.AdapterState) ?? new AdapterState());

	public static Task OpenSettingsAsync() =>
		MainThread.InvokeOnMainThreadAsync(() => Backend.OpenSettings());

	public static Task<bool> RequestPermissionsAsync() =>
		MainThread.InvokeOnMainThreadAsync(RequestPlatformPermissionsAsync);

	internal static async Task<bool> RequestCameraPermissionAsync()
	{
		try
		{
			return await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.Camera>)
				== PermissionStatus.Granted;
		}
		catch (PermissionException)
		{
			return false;
		}
	}

	static void Emit(string json) => EventReceived?.Invoke(json);

	private static partial IScannerBackend CreateBackend();

	private static partial Task<bool> RequestPlatformPermissionsAsync();
}
