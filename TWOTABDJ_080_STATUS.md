# TwoTabDJ Studio 0.8.0 — verified preview release

## Scope and remaining work
User asks for a complete world-class professional DJ suite, retaining two YouTube tabs, manual console and separate Auto DJ with explicit POČNI. User removed the 2:30 limit. That overall request is NOT complete. Do not claim professional-suite parity, human-DJ equivalence or complete YouTube end-to-end verification.

## Newly implemented
- AUDIO / MIDI panel sharing the same two controlled Chrome/Edge tabs.
- Master output selection and separate pre-fader headphone routing using permitted browser output devices. Same/default master cue destination rejected; hot device changes disable cue. Physical two-device routing remains unverified.
- Explicit stereo master recording to standard 48 kHz / 16-bit WAV. Captures only the two deck master paths, including actual processed FX, without microphone or cue monitoring. Bounded packet/ring buffers, timestamp alignment, continuous writes/header updates and final JSON diagnostics. No automatic recording, no whole-track download. Browser/CPU interruptions remain possible; not a sample-accurate hardware recorder.
- Windows winmm MIDI Note and absolute CC input, device selection, learn/delete, persistent device/channel/control mapping, rising-edge transport actions and coalesced continuous controls. Actual physical controllers remain unverified. Manual MIDI commands disarm Auto.
- Device routing stays opt-in, with no sink changes merely from starting the app. The optional device-list permission immediately stops the temporary microphone stream and never records/connects it.
- Existing manual pult, eight cue pads, quantization, loops, EQ/filter/echo/reverb, planner and Auto DJ remain. No 150-second cutoff.

## Verified executable
Version: 0.8.0, unsigned preview, public prerelease.
Source: e1c43329c4b96b99a62db4bc5b94112d1a48a828
Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52825304113
Job: 163521042199
All build, four Windows test suites, evidence upload and publication steps succeeded.
Download: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.8.0/TwoTabDJ-0.8.0.exe
Size: 51,787,559 bytes
SHA256: 9d695a15e8eef85dbfbce5ff76f091c8cab6da519bf9e2595caf073429c1b34c
The downloaded Actions binary matches the release asset size/hash. The same binary was copied to the user's private Drive; no private Drive file identifier is published here.

## Evidence
- Studio PASS: 31 assertions, including native MIDI enumeration, packed-message decoding/learn/release/persistence, actual mapped transport/crossfader, real two-deck WAV recording, muted-master exclusion, header/duration checks and explicit Auto readiness/takeover.
- Manual PASS: 86 assertions.
- Mix strategy/effects PASS: 82 assertions.
- Auto regression PASS: 57 assertions, six transitions; interactive passed=true/ui=true.
- 256 combined assertions include repeated planner assertions, NOT 256 independent end-to-end scenarios. Ten completed automatic handovers across mix and Auto suites.
- Recording: 9.926 seconds; 0 late frames, 0 dropped packets, 0 clipped samples. Measured RMS 0.0236348 processed A, exactly 0 during muted interval, 0.0151201 direct B. Standard finalized WAV size 1,905,836 bytes.
- DSP tests pass on nonmusical calibration pulses/noise and an isolated chord exercise.
- Native main/studio screenshots inspected: controls and labels fit the windows.
- Durable reports: verification/twotab-0.8.0-*.json.
- Evidence artifact 18272271008; binary artifact 18271404557 (temporary retention).

## Limitations
No source-separation/stem model, semantic full-track verse/chorus/vocal/wordplay analysis, full-track waveform/look-ahead, professional scratch/DVS/HID, relative jog encoders, whole-playlist arrangement, signed installer or physical-device QA. Real YouTube music, advertisements and sign-in, and the user's Windows 10 laptop, are not end-to-end verified. Tests used local nonmusical signals only; no protected music was fetched.

## Development failures retained for transparency
Initial 0.8.0 compile failed due to a label helper hiding Form.Text; fixed. Next studio run incorrectly dispatched the legacy self-test; fixed its entry condition. The legacy run also failed its muted-tempo assertion; removed unnecessary default sink calls and made routing explicitly opt-in. Final exact source/executable then passed all four suites. Failed runs are not counted as successful verification.
