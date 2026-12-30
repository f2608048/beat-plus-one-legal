# TwoTabDJ — current status, 30 December 2026

## Latest delivered preview
Version 0.4.6. This supersedes the automatic-start diagnostic 0.3.1.
Direct file: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.4.6/TwoTabDJ-0.4.6.exe
Release: https://github.com/f2608048/beat-plus-one-legal/releases/tag/twotab-dj-0.4.6
Built source: 40475ae4ac9cd0aaa6a09a6b1f61e3eb8fd1d93a
Size: 51,708,955 bytes
SHA256: 2651e1e5e1daa30ae8258cf719e59b525eeb27a97bf58e72348ed3621f88511f
The Actions executable was downloaded and hashed locally; it matches the released asset exactly.
Unsigned, self-contained win-x64 EXE. No extension, Developer Mode, separate .NET installation or administrator installation. Existing normal Chrome/Edge is required.

## User's required workflow, now implemented
Opening the app starts in preparation mode, with no automatic test and no playback/gain/mute/rate changes. Both tabs may play while the user searches and lets advertisements finish.
The user leaves exactly one actual video playing with sound and the other actual video paused at the desired cue, then presses POČNI once.
Start refuses two playing videos, two paused videos, or advertisements. Rejection leaves preparation untouched.
Once armed, the user only prepares replacements in the inactive browser tab. The app stays armed across switches, temporary simultaneous playback during replacement preparation, and even when the old video ends before a late replacement becomes ready. No further Start or transition-now click is needed in the tested workflow.
ZAUSTAVI releases playback control while leaving the active song playing.
The native panel also has a deliberately clicked Test prelaza action and Kopiraj stanje for diagnostics. Tests are never launched automatically on normal startup or after sign-in.

## Analysis and transition behavior
Read-only streaming PCM copy, no audio-file downloading or recording. Original video output is not rerouted.
Prepared inactive content is sampled silently for up to 14 seconds, then paused and restored to the prepared cue; sufficiently long existing preview samples can avoid re-probing.
Onset autocorrelation estimates tempo and beat phase. Spectral chroma with major/minor profiles estimates key. Energy is measured over multiple beats so ordinary gaps between drum hits do not count as a musical break.
Automatic timing targets a sustained energy reduction or the outgoing ending, not a five-second wait or forced 35-second countdown.
Fade length is measured in beats when possible and informed by harmony and tempo compatibility. Close tempos can be adjusted within 6% with pitch preservation.
Incoming playback is scheduled against the beat estimate. While still muted, bounded phase corrections compensate measured browser seeking delay; correction cannot move before the user's starting cue.
When no useful rhythm data exists, a short ending transition still runs automatically without requiring transition-now.
Advertisement samples are excluded from analysis. Incoming ads during preparation/probing are not treated as songs; no ad is skipped or bypassed.

## Verified on this exact executable
Windows Server 2022; Chrome 159.0.8154.59.
46 native/browser checks passed, with four completed automatic transitions.
Includes passive preparation with both videos playing, volume preservation, explicit-Start guards, simulated ad handling before and after Start, silent real Chrome capture measuring 120 BPM, cue restoration, two successive automatic switches after one Start, outgoing silence/pause, no old-track bounce, sustained energy-change timing, no-beat ending fallback, late-ready continuation after the outgoing video ends, and Stop releasing control.
Interactive test result UI passed (passed=true, ui=true).
Calibration beat alignment is measured using the media clocks for known 120 BPM signals; the run's two rhythmic overlaps were approximately 0.7–7.6 ms apart. This is not a physical-speaker latency measurement or a guarantee for arbitrary streamed music.
DSP tests passed known pulse tempos at 80/100/120/150/180 BPM, noise/silence rejection, an isolated major-triad key test, ordinary beat-gap rejection and sustained energy-drop detection.
Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52709335747
Evidence artifact: 18223971503 (3-day retention)
Binary artifact: 18223721460 (7-day retention)
Release asset persists independently of Actions retention.

## Remaining limits — do not overclaim
This remains a preview. The current tests use local non-musical calibration audio and simulated ad DOM states, not real YouTube music/advertisements. No physical-speaker listening session, Windows 10 laptop test, real Google account login, full-track structure/meter/downbeat recognition or guaranteed professional DJ mixing has been verified.
Tempo/key are estimates from available segments. Do not claim perfect key detection, full-song analysis or flawless transitions for every track. Long ads/network failures can still produce silence if the old track ends before usable next content exists.
Earlier anonymous REAL YOUTUBE tests were blocked by “Sign in to confirm you're not a bot”. Do not repeatedly retry the same anonymous CI gate or equate the green local CI result with real YouTube verification.
The user reported that 0.3.1 could transition only with the manual button. The new explicit Start and automatic continuation paths have now been tested locally. No fresh diagnostic report from the user's own laptop has been received.

## Browser/account architecture
Normal installed Chrome (Edge fallback), own persistent TwoTabDJ profile and exactly two managed tabs plus native panel.
No attachment to the user's default Chrome profile, cookie/token export, proxy, browser identity disguise or access to authentication-page contents.
Sign-in closes the loopback control endpoint, uses the same profile in a normal browser without control/debug arguments, and returns to preparation mode.
The user's connected normal Chrome previously played a spoken YouTube clip, but that was not an end-to-end test of this native application.
WebView2 0.2.0 was replaced because Google authentication is disabled there.
Main branch and existing hosted legal pages are untouched. Source lives only on twotab-dj-windows-build.
