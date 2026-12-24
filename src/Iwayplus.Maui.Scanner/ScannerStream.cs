namespace Iwayplus.Maui.Scanner;

public enum ScannerStream
{
	Ble,
	Gps,
	Heading,
	Accel,
}

internal static class ScannerStreams
{
	public static string ToWireName(this ScannerStream stream) => stream switch
	{
		ScannerStream.Ble => "ble",
		ScannerStream.Gps => "gps",
		ScannerStream.Heading => "heading",
		ScannerStream.Accel => "accel",
		_ => throw new ArgumentOutOfRangeException(nameof(stream)),
	};

	public static ScannerStream? FromWireName(string? name) => name switch
	{
		"ble" => ScannerStream.Ble,
		"gps" => ScannerStream.Gps,
		"heading" => ScannerStream.Heading,
		"accel" => ScannerStream.Accel,
		_ => null,
	};
}
