# Diagnostic delivery authorized by the user

The default startup now runs an interactive YouTube crossfade check, displays the result and keeps the application open. The user explicitly approved this diagnostic EXE on 30 December 2026 after the CI YouTube authentication gate prevented final verification. It is a prerelease, not a fully verified final mixer. No user results, cookies or credentials are uploaded. The copy-result action occurs only on an explicit click.

`--self-test-interactive-local <directory>` exercises this same automatic-start/result UI with real Chrome and local calibration signals in Windows CI. `--self-test <directory>` remains a separate anonymous actual YouTube check.

# TwoTabDJ 0.3.1 — Windows / normal Chrome or Edge

This version replaces WebView2 with a regular installed Chrome (or Edge) browser. The executable creates an isolated, persistent TwoTabDJ browser profile and opens exactly two managed tabs. It does not attach to the user's existing browser profile, copy cookies, install extensions, or require Developer Mode.

The small Windows control panel has A/B tab buttons, search/link fields, automatic mode, transition-now, cancellation, transition duration and a YouTube sign-in button. Searching and choosing videos can also be done directly in the two ordinary YouTube tabs. Play the first video. In the other tab select the next video, seek and pause. New paused videos become ready; consumed outgoing videos do not automatically re-arm.

The local browser control endpoint binds to loopback and exists only while the mixer controls its separate browser. Script execution is restricted to YouTube pages; the test harness additionally allows its own loopback fixtures. Authentication pages are not inspected. There are no cookie/token export APIs in the application.

YouTube sign-in closes the controlled browser and opens the same dedicated profile in a normal browser process without a debugging connection. The user signs in directly with Google. “Nastavi posle prijave” closes that window and restarts the mixer in the same dedicated profile. The browser retains its own session. This does not guarantee that Google will accept every account or device; an actual signed-in end-to-end YouTube test is still required before calling the program verified.

Mix timing uses live level dips if captureStream analysis is available; otherwise it uses the selected timing mode. It is not full-track structure recognition or beat matching. The old video remains up while the new playback clock begins moving. After the volume ramp the old video is paused and marked consumed. A failed start restores the old deck.

Build from this directory: `dotnet publish TwoTabDJ.csproj -c Release -o ../publish`.
Only `TwoTabDJ.exe` is needed; .NET is bundled, Chrome/Edge must already be installed.

`--self-test-local <directory>` tests the actual Windows executable and browser with generated non-musical calibration noise. It checks both fade directions, exact cues, overlapping audio samples, outgoing mute/pause, consumed protection, sign-in control disconnection and persistence of a harmless fixture marker. This is not a physical-speaker listening test or real Google account login.

`--self-test <directory>` separately tests an actual public non-musical YouTube clip. It stops at an authentication gate. A local pass does not imply a YouTube pass. Never publish a candidate as verified when the real YouTube test is blocked.
