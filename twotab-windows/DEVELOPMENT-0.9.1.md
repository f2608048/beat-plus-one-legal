# TwoTabDJ 0.9.1 development candidate — not a verified final YouTube release

## Implemented changes

- Marked outgoing exit and incoming entry on a true duration timeline, distinct sampled coverage, media-position-based countdown, explicit transition recipe. Targets remain latched across ordinary polling and are invalidated on transport changes. Fade duration is separately labelled.
- Complete decoded-local-file segment profiles reach the planner. It ranks candidate exit/entry pairs and executable EQ/bass/filter/echo/reverb strategies using measured rhythm, key estimates, energy and spectral density. It does not identify lyrics, verses/choruses or audience response. The candidate ranking is a heuristic, not a proof of global musical optimality.
- Local full-file analysis starts after explicit POČNI. Remote audio remains streaming analysis of heard segments; unmeasured future music has no fabricated waveform or structure. No 150-second ceiling. No arbitrary cut after 16 beats.
- Link queue, played/unplayed history, preparation in the same two tabs, manual takeover and explicit resume. Unknown queued tracks retain link order. Optional reordering uses actual measurements only when all remaining candidates have measured tempos. A URL alone is never treated as a full-track analysis.
- Optional energy rise returns a successfully beat-matched incoming track to its slightly higher native tempo over 32 beats with browser pitch lock. It does not force every track to accelerate and is not a key change.
- Local-only ±1 semitone preparation with bundled SoundTouchJS 2.1.1, separately from tempo control. Four-beat roll assembly from user-selected local PCM. These are manual preparation tools, remain paused until played, and do not automatically synthesize YouTube-based transitions.
- Preserved manual console, cues, loops, recording, MIDI, local formats, neural separation and scratch. No extension or Developer Mode. Two ordinary app-owned Chrome/Edge pages remain the browser architecture.

## Verification and limits

1. JavaScript measurement/coverage suite and complete-local-PCM analysis pass in the development workspace. Roll assembly has finite/sample-bound/duration/endpoint and original-preservation tests.
2. Windows commit 33d255cc681d2c5e2bf38b8705c74134c24f3ac1 built successfully and passed local file/stems/scratch and studio tests. Its manual console test caught reduced waveform space; the compact layout was fixed in ac1e843e054e0fee185bda4ff00a0caca7509f41.
3. Windows ac1e843e054e0fee185bda4ff00a0caca7509f41 passed file, studio and manual console suites. Preparation/ads/repeated-automatic tests also passed. Marked positions, countdown, and actual bass/filter/echo handovers passed. The added energy-rise fixture was missing from the test server allowlist, so that scenario and queue integration were not reached; the allowlist was corrected. New local pitch/roll tests have not yet run on Windows.
4. Real YouTube Windows run 52976736856 tested published 0.9.0 with a nonmusical video and stopped at YouTube's sign-in/bot gate. Zero transitions were verified in that run. The user subsequently reported a real 0.9.0 transition on their laptop; that is user-reported evidence, not a new-version end-to-end test.

No claim of “best DJ software”, all-song musical quality, glitch-free arbitrary streaming, whole-song YouTube access, formant-preserving vocals or automatic pitch/roll insertion. Ads, authentication, buffering and unavailable tracks can block preparation. The program cannot guarantee a continuous mix from unavailable audio.

The build workflow uploads test evidence and a conditional unpublished candidate only. Automatic public EXE releases are disabled. Do not label or send this as the final YouTube-verified EXE until actual authorized playback verification succeeds.
