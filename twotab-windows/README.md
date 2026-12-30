# TwoTabDJ Studio 0.5.2 — manual DJ console + Auto DJ

The normal executable opens a native Windows manual DJ console. Its AUTO DJ button opens the existing automation panel as a second window using the same two Chrome/Edge tabs and browser profile. Closing that panel hides it; closing the main console closes the app-owned browser. The actual YouTube pages remain in normal Chrome/Edge, not embedded webviews. No extension or Developer Mode is required. A compatible installed Chrome or Edge is required.

Manual controls: play/pause, seek, saved CUE and four hot cues per video ID, IN/OUT loops, four/eight beat loops, halve/double loop length, tempo 50–200% with pitch lock, tempo SYNC to the other deck, channel/master gain, equal-power crossfader, three-band EQ and high/low-pass filter. First HOT click saves; subsequent clicks jump/play. Right-click edits/deletes. Cue metadata persists in LocalAppData; no media is stored. SYNC matches measured effective tempo, not guaranteed beat phase or downbeat. Loop boundaries use browser seeking and may have buffering gaps. No scratching, stems, remix export or isolated headphone output is claimed.

Waveforms are real recent RMS samples, not a fabricated whole-song overview. Default output is the current Windows audio device. Explicit EQ enables a filtered captureStream output and mutes original playback to avoid duplication; bypass restores original output. It only activates after a live capture has produced nonzero samples. Read-only analysis before EQ never reroutes playback.

A manual playback/mix command disarms automation before applying the manual action. Opening AUTO DJ does not arm it. The existing POČNI validation and 2:30 ceiling apply. The normal executable opens in preparation mode. It neither starts a test nor changes play/pause, gain, mute or playback rate before the user presses POČNI. Both videos and advertisements can play freely. Start is accepted only when exactly one usable non-ad video plays with sound and the other is paused on actual content. ZAUSTAVI releases control and keeps the active song playing.

Once armed, selecting a replacement in the inactive tab does not require another Start. Playing or paused advertisements are never marked ready. A new paused content video is silently sampled for up to 14 seconds, then paused and restored to the user's cue. Existing preview measurements can avoid re-sampling. No music file is downloaded or recorded. During passive analysis, captureStream is a read-only copy; the original playback path is not rerouted. Manual EQ is explicitly opt-in. A ScriptProcessor consumes the copy and emits only silence.

The DSP measures an onset envelope, tempo and beat phase, spectral chroma, major/minor key profile and energy. The UI uses approximate values. These are estimates from a sampled segment, not whole-track structure, meter/downbeat recognition or guaranteed DJ-quality beat matching. Speech/noise and inaccessible audio are not assigned a fabricated BPM. If there is no useful rhythm estimate, the program still switches automatically near the end using a short fade. It does not start a transition five seconds after arming or force it after 35 seconds.

Transitions target a measured energy drop or the outgoing ending. The fade is measured in beats when rhythm is available, shortened for conflicting keys, and extended for compatible harmonies/tempos. Close tempos may be matched within 6% with pitch preservation, with the incoming start scheduled against the beat estimate. While still muted, the incoming player can receive up to three small phase corrections (at most 250 ms each) before the fade starts. The prepared cue is the initial playback point; beat alignment can advance or retard the inaudible lead-in. This is not a guarantee of sample-accurate sync through YouTube playback/network buffering. Gains follow an equal-power curve. After each successful switch the old video is paused and marked consumed, and automation stays armed. Cue restoration and a running old deck protect against a stalled incoming player.

Advertisements present during preparation are ignored. An incoming advertisement during probing/starting is held muted until it finishes; no ad is skipped or bypassed. The active song may still end before a long ad or a network failure finishes; continuity cannot be guaranteed in those conditions. The user can prepare the next clip's ads before pausing it.

The app uses installed normal Chrome or Edge in its own persistent profile. Login temporarily closes the loopback control connection and opens the same profile in normal Chrome. Returning from login returns to preparation mode. No credentials, cookies or browser profile are copied or uploaded.

The former diagnostic is now an explicitly clicked Test prelaza button. It is never run at startup. It replaces the two managed tabs with spoken test content; normal use requires no test button or further mixer interaction after Start.

Build: dotnet publish TwoTabDJ.csproj -c Release -o ../publish
Unit signal checks: node analysis.test.cjs
Native/browser test: TwoTabDJ.exe --self-test-interactive-local <directory>

Windows CI uses synthetic non-musical pulses/noise and simulated ad state. This proves the controller workflow and local audio measurements, not real YouTube advertisement behavior or a real account sign-in. Previous anonymous YouTube tests hit the sign-in-to-confirm-not-a-bot gate. The user's requested preview release is not represented as a fully end-to-end YouTube-certified product.

## 2:30 ceiling
If no earlier musical/ending transition has started, automation initiates one at video position 150 seconds. This is the YouTube media clock, not time since Start or since preparing the next tab. Existing ad/content readiness guards remain active. A new analysis probe cannot delay the deadline: it is not started within 22 seconds of the ceiling and an in-progress probe restores the cue before it. If the next video is unavailable or showing an ad, the current one continues and the transition is initiated once valid paused content is ready. The fade itself still takes its calculated duration.

Native DJ test: TwoTabDJ.exe --self-test-dj-local <directory>
