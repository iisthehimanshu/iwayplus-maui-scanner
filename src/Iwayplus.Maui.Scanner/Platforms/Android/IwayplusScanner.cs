using Android;
using Iwayplus.Maui.Scanner.Native;

namespace Iwayplus.Maui.Scanner;

public static partial class IwayplusScanner
{
	private static partial IScannerBackend CreateBackend() => new AndroidScannerBackend(Emit);

	private static async partial Task<bool> RequestPlatformPermissionsAsync() =>
		await Permissions.RequestAsync<ScannerPermission>() == PermissionStatus.Granted;
}

internal sealed class ScannerPermission : Permissions.BasePlatformPermission
{
	public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
		OperatingSystem.IsAndroidVersionAtLeast(31)
			?
			[
				(Manifest.Permission.AccessFineLocation, true),
				(Manifest.Permission.AccessCoarseLocation, true),
				(Manifest.Permission.BluetoothScan, true),
				(Manifest.Permission.BluetoothConnect, true),
			]
			:
			[
				(Manifest.Permission.AccessFineLocation, true),
				(Manifest.Permission.AccessCoarseLocation, true),
			];
}

internal sealed class MessageListener(Action<string> onMessage) : Java.Lang.Object, IIwayplusMessageListener
{
	public void OnMessage(string json) => onMessage(json);
}

internal sealed class AndroidScannerBackend(Action<string> onEvent) : IScannerBackend
{
	readonly IwayplusScannerCore _core = new(
		global::Android.App.Application.Context, IwayplusScanner.ModuleVersion, new MessageListener(onEvent));

	public void Configure(string configJson) => _core.Configure(configJson);

	public void Start(ScannerStream stream) => _core.Start(stream.ToWireName());

	public void Stop(ScannerStream stream) => _core.Stop(stream.ToWireName());

	public void StopAll() => _core.StopAll();

	public string GetState() => _core.PublishState();

	public void Speak(string requestJson) => _core.Speak(requestJson);

	public void StopSpeaking() => _core.StopSpeaking();

	public void OpenSettings() => _core.OpenSettings();
}
