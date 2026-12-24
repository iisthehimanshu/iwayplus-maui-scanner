using System.Text.Encodings.Web;
using System.Text.Json;

namespace Iwayplus.Maui.Scanner;

internal static class BridgeScript
{
	public const string HostChannelName = "IwayplusScannerHost";

	public const string Bootstrap = """
		(function () {
		  if (window.__iwayplusScanner) return;
		  var queue = [];
		  var handler = null;
		  window.__iwayplusScanner = {
		    available: true,
		    protocolVersion: 1,
		    streams: ['ble', 'gps', 'heading', 'accel'],
		    screenReader: null,
		    set onEvent(fn) {
		      handler = fn;
		      if (typeof fn === 'function') {
		        var pending = queue;
		        queue = [];
		        for (var i = 0; i < pending.length; i++) {
		          try { fn(pending[i]); } catch (e) {}
		        }
		      }
		    },
		    get onEvent() { return handler; },
		    __receive: function (json) {
		      var event;
		      try {
		        event = JSON.parse(json);
		      } catch (e) {
		        return;
		      }
		      if (event && event.type === 'speech') {
		        try {
		          window.dispatchEvent(new CustomEvent('iwayplusspeech', { detail: event.payload }));
		        } catch (e) {}
		      }
		      if (handler) {
		        try { handler(event, json); } catch (e) {}
		      } else {
		        if (queue.length > 200) queue.shift();
		        queue.push(event);
		      }
		    },
		    __setScreenReader: function (on) {
		      this.screenReader = !!on;
		      try {
		        window.dispatchEvent(new CustomEvent('iwayplusscreenreader', { detail: this.screenReader }));
		      } catch (e) {}
		    },
		    send: function (command) {
		      var host = window.IwayplusScannerHost;
		      if (!host || typeof host.postMessage !== 'function') return false;
		      host.postMessage(JSON.stringify(command));
		      return true;
		    },
		    configure: function (config) { return this.send({ cmd: 'configure', config: config }); },
		    start: function (streams) { return this.send({ cmd: 'start', streams: streams }); },
		    stop: function (streams) { return this.send({ cmd: 'stop', streams: streams }); },
		    stopAll: function () { return this.send({ cmd: 'stopAll' }); },
		    getState: function () { return this.send({ cmd: 'getState' }); },
		    ready: function () { return this.send({ cmd: 'ready' }); },
		    openSettings: function () { return this.send({ cmd: 'openSettings' }); },
		    close: function () { return this.send({ cmd: 'close' }); },
		    speak: function (request) {
		      var command = { cmd: 'speak' };
		      for (var key in request) command[key] = request[key];
		      return this.send(command);
		    },
		    stopSpeaking: function () { return this.send({ cmd: 'stopSpeaking' }); }
		  };
		  window.dispatchEvent(new Event('iwayplusscannerready'));
		})();
		""";

	public static string Relay(string json)
	{
		var literal = JsonEncodedText.Encode(json, JavaScriptEncoder.UnsafeRelaxedJsonEscaping).ToString()
			.Replace("\u2028", "\\u2028")
			.Replace("\u2029", "\\u2029");
		return $"window.__iwayplusScanner && window.__iwayplusScanner.__receive(\"{literal}\");";
	}

	public static string ScreenReader(bool on) =>
		"window.__iwayplusScanner && window.__iwayplusScanner.__setScreenReader && " +
		$"window.__iwayplusScanner.__setScreenReader({(on ? "true" : "false")});";
}
