# TwoTabDJ Studio — current status, 30 December 2026

## Product and current source
The user's latest scope adds a normal manual DJ console as the main program, with the previous Auto DJ panel opening as an additional window. Same two real Chrome/Edge tabs and persistent app-owned profile; no extension or Developer Mode. Main branch and hosted legal pages remain untouched. Source is on twotab-dj-windows-build.

Latest delivered preview: **0.5.2**, built from **7e9e5c556b5e37ffb9a1a7b8a7500757bca8750d**.
Direct download: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.5.2/TwoTabDJ-0.5.2.exe
Release: https://github.com/f2608048/beat-plus-one-legal/releases/tag/twotab-dj-0.5.2
Size: 51,735,089 bytes. SHA256: 4ffb5a71fff93acc1d0388f43d6d7ce6f70734c4fcf6c1fc19f3dd7d75cab075
The exact Windows Actions executable was downloaded and hashed locally; it matches the release asset digest and size. Self-contained win-x64, no separate .NET installation or administrator installation. Requires normal installed Chrome or Edge. Close the earlier app version before opening this EXE.

Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52757940972
42 manual DJ checks + 58 Auto DJ checks = **100 passed**, six automatic transitions, interactive result UI passed. Windows desktop screenshot was inspected: EQ reset label now visible, rows correctly constrained. Browser first-start connection allows up to 90 seconds on slow machines, independently of the 2:30 transition deadline.
Evidence artifact: 18244820066 (three-day retention); binary artifact: 18242374821 (seven-day retention). Release asset persists independently. Result JSON files are preserved in this branch under verification/.


## Manual DJ console
Play/pause and seek; saved CUE; four hot cues per video ID with context-menu replace/delete; IN/OUT loops, four/eight beat loops and halve/double duration; playback rate 50–200% with independent pitch-lock; measured tempo SYNC; channel and master level, equal-power crossfader; low/mid/high EQ and filter. Waveform shows actual recent signal RMS. Cue metadata persists locally; no audio is recorded/downloaded. Default output is the current Windows audio device. The optional headphone-routing question was unanswered; isolated headphone monitoring is not implemented.

Explicit EQ creates a filtered captureStream output and mutes original video playback to avoid duplication. Filter output has been measured with nonmusical white noise. Bypass restores original sound. Passive analysis does not reroute or alter original playback. A manual playback/mix command disarms Auto before applying the requested operation. A pitch-lock toggle does not reset playback tempo. Manual cues can override an in-progress seek.

## Existing Auto DJ preserved
Startup is passive preparation, without automatic diagnostics or changes to play/pause, gain, mute or rate. Both tabs/ads can play while preparing. AUTO DJ opens the existing panel but does not arm it. Closing this panel only hides it, preserving playback and automation. Closing the main console closes the app-owned controlled browser.
POČNI requires exactly one usable audible real video playing and the other actual content paused. A rejected Start leaves preparation untouched. Prepare/pause replacement content on the inactive tab; Auto stays armed without another Start. Ads never count as prepared songs. The previous video may end while a late next track is still being prepared; Auto then resumes on valid paused content. Long ads/network failure can still cause a gap.
Auto measures tempo/beat phase, chroma/key and sustained energy changes. It may silently sample incoming content for up to 14 seconds, then restores the prepared cue. Transitions prefer a sustained energy drop or ending, with beat-based fade length and harmony-informed duration when available. Close BPMs may be matched within 6%, with bounded muted phase adjustments. No music is fetched by tests or bundled.
If no earlier transition starts, Auto initiates a fade at media position 2:30 (150 seconds), provided the next actual content is ready. This is not elapsed time since Start. Probing cannot delay the deadline. If the next item is an ad/unready, it waits for valid paused content; the fade itself takes its normal calculated duration.

## Verification scope and limits
The 0.5.2 Windows Server 2022 / Chrome 159 run passed 100 checks (42 manual + 58 Auto), six automated transitions, interactive result UI, and DSP unit tests. It uses real native buttons and real Chrome playback, but only local nonmusical pulse/noise fixtures and simulated ad DOM state. It does not certify real YouTube music, ads, Google sign-in, physical speaker timing or this user's Windows 10 laptop.
No professional whole-track/downbeat/meter analysis, sample-seamless loops, stems, recording/export or isolated headphones are claimed. BPM/key are estimates from sampled segments. SYNC matches measured effective tempo, not guaranteed beat phase. Browser loops may buffer. The EXE is unsigned and Windows may show a reputation warning.
Earlier anonymous real YouTube tests hit the sign-in-to-confirm-not-a-bot gate. Do not repeatedly retry or bypass it, export cookies, copy the user's browser profile, use proxies/UA disguise, or present local tests as real YouTube end-to-end validation. Login switches the app's own profile to normal Chrome without debugging/control flags and returns to preparation mode afterward. Auth pages are never inspected.
