# TwoTabDJ Studio 0.7.2 — verified release

## User scope
Study ten leading DJ tools and integrate useful capabilities while retaining two YouTube tabs, manual console, separate Auto DJ and explicit POČNI. User explicitly removed the 2:30 limit. User wants a world-leading complete suite; do not claim that scope has been fulfilled or assert professional/human-DJ equivalence.

## Implemented
- Removed the 150-second cutoff from all runtime scheduling. Timing uses a fresh sustained energy drop after the opening or an ending window accounting for playback rate and complete fade. Only measured accent cycles affect ending alignment.
- Ranks executable transition combinations, with reasons and conservative fallback; preserves bass/EQ/filter/echo/reverb combinations from 0.6.1.
- Performans panel: eight persistent hot cues, migration of old four-slot banks; optional measured-grid cue/loop quantization; +/-4 and +/-16 beat jumps; 16/32-beat loops; independent echo/reverb controls; output peak meters; readable control feedback.
- Corrected panel row stretching and quantization label clipping after screenshot inspection.
- Native tempo is retained through playback-rate changes while a new measurement window is collected. Tempo confidence and beat-phase confidence are separate. Quantization and phase correction require measured phase evidence.
- Transient smoothing and phase-supported octave correction address every-second-pulse locking after browser pitch preservation. Unit tests include fractional-rate alternating and time-jittered pulses.
- Test signala launches isolated local calibration with a separate browser profile, preserving the user's prepared tabs.
- Existing two actual Chrome/Edge tabs, preparation, ads/readiness guards, POČNI, manual console, cue restoration, auto continuation, ending behavior and bounded sparse-tail loop retained.

## Review
Official documentation for rekordbox, Serato DJ Pro, VirtualDJ, Traktor Pro, djay Pro, Mixxx, DJUCED, Engine DJ Desktop, DJ.Studio and Ableton Live reviewed. Mapping and explicit omissions in twotab-windows/FEATURE_REVIEW.md. No hands-on comparative test of all ten is claimed. Proprietary code/models are not copied.

## Verified release
Source: 786a850cf58e46c8079f4a923df38df1da2a067f
Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52784120835
Job: 163380308188
All workflow steps succeeded, including publication. Direct download:
https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-0.7.2/TwoTabDJ-0.7.2.exe
Size: 51,761,612 bytes
SHA256: aaaf04a0bae99e30c582d7c2b97f9d33de3ef963496d0bf08e10f4e9f4b2f0d2
Downloaded Actions binary size/hash match the published release asset's size/digest. Release is public, prerelease=true, draft=false, target source matches above.

Windows suites: manual PASS 86 checks; automatic strategy/effects/bridge PASS 82 checks; Auto regression PASS 57 checks, six transitions; interactive passed=true/ui=true. Combined ten completed automatic transitions across mix and Auto suites. Combined 225 assertions include repeated planner cases; they are not 225 independent end-to-end scenarios. DSP unit tests passed including jittered fractional-rate pulses. Fresh native 120 BPM estimates after a sustained 1.04 speed change measured about 119.7–119.8 BPM, with distinct beat-phase confidence. Screenshots of the actual native main console and Performans panel inspected; clipped quantization text and oversized effect rows corrected.

Evidence artifact: 18253728932; binary artifact: 18255970020. Durable JSON reports saved under verification/twotab-0.7.2-*.json. These prove local calibration behavior, not real YouTube music/ad/sign-in operation.

## Prior checks and failures
0.7.0 and 0.7.1 passed all three Windows suites (85 manual, 81 mix, 57 Auto; ten automatic transitions combined). 0.7.1 published successfully. Subsequent repeated testing caught intermittent half-tempo loss after a sustained 1.04 speed change; 0.7.2 corrects it and includes strengthened diagnostics/tests. Never present old successful runs as proof of the final binary.

## Limitations
Only local nonmusical calibration, actual Chrome transport/audio graphs, native Windows controls and simulated ad states are exercised. No protected music fetched. Real YouTube music/ads/sign-in and the user's physical Windows 10 laptop remain unverified. No stems, semantic verse/chorus/vocal/wordplay model, scratching/DVS, MIDI hardware, isolated headphone routing, full-track waveform/look-ahead, whole-playlist arrangement or recording/export. Binary remains unsigned preview. Not the best DJ application or a complete professional-suite replacement.
