# TwoTabDJ Studio 0.9.1 development — manual console, measured plans and queue

The normal executable opens a native Windows manual DJ console. Its AUTO DJ button opens the existing automation panel as a second window using the same two Chrome/Edge tabs and browser profile. Closing that panel hides it; closing the main console closes the app-owned browser. The actual YouTube pages remain in normal Chrome/Edge, not embedded webviews. No extension or Developer Mode is required. A compatible installed Chrome or Edge is required.

Manual controls: play/pause, seek, saved CUE and eight hot cues per video ID (four on the main console and all eight in PADOVI / FX), IN/OUT loops, four/eight/sixteen/thirty-two beat loops, halve/double loop length, tempo 50–200% with pitch lock, tempo SYNC to the other deck, channel/master gain, equal-power crossfader, three-band EQ and high/low-pass filter. First HOT click saves; subsequent clicks jump/play. Right-click edits/deletes. Cue metadata persists in LocalAppData; no media is stored. SYNC matches measured effective tempo, not guaranteed beat phase or downbeat. Loop boundaries use browser seeking and may have buffering gaps. Local-file scratch and stem separation, and browser-permitted headphone routing, are described below. DVS/hardware jog integration and professional mastering are not claimed.

For streaming pages, waveforms show actual recent RMS samples. Fully analysed local files also have a measured whole-file overview. Default output is the current Windows audio device. Explicit EQ enables a filtered captureStream output and mutes original playback to avoid duplication; bypass restores original output. It only activates after a live capture has produced nonzero samples. Read-only analysis before EQ never reroutes playback.

A manual playback/mix command disarms automation before applying the manual action. Opening AUTO DJ does not arm it. Explicit POČNI validation applies. There is no fixed elapsed-time or 2:30 ceiling. The normal executable opens in preparation mode. It neither starts a test nor changes play/pause, gain, mute or playback rate before the user presses POČNI. Both videos and advertisements can play freely. Start is accepted only when exactly one usable non-ad video plays with sound and the other is paused on actual content. ZAUSTAVI releases control and keeps the active song playing.

Once armed, selecting a replacement in the inactive tab does not require another Start. Playing or paused advertisements are never marked ready. A new paused content video is silently sampled for up to 14 seconds, then paused and restored to the user's cue. Existing preview measurements can avoid re-sampling. No music file is downloaded. Recording remains off unless explicitly started in AUDIO / MIDI. During passive analysis, captureStream is a read-only copy; the original playback path is not rerouted. Manual EQ is explicitly opt-in. A ScriptProcessor consumes the copy and emits only silence.

The DSP measures an onset envelope, tempo and beat phase, spectral chroma, major/minor key profile and energy. The UI uses approximate values. These are estimates from a sampled segment, not whole-track structure, meter/downbeat recognition or guaranteed DJ-quality beat matching. Speech/noise and inaccessible audio are not assigned a fabricated BPM. If there is no useful rhythm estimate, the program still switches automatically near the end using a short fade. It does not start a transition five seconds after arming or force it after 35 seconds.

Transitions target a measured energy drop or the outgoing ending. The fade is measured in beats when rhythm is available, shortened for conflicting keys, and extended for compatible harmonies/tempos. Close tempos may be matched within 6% with pitch preservation, with the incoming start scheduled against the beat estimate. While still muted, the incoming player can receive up to three small phase corrections (at most 250 ms each) before the fade starts. The prepared cue is the initial playback point; beat alignment can advance or retard the inaudible lead-in. This is not a guarantee of sample-accurate sync through YouTube playback/network buffering. Gains follow an equal-power curve. After each successful switch the old video is paused and marked consumed, and automation stays armed. Cue restoration and a running old deck protect against a stalled incoming player.

Advertisements present during preparation are ignored. An incoming advertisement during probing/starting is held muted until it finishes; no ad is skipped or bypassed. The active song may still end before a long ad or a network failure finishes; continuity cannot be guaranteed in those conditions. The user can prepare the next clip's ads before pausing it.

The app uses installed normal Chrome or Edge in its own persistent profile. Login temporarily closes the loopback control connection and opens the same profile in normal Chrome. Returning from login returns to preparation mode. No credentials, cookies or browser profile are copied or uploaded.

The explicitly clicked Test signala button runs a separate local calibration process/profile. It does not replace the user's prepared tabs or claim to prove real YouTube reliability. It is never run automatically at startup. Normal use needs no test button after Start.

