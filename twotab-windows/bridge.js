(() => {
  if (window !== window.top || window.__twoTabDJ || !['www.youtube.com','youtube.com','m.youtube.com','127.0.0.1','localhost'].includes(location.hostname)) return;
  const slot = '__SLOT__';
  let gain = 0, pending = false, id = '', revision = 0, error = '';
  let analysis = null, sourceVideo = null, ctx = null, stream = null;
  let lastSound = 0, average = 0, rms = 0;
  const bound = new WeakSet();
  const video = () => document.querySelector('video.html5-main-video') || document.querySelector('video');
  function apply() {
    if(!document.title.startsWith('['+slot+'] ')) document.title='['+slot+'] '+document.title;
    const v = video(); if (!v) return;
    if (!bound.has(v)) {
      bound.add(v);
      v.addEventListener('play',apply);
      v.addEventListener('volumechange',apply);
    }
    if (Math.abs(v.volume - gain) > .005) v.volume = gain;
    if (v.muted !== (gain === 0)) v.muted = gain === 0;
  }
  function resetAnalysis() {
    try { stream?.getTracks().forEach(t => t.stop()); ctx?.close(); } catch {}
    analysis = sourceVideo = ctx = stream = null; average = rms = 0;
  }
  function sample(v) {
    if (gain <= 0 || v.paused || v.readyState < 3) { rms = 0; return; }
    if (sourceVideo !== v) {
      resetAnalysis(); sourceVideo = v;
      try {
        // A separate read-only stream: never reroutes or replaces YouTube audio.
        stream = v.captureStream();
        if (!stream.getAudioTracks().length) { resetAnalysis(); return; }
        ctx = new AudioContext();
        analysis = ctx.createAnalyser(); analysis.fftSize = 1024;
        ctx.createMediaStreamSource(stream).connect(analysis);
        ctx.resume().catch(() => {});
      } catch { resetAnalysis(); sourceVideo = v; }
    }
    if (!analysis || ctx.state !== 'running') return;
    const data = new Float32Array(analysis.fftSize); analysis.getFloatTimeDomainData(data);
    rms = Math.sqrt(data.reduce((s,x) => s + x*x, 0) / data.length);
    average = average * .97 + rms * .03;
    if (rms > .008) lastSound = Date.now();
  }
  function state() {
    const v = video(), key = new URL(location.href).searchParams.get('v') || '';
    if (key !== id) { id = key; revision++; error = ''; resetAnalysis(); }
    if (!v) return {id, revision, pending, hasVideo:false};
    apply(); sample(v);
    return { id, revision, pending, hasVideo:true,
      title: document.querySelector('h1.ytd-watch-metadata')?.textContent?.trim() || document.title,
      paused:v.paused, ended:v.ended, seeking:v.seeking, time:v.currentTime,
      duration:Number.isFinite(v.duration) ? v.duration : 0, ready:v.readyState,
      ad:!!document.querySelector('.ad-showing,.ad-interrupting'),
      error:v.error?.message || error, volume:v.volume, decodedAudioBytes:v.webkitAudioDecodedByteCount || 0,
      blockReason:v.readyState===0 && /sign in to confirm you.re not a bot/i.test(document.body?.innerText || '') ? 'YouTube requires sign-in to confirm you are not a bot' : '',
      analysis:!!analysis && ctx.state === 'running' && lastSound > Date.now()-4000,
      rms, dip:average>.012 && rms<average*.55,
      quiet:rms<.006 && lastSound>Date.now()-2500 };
  }
  const api = {
    state,
    gain(value) { gain = Math.max(0,Math.min(1,Number(value)||0)); apply(); return state(); },
    pause() { video()?.pause(); return state(); },
    play() { error=''; const v=video(); if(v) v.play().catch(e=>error=e.message); return state(); },
    seek(t) { const v=video(); if(v) v.currentTime=t; return state(); },
  };
  window.__twoTabDJ = api;
  document.addEventListener('yt-navigate-start', () => { pending=true; });
  document.addEventListener('yt-navigate-finish', () => { pending=false; });
  new MutationObserver(apply).observe(document,{subtree:true,childList:true});
  document.addEventListener('ended', e => {
    if (e.target===video() && !document.querySelector('.ad-showing,.ad-interrupting')) e.stopImmediatePropagation();
  }, true);
  setInterval(apply, 100);
})();

