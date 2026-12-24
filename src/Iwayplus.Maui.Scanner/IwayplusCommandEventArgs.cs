namespace Iwayplus.Maui.Scanner;

public sealed class IwayplusCommandEventArgs(string name, string json) : EventArgs
{
	public string Name { get; } = name;

	public string Json { get; } = json;

	public bool Handled { get; set; }
}
