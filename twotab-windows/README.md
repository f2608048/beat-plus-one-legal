# TwoTabDJ for Windows

Standalone WinForms application containing two ordinary YouTube views. No Chrome extension, Developer Mode, music download or separate .NET installation is required.

Open one video and play it. In the other view choose the next video, seek to the desired cue and pause. A new paused video becomes ready after 1.2 seconds. Automatic mode seeks an observed low-energy moment after 6 seconds, or transitions within 35 seconds; end mode waits until the last 18 seconds. When live analysis is unavailable the controller uses the timing fallback. This is not full-track structure recognition or beat matching.

The current video remains audible while the next starts. Only after the next playback clock advances does the five-second volume transition start. The outgoing video is then paused, muted and marked consumed. Opening a new video in that view allows the next transition. Failed or interrupted starts retain the current deck.

Build: `dotnet publish TwoTabDJ.csproj -c Release -o publish` on Windows with .NET 10 SDK. The application is self-contained for Windows x64 and embeds the native WebView2 loader. Microsoft WebView2 Evergreen is used; the official bootstrapper is embedded by the build for machines lacking it.

`TwoTabDJ.exe --self-test <output-directory>` runs an actual two-view YouTube test using a non-musical spoken clip. It records screenshots, actual playback/gain state, and browser audio indicators. This test does not claim a physical-speaker listening test or verification of every YouTube video/account/ad condition. A failed test must block distribution as a verified release.
