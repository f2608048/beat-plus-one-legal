# Professional DJ feature review — 30 December 2026

This is a review of official product documentation, not hands-on testing of all ten products. No third-party code, commercial algorithms, trademarks or music assets are copied into TwoTabDJ. Feature availability in other products can depend on editions, hardware and streaming-provider restrictions. The ten entries include tools with different purposes; they are not an objective world ranking.

| Product / official source | Relevant documented capability | TwoTabDJ implementation and boundary |
|---|---|---|
| [rekordbox](https://rekordbox.com/en/feature/overview/) | BPM/grid, key/phrase analysis and preparation | Sampled BPM/key already present. Added measured-grid cue/loop quantization. No semantic phrase model, whole-track overview or CDJ USB export. |
| [Serato DJ Pro](https://serato.com/dj/pro) | Performance pads, beat jump, FX, stems, DVS | Expanded to eight persistent hot cues and measured-tempo jumps. No stems/DVS/scratch engine. |
| [VirtualDJ](https://virtualdj.com/products/virtualdj/features.html) | Automix, transition editing, video and karaoke | Adaptive automatic two-deck mixing, now without a 150-second cutoff. No karaoke/video compositor or full automix timeline. |
| [Traktor Pro](https://www.native-instruments.com/products/traktor-pro/) | Beat loops/jumps, effects combinations, remix decks | Added 16/32-beat loops, jumps and independent manual echo/reverb; retains existing EQ/filter. No proprietary stretching or Remix Deck clone. |
| [djay Pro](https://www.algoriddim.com/djay-pro-windows) | Track structure, phrase sync, Automix, Neural Mix | Automatic alternatives compare measured tempo, spectrum, density and key. No equivalent TrackSense/Neural Mix models or guarantee of verse/drop recognition. |
| [Mixxx](https://mixxx.org/features/) | Quantization, loops, hot cues, sync, Auto DJ | Quantization and beat jumps use actual stable estimates; unavailable rhythm does not produce a fabricated grid. No MIDI/HID or vinyl driver support. |
| [DJUCED](https://www.djuced.com/djuced/) | Music assistant, stems, learning aids | UI exposes transition choice/reasons and readiness, retaining conservative fallback. No stems or academy content. |
| [Engine DJ Desktop](https://enginedj.com/software/enginedj-desktop) | Cue/loop library preparation and waveform information | Local per-video cue/loop metadata remains persistent and migrates four to eight slots. Live analysis only, no complete waveform/USB ecosystem. |
| [DJ.Studio](https://dj.studio/automix) | Key/BPM-aware ordering and editable transitions on a timeline | Displays ranked executable transition combinations and reasons for the current two decks. No whole-playlist reordering or rendered mix export. |
| [Ableton Live](https://www.ableton.com/en/live/what-is-live) | Live effect combinations, tempo-linked performance | Independent live delay/reverb and combined automatic effect plans. No instruments, clip DAW, plugin host, Ableton Link or producer workstation. |

## 0.7.0 delivery scope

Two ordinary app-owned YouTube browser tabs; manual console; separate Auto panel with explicit POČNI; valid-pair activation; no fixed 2:30 limit. Transition scheduling responds to fresh measured sustained energy changes after the opening, otherwise reserves an ending window for startup and the full fade. Recurring accent alignment is only used when measured; it is not presented as song-section recognition.

Manual additions: eight hot cues, optional quantization, beat jumps, longer loops, combined echo/reverb controls and dBFS output peak meters. Ranked plans compare executable alternatives with conservative fallback and bounded incoming length. The separate diagnostic uses local calibration signals and does not claim YouTube certification.

## Evidence boundary

Windows/Chrome calibration checks exercise actual native controls, browser transport and processed audio signals, with simulated ad-state DOM. They do not establish real YouTube music, advertisements, account login, arbitrary music analysis accuracy, professional low-latency performance or physical audio device quality. No protected music is fetched in development/tests. No external music is bundled. Stems, semantic song structure, DVS, scratching, dedicated headphone routing, MIDI hardware, library ecosystem and export/recording remain unimplemented. TwoTabDJ is not claimed to be the best DJ application or a replacement for every professional suite.
