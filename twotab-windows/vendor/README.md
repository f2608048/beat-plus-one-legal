# SoundTouchJS local pitch engine

Pinned @soundtouchjs/audio-worklet 2.1.1 (MPL-2.0), source: https://github.com/cutterbl/SoundTouchJS/tree/master/packages/audio-worklet . The prebuilt processor is copied unchanged from the package; soundtouch-api.js is an unmodified API bundle produced by esbuild 0.25.12. Copyright/license headers are retained. The license is also packaged in the extracted engine's licenses directory.

Rebuild here with `npm ci --ignore-scripts` and `node rebuild.cjs`. Package lock pins registry integrity hashes. No runtime network access or music download is used. The application exposes only local-file ±1 semitone preparation. This is not formant-aware vocal correction and does not promise transparent processing for arbitrary music. New pitch and roll variants remain paused until explicitly played. Automatic pitch/roll insertion is not claimed by this development candidate.
