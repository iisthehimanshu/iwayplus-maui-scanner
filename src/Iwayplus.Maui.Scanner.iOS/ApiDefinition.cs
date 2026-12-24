using System;
using Foundation;
using ObjCRuntime;

namespace Iwayplus.Maui.Scanner.Native
{
	delegate void MessageHandler(string json);

	delegate void PermissionHandler(bool granted);

	[BaseType(typeof(NSObject))]
	[DisableDefaultCtor]
	interface IwayplusScannerCore
	{
		[Export("initWithModuleVersion:onMessage:")]
		NativeHandle Constructor(string moduleVersion, MessageHandler onMessage);

		[Export("configure:")]
		void Configure(string configJson);

		[Export("start:")]
		void Start(string stream);

		[Export("stop:")]
		void Stop(string stream);

		[Export("stopAll")]
		void StopAll();

		[Export("getState")]
		string GetState();

		[Export("requestLocationPermission:")]
		void RequestLocationPermission(PermissionHandler completion);

		[Export("speak:")]
		void Speak(string requestJson);

		[Export("stopSpeaking")]
		void StopSpeaking();

		[Export("openSettings")]
		void OpenSettings();
	}
}
