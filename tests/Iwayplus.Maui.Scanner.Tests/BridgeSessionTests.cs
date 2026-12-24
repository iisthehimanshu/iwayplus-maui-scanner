using System.Text.Json;
using Xunit;

namespace Iwayplus.Maui.Scanner.Tests;

public class BridgeSessionTests
{
	sealed class FakeScanner : IScannerBackend
	{
		public List<string> Calls { get; } = [];

		public List<string> Take()
		{
			var calls = Calls.ToList();
			Calls.Clear();
			return calls;
		}

		public void Configure(string configJson) => Calls.Add($"configure {configJson}");
		public void Start(ScannerStream stream) => Calls.Add($"start {stream}");
		public void Stop(ScannerStream stream) => Calls.Add($"stop {stream}");
		public void StopAll() => Calls.Add("stopAll");
		public string GetState() { Calls.Add("getState"); return "{}"; }
		public void Speak(string requestJson) => Calls.Add($"speak {requestJson}");
		public void StopSpeaking() => Calls.Add("stopSpeaking");
		public void OpenSettings() => Calls.Add("openSettings");
	}

	readonly FakeScanner _scanner = new();

	[Fact]
	public void StreamsAskedForWhileHiddenStartOnlyWhenShown()
	{
		var session = new BridgeSession(_scanner);
		session.Handle("""{"cmd":"start","streams":["ble","gps"]}""");
		Assert.Empty(_scanner.Take());

		session.SetActive(true);
		Assert.Equal(["start Ble", "start Gps"], _scanner.Take());
	}

	[Fact]
	public void BackgroundingStopsAndForegroundingRestoresStreams()
	{
		var session = new BridgeSession(_scanner);
		session.SetActive(true);
		session.Handle("""{"cmd":"start","streams":["ble","heading"]}""");
		session.Handle("""{"cmd":"stop","streams":["heading"]}""");
		_scanner.Take();

		session.SetActive(false);
		Assert.Equal(["stop Ble", "stopSpeaking"], _scanner.Take());
		session.SetActive(false);
		Assert.Empty(_scanner.Take());

		session.SetActive(true);
		Assert.Equal(["start Ble"], _scanner.Take());
	}

	[Fact]
	public void StopAllForgetsStreams()
	{
		var session = new BridgeSession(_scanner);
		session.SetActive(true);
		session.Handle("""{"cmd":"start","streams":["ble"]}""");
		session.Handle("""{"cmd":"stopAll"}""");
		_scanner.Take();

		session.SetActive(false);
		session.SetActive(true);
		Assert.Equal(["stopSpeaking"], _scanner.Take());
	}

	[Fact]
	public void GrantedPermissionRestartsRequestedStreams()
	{
		var session = new BridgeSession(_scanner);
		session.SetActive(true);
		session.Handle("""{"cmd":"start","streams":["ble"]}""");
		_scanner.Take();

		session.RestartStreams();
		Assert.Equal(["start Ble", "getState"], _scanner.Take());
	}

	[Fact]
	public void ReadyAppliesConfigThenReportsState()
	{
		var ready = 0;
		var session = new BridgeSession(_scanner)
		{
			Config = new ScannerConfig { GpsIntervalMs = 2000, HeadingFilterDeg = 1.5 },
			Ready = () => ready++,
		};
		session.Handle("""{"cmd":"ready"}""");
		Assert.Equal(["""configure {"gpsIntervalMs":2000,"headingFilterDeg":1.5}""", "getState"], _scanner.Take());
		Assert.Equal(1, ready);
	}

	[Fact]
	public void SpeakPassesTheRequestWithoutTheCommandName()
	{
		new BridgeSession(_scanner).Handle("""{"cmd":"speak","id":"sdk-1","text":"Turn left","rate":1}""");
		Assert.Equal(["""speak {"id":"sdk-1","text":"Turn left","rate":1}"""], _scanner.Take());
	}

	[Theory]
	[InlineData(true, 0)]
	[InlineData(false, 1)]
	public void HostCanTakeOverOpenSettings(bool handled, int opened)
	{
		var session = new BridgeSession(_scanner) { HostCommand = (_, _) => handled };
		session.Handle("""{"cmd":"openSettings"}""");
		Assert.Equal(opened, _scanner.Take().Count(call => call == "openSettings"));
	}

	[Fact]
	public void UnknownCommandsReachTheHostUnchanged()
	{
		var received = new List<(string, string)>();
		var closed = 0;
		var session = new BridgeSession(_scanner)
		{
			HostCommand = (name, json) => { received.Add((name, json)); return true; },
			Close = () => closed++,
		};
		session.Handle("""{"cmd":"share","url":"https://x"}""");
		session.Handle("""{"cmd":"close"}""");
		Assert.Equal([("share", """{"cmd":"share","url":"https://x"}""")], received);
		Assert.Equal(1, closed);
	}

	[Theory]
	[InlineData("not json")]
	[InlineData("")]
	[InlineData("[1]")]
	[InlineData("null")]
	[InlineData("""{"cmd":5}""")]
	[InlineData("""{"cmd":"start","streams":"ble"}""")]
	[InlineData("""{"cmd":"start","streams":["wifi",7,null]}""")]
	public void MalformedMessagesAreIgnored(string message)
	{
		var session = new BridgeSession(_scanner);
		session.SetActive(true);
		session.Handle(message);
		Assert.Empty(_scanner.Take());
	}

	[Fact]
	public void RelayedJsonSurvivesTheJavaScriptLiteral()
	{
		var json = "{\"name\":\"IW\\\"a\\\\b\u2028\u2029 é\"}";
		var statement = BridgeScript.Relay(json);
		Assert.DoesNotContain('\u2028', statement);
		Assert.DoesNotContain('\u2029', statement);
		var start = statement.IndexOf('(') + 1;
		var literal = statement[start..statement.LastIndexOf(')')];
		Assert.Equal(json, JsonSerializer.Deserialize<string>(literal));
	}
}
