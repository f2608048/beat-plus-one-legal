# TwoTabDJ Studio 0.6.1 — adaptive Auto DJ preview

Standalone Windows x64 EXE; needs installed normal Chrome/Edge. Close the previous app before opening. No extension, Developer Mode or separate .NET installation.

Keeps the manual DJ console, cues/hot cues, loops, tempo/pitch lock, EQ/filter, crossfader and separate Auto DJ window. AUTO DJ and POČNI become available only for a valid prepared pair (one audible real video playing, the other real video loaded and paused, no ad/error/seek). Already armed Auto can always be opened/stopped.

Auto chooses and combines transition duration, close-tempo alignment, bass exchange, filtering, midrange attenuation, echo or reverb based on live measurements of both streams. Includes sparse harmonic blends, dense-spectrum filter transitions, filtered echo for mismatched tempos, short ramps from silence and direct fade when audio processing cannot be used. Echo/reverb are real audio effects, with cleanup on completion/cancellation. Incoming selected cue is retained.

POČNI remains explicit. Automatic switching stays armed between replacements. Transition starts by media position 2:30 when next actual content is ready; a measured accent may bring this earlier. Ads/unready content remain blocked. A bounded sparse-rhythm tail loop may bridge a short preparation gap.

Validation uses actual Windows native controls and Chrome pages with nonmusical local calibration audio and simulated ad DOM states. Includes real measured strategy selection, output filter/echo/reverb behavior and the existing Auto regression. It does not verify real YouTube music, Google sign-in, every ad, or physical speaker sound on the user's Windows 10 laptop.

This is a rule-based adaptive preview, not a complete professional DJ suite. No semantic lyric/wordplay/vocal detection, stem separation, full-track structure analysis, scratch/backspin, guaranteed seamless YouTube loops, separate headphone routing, recording/export or guaranteed human-DJ-quality transitions. No copyrighted music is downloaded or bundled. Binary is unsigned; Windows may show a reputation prompt.
