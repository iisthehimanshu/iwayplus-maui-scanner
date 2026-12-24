using System.Text.Json;
using System.Text.Json.Serialization;

namespace Iwayplus.Maui.Scanner;

public sealed record ScannerConfig
{
	public int? FlushIntervalMs { get; init; }
	public int? RestartIntervalMs { get; init; }
	public int? TimeoutMs { get; init; }
	public int? GpsIntervalMs { get; init; }
	public double? GpsDistanceFilterM { get; init; }
	public int? GpsNoFixTimeoutMs { get; init; }
	public int? GpsBackoffIntervalMs { get; init; }
	public double? GpsGoodAccuracyM { get; init; }
	public double? HeadingFilterDeg { get; init; }
	public int? MaxBufferedReadings { get; init; }
	public int? AccelIntervalMs { get; init; }
	public int? AccelFlushIntervalMs { get; init; }

	internal string ToJson() => JsonSerializer.Serialize(this, ScannerJson.Default.ScannerConfig);
}

public sealed record AdapterState
{
	public string Bluetooth { get; init; } = "unknown";
	public string Location { get; init; } = "unknown";
	public AdapterPermissions Permissions { get; init; } = new();
	public ActiveStreams Scanning { get; init; } = new();
}

public sealed record AdapterPermissions
{
	public bool Bluetooth { get; init; }
	public bool Location { get; init; }
}

public sealed record ActiveStreams
{
	public bool Ble { get; init; }
	public bool Gps { get; init; }
	public bool Heading { get; init; }
	public bool Accel { get; init; }
}

[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ScannerConfig))]
[JsonSerializable(typeof(AdapterState))]
internal sealed partial class ScannerJson : JsonSerializerContext;