Build: dotnet publish TwoTabDJ.csproj -c Release -o ../publish
Unit signal checks: node analysis.test.cjs
Native/browser test: TwoTabDJ.exe --self-test-interactive-local <directory>

Windows CI uses synthetic non-musical pulses/noise and simulated ad state. This proves the controller workflow and local audio measurements, not real YouTube advertisement behavior or a real account sign-in. Previous anonymous YouTube tests hit the sign-in-to-confirm-not-a-bot gate. The user's requested preview release is not represented as a fully end-to-end YouTube-certified product.

## Musical timing without a deadline
The former 150-second limit is removed at the user's request. A fresh measured sustained energy reduction can trigger a transition after the opening. Otherwise the controller waits for the ending, reserving room for startup and the complete fade at the actual playback rate. A confidently measured recurring accent may align the ending earlier. An old energy boundary cannot trigger an unrelated later switch. There is no claim of semantic chorus/verse detection. An incoming ad or unavailable content still blocks a handover.

Native DJ test: TwoTabDJ.exe --self-test-dj-local <directory>


## Adaptive transition planner (0.7.2)
The main AUTO DJ button and POČNI are disabled until there is exactly one actual audible playing video, a valid loaded paused next video with remaining duration, no advertisement/error/seeking, and an executable plan. Already armed Auto DJ can always be opened/stopped even while the next track is not ready. State is revalidated on Start. Preview readiness is read-only and does not change either player.

Streaming measurements now include recent RMS, averaged bass/mid/high spectral power, spectral flatness, active-sound density, tempo stability, recurring accent periods where evidence exists, and sustained energy boundaries. No verse/chorus labels, lyrics or vocal identity are invented. Equal pulses do not imply a meter; noise and sparse transients are excluded from key labeling. Rhythm/key estimates remain estimates from sampled segments.

The planner combines measured parameters, rather than random effects. It chooses longer compatible harmonic blending; bass exchange; filtering with midrange ducking for dense/incompatible material; filtered beat-synced echo for disparate tempos; a short convolution tail for continuous tonal material without common pulse; a short ramp from actual silence; or direct equal-power fading. Levels are attenuated for substantially louder incoming sampled material. UI reports the actual plan. Incoming cue is preserved. Close tempo sync accounts for the outgoing playback rate.

Automatic effect processing uses real Web Audio shelves, filters, delay/feedback, a generated nonmusical convolution impulse and a peak compressor. The original media output is muted only after live capture is available to prevent double playback. Effects are cleared on completion, cancellation, ads, navigation and manual takeover. If capture processing is unavailable, the controller executes direct volume fading instead of falsely claiming the effect ran.

The planner now ranks executable combinations, retaining a conservative fade alternative. The PADOVI / FX panel shows the leading choices and their reasons. Missing musical evidence still permits a fade at the ending. A sparse rhythmic tail may be looped once for up to 20 seconds while waiting for unavailable incoming content; no advertisement is looped/skipped. This is a bounded emergency bridge, not guaranteed gapless playback on network/ad failure.

Not implemented: semantic verse/chorus/drop recognition, singing/word/lyric recognition, wordplay matching, professional downbeat/meter classification across all music, whole-song YouTube look-ahead, crowd response, or automatic insertion of pitch-shifted/roll variants. Local-file full analysis, local stems and scratch, and explicit WAV recording are implemented in the later sections below. The engine is an adaptive rule-based controller, not equivalent to a complete professional DJ suite or a human DJ. Real YouTube sign-in/advertisement testing remains unverified; Windows tests use local calibration audio only.

## PADOVI / FX controls (originally 0.7.2)
A modeless secondary panel shares the same two decks. Eight persistent hot cues per video (older four-slot banks migrate without losing cues), optional measured-grid cue/loop quantization, +/-4 and +/-16 beat jumps, 16/32 beat loops, independent live echo/reverb controls, and output peak meters in dBFS. Quantization leaves positions unchanged when a stable measured grid is absent; beat jump reports unavailable instead of inventing a tempo. Manual effects retain EQ/filter settings. Reset clears the whole effect chain. These are original basic implementations, not imported proprietary algorithms.

The documented ten-product review and implemented/deferred mapping is in FEATURE_REVIEW.md.

## 0.8.0 studio audio and MIDI

