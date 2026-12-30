# TwoTabDJ Studio 0.5.2 — Windows preview

One standalone Windows x64 EXE. Requires installed Chrome or Edge, no extension/Developer Mode. Open the EXE, use the two app-owned browser tabs to select content, and control them from the main DJ console. AUTO DJ opens the previous automation panel separately. Closing AUTO DJ hides its window without interrupting playback. Press POČNI once when one real clip plays and the other is paused.

Manual DJ: Play/Pause, seek, saved cue, four hot cues, IN/OUT and measured beat loops, loop length controls, tempo and pitch lock, tempo sync, three-band EQ/filter, channel/master gains and equal-power crossfader. Recent signal waveform and estimated BPM/key are shown. Any manual playback/mix command takes control from Auto DJ.

Auto DJ keeps advertisement readiness checks and starts a fallback transition at media position 2:30 if no earlier transition was selected and the next actual clip is ready. This is media position, not time since Start; the fade duration follows. If the next item is an ad/unready, it waits for paused actual content.

Verification: GitHub Windows runner tests actual native controls and two real Chrome pages with locally generated nonmusical calibration pulses/noise, plus the complete existing Auto workflow regression. This is NOT a claim that real YouTube music, every advertisement or Google sign-in works end-to-end. Earlier anonymous YouTube testing was blocked by a sign-in gate. No login bypass is included.

Limitations: browser-seek loops are not sample seamless; Sync matches measured tempo, not professional downbeat analysis; BPM/key use a sampled segment. No stems, recording/export or separate headphone output. YouTube pages open in a normal separate Chrome/Edge window rather than an embedded player. Binary is unsigned; Windows may show a reputation prompt. No music is downloaded or bundled.
