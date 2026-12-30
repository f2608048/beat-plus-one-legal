# TwoTabDJ — verification status, 29 December 2026

## User requirement
A downloadable standalone Windows executable with two YouTube views. The user approved the two views being inside the application. No Chrome extension or Developer Mode. User explicitly requires a real YouTube transition test before delivery as a finished program.

## Current implementation
Source: twotab-windows/ in branch twotab-dj-windows-build.
Tested source commit: 5ddb8652fdb84a42a8de2012df936ae44440ba44.
Standalone win-x64 executable, approximately 54 MB, with self-contained .NET runtime and embedded Microsoft WebView2 bootstrapper.
Paused cue detection, automatic timing, live level heuristic where captureStream is available, five-second default volume fade, old-track pause/mute/consumed protection, and manual transition/cancel controls.
Not full-song structural analysis or beat matching.

## Confirmed
Windows Server 2022 build and real native application startup succeeded.
All 18 native controller checks passed using local non-musical calibration noise in the application's two WebView2 controls.
Confirmed A-to-B and B-to-A transitions, exact paused cues at 2 and 3 seconds, browser audio overlap, outgoing pause and silence, and consumed-track protection.
This is not a physical loudspeaker listening test and not a Windows 10 laptop test.

## Blocked
Actual YouTube playback did not start in the test environment:
- jNQXAC9IVRw (Me at the zoo): sign-in-to-confirm-not-a-bot gate.
- txqiwrbYGrs (David After Dentist): the same authentication gate.
No credentials, cookies, proxies or changes of browser identity were used to bypass the gate.
No actual YouTube transition completed. Do not describe the application as YouTube-verified.
The previous conclusion that merely signing in would finish verification was incomplete.

## Authentication investigation, 30 December 2026
The user's connected normal Chrome browser already has an active YouTube session. The real non-musical video jNQXAC9IVRw played there and progressed from 0:01 to 0:09 before it was paused through the visible player controls.
This establishes normal Chrome playback only. The Windows executable was not running in that browser and no automatic transition was tested there.
Microsoft's documentation explicitly states that Google Authentication is disabled in embedded webviews including WebView2:
https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/browser-features#google-authentication
Therefore the current EXE must not be described as repairable simply by signing in. A supported browser/authentication architecture and an end-to-end application test are required.
No cookies, credentials, tokens, or browser profile data were exported or copied.
Available browser control operates the user's Chrome tabs, not native Windows applications. The currently available Windows CI environment has no interactive authenticated YouTube session.
Do not ship the existing candidate as a finished, authenticated YouTube mixer.

## Build evidence
Latest build and tests: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52581244809
Evidence artifact ID: 18169413204
Candidate executable artifact ID: 18168584033
Candidate artifact name: TwoTabDJ-candidate-YOUTUBE-NOT-VERIFIED
Earlier full native controller pass: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52580311211
First real YouTube test: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52578904257

The candidate is retained as development work only. No release, store listing or verified installer has been published. No download is being presented to the user as a finished tested program.
Artifacts have limited retention (evidence 3 days, candidate 7 days); source remains in the branch.
The main branch and existing hosted sites were not modified.