AUDIO / MIDI opens a separate panel sharing the existing two tabs. Master output and a different headphone output can be selected from browser-permitted devices. For a complete device list, click Prikaži audio uređaje and respond in the owned browser; the short microphone permission stream is immediately stopped, never connected to processing/recording. Headphone monitoring is pre-fader; play the desired deck with its master channel gain at zero. Hot unplug disables the cue route instead of sending cue to speakers. Full-page navigation resets cue monitoring, which must be explicitly enabled again.

Recording is explicit, streams bounded PCM packets from the actual direct/processed output paths and sums both deck clocks into a 48 kHz stereo WAV. No entire-track buffer or download is used. Files are continuously flushed with a repaired RIFF header and a diagnostic JSON on stop. Other applications and the microphone are excluded. Browser navigation, unavailable captures, CPU load or audio device changes can interrupt recording. Recording is not a sample-accurate hardware recorder. File limit is 4 GB; partial data is preserved on errors.

MIDI uses Windows winmm input and a message-only window. Connect an input, choose an action, click Nauči and move a pad or absolute CC control. Mapping persists by device name, channel, message family and controller/note number. Button actions use rising-edge detection; continuous control updates are coalesced. MIDI manual playback/mix control disarms Auto. MIDI clock/system messages, SysEx, HID, jog/scratch/DVS and relative encoders are not interpreted.

Implementation references: https://learn.microsoft.com/en-us/windows/win32/api/mmeapi/nf-mmeapi-midiinopen and https://developer.chrome.com/blog/audiocontext-setsinkid . No proprietary DJ software code/models are copied.

## 0.9.0 local files, scratch and neural separation

FAJLOVI / DJ opens the local-file tools for each existing deck. Files are served by a loopback-only server with a random session URL token and an explicit registered-file allowlist. There is no directory browsing, remote file fetch, or modification of original files. WAV, MP3, FLAC, M4A/AAC, OGG/Opus, WebM and MP4 use the installed Chromium decoder; unsupported/corrupt codecs report an error. DRM formats are not supported.

Full-file analysis is independent of playback; it can be requested manually and is also started for local files after explicit POČNI. It decodes the selected local file, measures windows across its entire duration, builds a waveform overview and aggregates measured tempo/key/energy. It does not pretend to identify lyrics, verse/chorus semantics or every musical style perfectly. Maximum full-decode preparation duration is 30 minutes.

Scratch is actual variable-rate, bidirectional PCM interpolation in an AudioWorklet, connected to the existing effects/meter/recording path. Hold and drag the scratch surface; release restores ordinary playback at the resulting position. This is mouse-controlled digital scratch, not DVS/HID hardware emulation. Local buffers only; no YouTube song extraction.

Razdvoji vokal runs the bundled Spleeter 2-stems model locally through sherpa-onnx. Both model weights and the worker runtime are bundled; the user installs neither Python nor an inference service. Processing has cancel support and uses a low-priority worker. Original, Vokal and Instrumental load in the same existing deck; output WAVs and model report live under the application's LocalWork directory, accessible via the folder button. There is no quality guarantee on arbitrary songs. Legal notices and the worker's source are included in the extracted engine directory.

Model source: https://github.com/deezer/spleeter (MIT), runtime https://github.com/k2-fsa/sherpa-onnx (Apache-2.0), pinned ONNX export https://huggingface.co/csukuangfj/sherpa-onnx-spleeter-2stems-fp16/tree/93ba771920ade509f8cbd6825b1a90856c797e08 . Build downloads only the two ONNX files, never the sample songs in upstream examples. Third-party dependency licenses are collected into the engine package.


## 0.9.1 measured plans and queue

See DEVELOPMENT-0.9.1.md for exact implementation and verification scope. The queue contains user-supplied links and locally persisted played/unplayed history. Preparation and Auto start remain separate. Manual takeover stops automation; explicit resume reconciles the currently playing deck and skips already played queue items. Unknown tracks are kept in link order, not falsely optimized from a URL.

Each transition shows marked positions, measured coverage, a media-clock countdown and its executable processing steps. Complete local profiles permit comparison of candidate sections in both tracks. Streaming measurements do not reveal unheard future YouTube sections. Local pitch/roll tools operate on user-selected files only and do not start playback automatically.

The current workflow never publishes a public EXE release. A passing local Windows test is not a substitute for real authorized YouTube verification.
