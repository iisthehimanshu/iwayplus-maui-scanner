using Iwayplus.Maui.Scanner;

namespace IwayplusSample;

public partial class MapPage : ContentPage
{
	public MapPage(string url)
	{
		InitializeComponent();
		Map.Url = url;
	}

	async void OnCloseRequested(object? sender, EventArgs args)
	{
		await Navigation.PopAsync();
		Console.WriteLine("Iwayplus map closed");
	}

	void OnCommandReceived(object? sender, IwayplusCommandEventArgs args) =>
		Console.WriteLine($"Iwayplus command {args.Name}: {args.Json}");

	void OnPermissionResult(object? sender, bool granted) =>
		Console.WriteLine($"Iwayplus permissions granted: {granted}");
}
