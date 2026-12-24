using System.Text.Json;
using System.Text.Json.Nodes;

namespace Iwayplus.Maui.Scanner;

internal sealed class BridgeSession(IScannerBackend scanner)
{
	readonly HashSet<ScannerStream> _requested = [];
	bool _active;

	public ScannerConfig? Config { get; set; }

	public Action? Ready { get; init; }

	public Action? Close { get; init; }

	public Func<string, string, bool>? HostCommand { get; init; }

	public void SetActive(bool active)
	{
		if (_active == active)
			return;
		_active = active;
		foreach (var stream in _requested)
		{
			if (active)
				scanner.Start(stream);
			else
				scanner.Stop(stream);
		}
		if (!active)
			scanner.StopSpeaking();
	}

	public void RestartStreams()
	{
		if (!_active)
			return;
		foreach (var stream in _requested)
			scanner.Start(stream);
		scanner.GetState();
	}

	public void StopScanning()
	{
		_requested.Clear();
		scanner.StopAll();
	}

	public void End()
	{
		StopScanning();
		scanner.StopSpeaking();
	}

	public void Handle(string message)
	{
		JsonObject? command;
		try
		{
			command = JsonNode.Parse(message) as JsonObject;
		}
		catch (JsonException)
		{
			return;
		}

		if (command is null || AsString(command["cmd"]) is not { } name)
			return;

		switch (name)
		{
			case "ready":
				if (Config is { } config)
					scanner.Configure(config.ToJson());
				scanner.GetState();
				Ready?.Invoke();
				break;
			case "configure":
				if (command["config"] is JsonObject pageConfig)
					scanner.Configure(pageConfig.ToJsonString());
				break;
			case "start":
				foreach (var stream in StreamsOf(command))
				{
					_requested.Add(stream);
					if (_active)
						scanner.Start(stream);
				}
				break;
			case "stop":
				foreach (var stream in StreamsOf(command))
				{
					_requested.Remove(stream);
					scanner.Stop(stream);
				}
				break;
			case "stopAll":
				StopScanning();
				break;
			case "getState":
				scanner.GetState();
				break;
			case "openSettings":
				if (HostCommand?.Invoke(name, message) != true)
					scanner.OpenSettings();
				break;
			case "speak":
				command.Remove("cmd");
				scanner.Speak(command.ToJsonString());
				break;
			case "stopSpeaking":
				scanner.StopSpeaking();
				break;
			case "close":
				Close?.Invoke();
				break;
			default:
				HostCommand?.Invoke(name, message);
				break;
		}
	}

	static List<ScannerStream> StreamsOf(JsonObject command)
	{
		var streams = new List<ScannerStream>();
		if (command["streams"] is JsonArray names)
		{
			foreach (var name in names)
			{
				if (ScannerStreams.FromWireName(AsString(name)) is { } stream)
					streams.Add(stream);
			}
		}
		return streams;
	}

	static string? AsString(JsonNode? node) =>
		node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
}
