using Foundation;
using Iwayplus.Maui.Scanner.Native;

namespace Iwayplus.Maui.Scanner;

public static partial class IwayplusScanner
{
	private static partial IScannerBackend CreateBackend()
	{
		string[] required = ["NSBluetoothAlwaysUsageDescription", "NSLocationWhenInUseUsageDescription"];
		var missing = required.Where(key => NSBundle.MainBundle.ObjectForInfoDictionary(key) is null).ToArray();
		if (missing.Length > 0)
			throw new InvalidOperationException(
				$"Add {string.Join(" and ", missing)} to Platforms/iOS/Info.plist to use Iwayplus.Maui.Scanner.");
		return new IosScannerBackend(Emit);
	}

	private static partial Task<bool> RequestPlatformPermissionsAsync() =>
		((IosScannerBackend)Backend).RequestLocationPermissionAsync();
}

internal sealed class IosScannerBackend(Action<string> onEvent) : IScannerBackend
{
	readonly IwayplusScannerCore _core = new(IwayplusScanner.ModuleVersion, json => onEvent(json));

	public Task<bool> RequestLocationPermissionAsync()
	{
		var result = new TaskCompletionSource<bool>();
		_core.RequestLocationPermission(granted => result.TrySetResult(granted));
		return result.Task;
	}

	public void Configure(string configJson) => _core.Configure(configJson);

	public void Start(ScannerStream stream) => _core.Start(stream.ToWireName());

	public void Stop(ScannerStream stream) => _core.Stop(stream.ToWireName());

	public void StopAll() => _core.StopAll();

	public string GetState() => _core.GetState();

	public void Speak(string requestJson) => _core.Speak(requestJson);

	public void StopSpeaking() => _core.StopSpeaking();

	public void OpenSettings() => _core.OpenSettings();
}
