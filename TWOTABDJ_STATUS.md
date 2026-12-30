# TwoTabDJ Studio adaptive Auto DJ — 30 December 2026

## Scope and honesty boundary
The user requests automatic analysis of both YouTube tabs, automatic selection of the best combined DJ transition, preserved manual console and separate Auto DJ with explicit POČNI and max media position 2:30. They additionally require AUTO DJ to be disabled until a valid transition is available. They want a complete professional DJ product. This release implements a tested rule-based adaptive controller; it does NOT meet full professional-suite/human-DJ equivalence. Do not represent unimplemented semantic/vocal/stem/wordplay/scratch features as completed.

## What changed
Both AUTO DJ (main console) and POČNI (Auto panel) are disabled until one audible usable real video plays and the other is loaded, paused, not seeking, has over three seconds remaining and neither is an ad/error. Readiness is revalidated on Start. The status explains missing conditions. Opening/stopping already active Auto remains possible regardless of incoming readiness. Passive preparation never mutates playback.

Measured features: BPM and phase, stability, key/chroma estimates, bass/mid/high spectral power, flatness, recent RMS, active-sound density, recurring accent period with confidence, sustained energy reduction. Noise and sparse percussion do not get an invented key. Equal pulses do not get an invented accent cycle. These are sampled signal measurements, not verse/chorus/vocal/lyric recognition or full-track look-ahead.

The planner combines rather than randomizes parameters. Supported choices: long compatible harmonic blend; short rhythmic blend; bass exchange, optionally with filtering/mid attenuation; filter/EQ for dense or harmonically conflicting segments; filtered echo for disparate tempos; short convolution reverb tail for continuous tonal material without shared pulse; a short click-free ramp out of actual silence; direct volume fade when signal processing is unavailable. Incoming sampled loudness can be attenuated. Chosen plan/name appears in the UI. Incoming cue remains the user's chosen position. Long fades are bounded by remaining incoming duration.

Actual signal processing: shelves and filters, delay with feedback, generated nonmusical convolution impulse, compressor peak control. Original media audio is muted only after live capture is available, avoiding duplicate output. Playback continues while effect paths warm up briefly. Completion, ads, abort, navigation and manual takeover clear effects. Failure to obtain audio processing falls back to real volume fading; no fake effect-success label.

Deadline is 150 seconds on outgoing media clock, not time since Start. A measured accent cycle can move it up to eight seconds earlier, never later. Ads/unready incoming content still block switching; a hard guarantee of uninterrupted audio is impossible when the next stream is unavailable. An outgoing sparse bass-dominant rhythmic tail may loop once for up to 20 seconds while the next track is being prepared, then exit automatically for the valid next track. It is not a generic vocal loop.

## Remaining unimplemented / unverified
No stem separation, singing/word recognition, wordplay, semantic phrase/verse/chorus/drop understanding, guaranteed arbitrary-meter/downbeat detection, full-track look-ahead, scratching/backspin, crowd response, isolated headphone output, recording/export, or universally best human-DJ transitions. No real YouTube music/ad/auth verification on this exact release; earlier anonymous CI testing hit Google's sign-in gate. Do not retry that gate, copy cookies/profiles or bypass sign-in. Tests use local nonmusical generated calibration pulses/noise and simulated ad state, through real Chrome and native Windows controls.

## Verified release
Version: 0.6.1, unsigned preview, published as GitHub prerelease.
Download: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.6.1/TwoTabDJ-0.6.1.exe
Source: 8a073c9973c1dfa2a5c5a842f94c288b91f15d04
Build/test run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52769851260
Binary size: 51,750,516 bytes
SHA256: da2723ace6ec65adcbe5de362d775bd41dc9e23dcc8cdbdb5304b6fd65b81358
Downloaded Actions executable hash and size match published release asset digest and size.

Native DJ suite: PASS, 66 checks. Adaptive mix/effect/loop suite: PASS, 73 checks. Existing automatic-controller regression: PASS, 58 checks and six completed transitions. Across mix and regression suites ten automatic transitions completed. Some planner assertions repeat across suites; the combined count is not a count of unique scenarios. DSP unit suite passed. Interactive Windows verification: passed=true, ui=true. Native console screenshot inspected; both decks, transport, cue/loop/EQ controls and mixer are visible.

Actual adaptive plans exercised with generated nonmusical signals in Chrome: bass exchange, filter, echo, and short bridge handover. Direct audio output checks confirmed echo and convolution tails. Readiness checks covered both-playing, both-paused, ads and valid prepared pairs. The sparse-tail emergency loop actually repeated and exited automatically for the next prepared stream. Earlier regression covers the 150-second deadline and advertisement-state guards. All workflow steps succeeded.

Evidence artifact: 18248482710 (short retention). Binary artifact: 18249336159 (short retention). Durable JSON reports: verification/twotab-0.6.1-manual.json, verification/twotab-0.6.1-mix.json, verification/twotab-0.6.1-auto.json. Release remains the durable binary download.

These local calibration results do not establish real YouTube playback, ads or sign-in reliability. Full professional DJ-suite parity remains unimplemented as detailed above.
