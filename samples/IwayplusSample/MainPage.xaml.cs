using System.Text.Json;
using Iwayplus.Maui.Scanner;

namespace IwayplusSample;

public partial class MainPage : ContentPage
{
	const string DefaultUrl = "https://maps.iwayplus.in/iwaymaps/";

	readonly SortedDictionary<string, (int Count, string Latest)> _events = [];
	bool _scanning;

	public MainPage()
	{
		InitializeComponent();
		PageUrl.Text = Preferences.Get("url", DefaultUrl);
		Venue.Text = Preferences.Get("venue", "");
		ApiKey.Text = Preferences.Get("apiKey", "");
	}

	async void OnOpenMap(object? sender, EventArgs args)
	{
		var url = string.IsNullOrWhiteSpace(PageUrl.Text) ? DefaultUrl : PageUrl.Text.Trim();
		var venue = Venue.Text?.Trim() ?? "";
		var apiKey = ApiKey.Text?.Trim() ?? "";
		Preferences.Set("url", url);
		Preferences.Set("venue", venue);
		Preferences.Set("apiKey", apiKey);

		await StopSensorsAsync();
		await Navigation.PushAsync(new MapPage(
			$"{url}?venueName={Uri.EscapeDataString(venue)}&apiKey={Uri.EscapeDataString(apiKey)}"));
	}

	async void OnToggleSensors(object? sender, EventArgs args)
	{
		if (_scanning)
		{
			await StopSensorsAsync();
			return;
		}

		if (!await IwayplusScanner.RequestPermissionsAsync())
		{
			Readings.Text = "Bluetooth and location permissions are needed.";
			return;
		}

		_events.Clear();
		_scanning = true;
		SensorButton.Text = "Stop sensors";
		IwayplusScanner.EventReceived += OnEvent;
		await IwayplusScanner.StartAsync(
			ScannerStream.Ble, ScannerStream.Gps, ScannerStream.Heading, ScannerStream.Accel);
	}

	async Task StopSensorsAsync()
	{
		if (!_scanning)
			return;
		_scanning = false;
		SensorButton.Text = "Start sensors";
		IwayplusScanner.EventReceived -= OnEvent;
		await IwayplusScanner.StopAllAsync();
	}

	void OnEvent(string json)
	{
		using var envelope = JsonDocument.Parse(json);
		var type = envelope.RootElement.GetProperty("type").GetString() ?? "";
		var payload = envelope.RootElement.GetProperty("payload").GetRawText();
		var count = _events.TryGetValue(type, out var seen) ? seen.Count + 1 : 1;
		_events[type] = (count, payload.Length > 160 ? payload[..160] + "…" : payload);
		Readings.Text = string.Join("\n\n", _events.Select(e => $"{e.Key} × {e.Value.Count}\n{e.Value.Latest}"));
	}
}
