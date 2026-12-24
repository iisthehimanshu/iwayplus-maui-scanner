namespace IwayplusSample;

public partial class App : Application
{
	public App() => InitializeComponent();

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var pages = new NavigationPage(new MainPage());
		if (Environment.GetEnvironmentVariable("IWAYPLUS_MAP_URL") is { Length: > 0 } url)
			_ = pages.PushAsync(new MapPage(url));
		return new Window(pages);
	}
}
