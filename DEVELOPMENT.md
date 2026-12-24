# Development

| Path | Contents |
|---|---|
| `native/android` | Kotlin scanners and the `IwayplusScannerCore` facade, built into an AAR |
| `native/ios` | Swift scanner and facade, built into an XCFramework by `build.sh` |
| `src/Iwayplus.Maui.Scanner` | The NuGet package: control, WebView bridge, permissions |
| `src/Iwayplus.Maui.Scanner.iOS` | iOS binding, a separate package the main one depends on |
| `samples/IwayplusSample` | Sample app |
| `tests` | Unit tests, and `bridge-page`, a page that logs bridge traffic |

`AccelScanner`, `BleScanner`, `GpsScanner`, `HeadingScanner`, `ScannerConfig`,
`Speaker` and `IwayplusSpeaker` are unmodified copies from `iwayplus-scanner`.
Fix them there and in `react-native-scanner` too. `IwayplusScannerImpl` has
fixes those two packages do not have yet: Bluetooth switched on after the map
opens, heading in landscape, and no GPS or heading events after a stop.

## Setup

.NET 10 SDK with the `maui-android` workload, the Android SDK, and JDK 21. The
.NET Android tools reject newer JDKs, including the one in Android Studio. With
only a newer JDK, export `LatestSupportedJavaVersion=25.0.99`.

## Build

```bash
dotnet test tests/Iwayplus.Maui.Scanner.Tests
```

```bash
dotnet pack src/Iwayplus.Maui.Scanner -c Release
```

The package is written to `artifacts/`. The version is in `Directory.Build.props`.

## iOS

The iOS code has never been compiled as a whole: it needs a Mac with Xcode. The
default build leaves it out. To build it, install the `maui-ios` workload and
pack both projects:

```bash
dotnet pack src/Iwayplus.Maui.Scanner.iOS -c Release
```

```bash
dotnet pack src/Iwayplus.Maui.Scanner -c Release -p:IncludeIos=true
```

## Bridge page

Serve it, then open `http://localhost:8130/index.html` from the sample's Debug
build. Results go to the page and to logcat.

```bash
python3 -m http.server 8130 --bind 127.0.0.1 --directory tests/bridge-page
```

```bash
adb reverse tcp:8130 tcp:8130
```
