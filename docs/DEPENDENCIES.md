# Radar dependencies · Składniki Radaru

[English](../README.en.md) · [Polski](../README.pl.md) · [GPL-3.0-only](../LICENSE)

The license in this revision covers the project's original materials, including source, documentation and the synthetic MP3 fixture. Third-party dependencies keep their respective licenses.

Licencja Radaru obejmuje własne materiały projektu w tej wersji, w tym kod, instrukcje i syntetyczną próbkę MP3. Biblioteki, środowisko .NET i osobno instalowany sterownik mają własne warunki. Przy rozpowszechnianiu gotowej paczki zachowaj wymagane informacje o prawach autorskich oraz teksty licencji jej składników.

| Component | Purpose | Where to find the terms |
| --- | --- | --- |
| [NAudio 2.2.1](https://www.nuget.org/packages/NAudio/2.2.1) | Windows audio capture and decoding | MIT license in the package, including Mark Heath's notice |
| [SkiaSharp 2.88.8](https://www.nuget.org/packages/SkiaSharp/2.88.8) and [Win32 native assets](https://www.nuget.org/packages/SkiaSharp.NativeAssets.Win32/2.88.8) | Overlay graphics | Package `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`, including notices for native components |
| [Microsoft.Extensions](https://www.nuget.org/packages/Microsoft.Extensions.Hosting/9.0.0), [.NET runtime](https://github.com/dotnet/runtime) and [WPF](https://github.com/dotnet/wpf) | Hosting, logging and Windows desktop runtime | Licenses and third-party notices shipped with each package and runtime |
| [xUnit](https://www.nuget.org/packages/xunit/2.9.2), [Visual Studio runner](https://www.nuget.org/packages/xunit.runner.visualstudio/2.8.2) and [test SDK](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/17.11.1) | Development and regression tests | Individual NuGet package licenses |
| [VB-CABLE](https://vb-audio.com/Cable/) | Optional virtual audio device | Installed separately from VB-Audio. Its driver is outside this repository. |

The [application project](../AudioDirectionRadar/AudioDirectionRadar.csproj) and [test project](../AudioDirectionRadar.Tests/AudioDirectionRadar.Tests.csproj) list direct package references. The [test signal](../AudioDirectionRadar.Tests/Fixtures/README.md) is generated mathematically from scratch. No game audio is needed to reproduce it.

When packaging a build, keep the corresponding source available for that exact version, include the [project license](../LICENSE) and preserve the applicable license and notice files for the actual dependency versions shipped. The table helps locate those files. It does not replace them.
