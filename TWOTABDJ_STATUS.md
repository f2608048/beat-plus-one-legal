# TwoTabDJ Studio 0.9.0 — verified preview

## Scope
This is an incremental working preview, not a completed world-class professional suite. Preserve the existing manual pult, two Chrome/Edge tabs, separate Auto DJ window and explicit POČNI. The user removed the 2:30 limit. Do not claim human-DJ equivalence, semantic full-song structure recognition or complete real-YouTube E2E verification.

## Added in 0.9.0
- Explicit user-selected local files served only on a random-token loopback origin. WAV, MP3, FLAC, M4A, AAC, OGG/Vorbis, Opus, WebM and MP4 examples actually played in Chrome. Codec support varies; DRM unsupported.
- Full decoded local-file analysis, approximately 600 waveform buckets, measured tempo/key estimates and energy windows. Analysis leaves the player paused at its original cue. No semantic verse/chorus/vocal-word recognition. Whole-file decode/analysis/scratch limited to 30-minute files for memory; ordinary playback remains streamed.
- Genuine forward/reverse PCM scratch via AudioWorklet, feeding the existing effect/studio output path. Mouse drag control, not DVS/HID or physical jog support.
- Bundled offline CPU Spleeter two-stem neural model via sherpa-onnx. Actual vocals.wav and instrumental.wav, switchable with the original. No separate Python/model install for the user. Processing takes time and can leave audible artifacts. A speech/noise inference test proves execution and distinct finite outputs, not musical separation quality on every song.
- Existing studio recording, MIDI mappings, manual controls and Auto remain. PLAY now consults the live media element instead of a possibly stale native snapshot.
- No YouTube music download, whole-song extraction, YouTube stems or YouTube scratch was added. New file tools apply only to local files selected by the user.

## Exact verified executable
Version 0.9.0, unsigned preview.
Source commit: 43ac4f83982069e99bb18a5b0be08f0a3b8f9155
Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52848289927
Job: 163599225912
All five Windows test suites, DSP checks, build, evidence upload and release succeeded.
Public download: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.9.0/TwoTabDJ-0.9.0.exe
Size: 121251625 bytes
SHA256: f1d25de08c946771257eeee74a40494147f8cb27597e65d144b8df9ed0f22c4b
Downloaded Actions binary matches the published release size and SHA256.
Drive connector rejected the 121 MB file because its transfer limit is 100 MiB. The identical binary was then uploaded through the signed-in Drive web UI, which displayed completed/100%. Drive metadata readback confirms the exact EXE size/SHA256 above and shared=false. Source ZIP is also privately saved: 120224 bytes; SHA256 c2a1b7355600f720be0bd3cd7f8bb9713d5fcf37e88d2dd637dc883ac0a99369. Private Drive identifiers are not published in this repository.

## Verification
Windows Server 2022 and Chrome: files 40 assertions, studio 31, manual 86, mix/effects 82, Auto 57. Total 296 assertions includes repeated planner checks, not 296 independent E2E scenarios. Eleven actual handovers across local-file, mix and Auto suites. Interactive test passed=true and ui=true.
Full-file calibration analysis measured 120 BPM; negative and positive scratch rates moved the PCM playhead and produced measurable processed output. Real bundled inference returned two finite stereo stems, matching lengths and differing PCM data; both played in the normal deck. Whole-file analysis did not start or seek playback. No protected music or sample song datasets were downloaded; inputs were calibration pulses/noise and original Windows SAPI spoken narration.
Master recording: 9.931 seconds, 0 late frames, 0 dropped packets, 0 clipped samples. RMS processed A 0.0236068, muted interval exactly 0, direct B 0.0151107. WAV size 1906796 bytes.
Main and local-tools screenshots inspected: controls fit.
Durable reports: verification/twotab-0.9.0-*.json.
Evidence artifact 18282180036; binary artifact 18281166875 (temporary retention).

## Separate live YouTube observation
The connected Chrome browser played and paused two tabs independently on the nonmusical spoken video “Me at the zoo”. Both tabs were closed after the test. This confirms accessible YouTube playback in that browser session only. It does not prove EXE capture, automatic transitions, ads, login recovery or full-file tools against real YouTube songs. Anonymous Windows YouTube tests previously encountered the sign-in gate. No credentials or browser profiles were copied.

## Remaining limitations
No claim of complete YouTube E2E verification or testing on the user's Windows 10/i7-3770 laptop. Physical MIDI, two physical headphone devices, professional low-latency drivers, DVS/HID, relative jog encoders, semantic phrase planning, playlist arrangement, signed installer and quality across real musical material remain unverified or unimplemented as applicable.

## Development corrections
First local tests exposed Chromium deferring background preload; focusing the newly opened local deck fixed it. Later Auto setup exposed stale native playback state after navigation; live-element PLAY/PAUSE and identity-aware test readiness fixed it. Failed runs are not counted as successful verification. Final exact source and executable passed all five suites.
