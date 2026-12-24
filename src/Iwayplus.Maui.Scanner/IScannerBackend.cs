namespace Iwayplus.Maui.Scanner;

internal interface IScannerBackend
{
	void Configure(string configJson);
	void Start(ScannerStream stream);
	void Stop(ScannerStream stream);
	void StopAll();
	string GetState();
	void Speak(string requestJson);
	void StopSpeaking();
	void OpenSettings();
}
