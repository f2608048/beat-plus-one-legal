const assert=require('node:assert/strict');
const RhythmAnalyzer=require('./analysis.js');
function measure(make,duration=18){const a=new RhythmAnalyzer(),sr=48000,block=2048;for(let p=0;p<duration*sr;p+=block){let x=new Float32Array(Math.min(block,duration*sr-p));for(let i=0;i<x.length;i++)x[i]=make((p+i)/sr);a.process(x,sr,(p+x.length)/sr);}return a.result();}
for(const bpm of [80,100,120,150,180]){
 const p=60/bpm;const r=measure(t=>{let q=t%p;return q<.055?.45*Math.exp(-q*65)*Math.sin(t*2*Math.PI*1000):0;});
 console.log('calibration pulse',bpm,r.bpm,r.bpmConfidence);assert(Math.abs(r.bpm-bpm)<2);assert(r.bpmConfidence>.4);
}
let seed=42;const noise=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return (seed/4294967296-.5)*.1;};
const n=measure(noise);console.log('noise',n.bpm,n.bpmConfidence);assert.equal(n.bpm,0);
const silence=measure(()=>0);assert.equal(silence.bpm,0);assert.equal(silence.key,'');
const chord=measure(t=>[261.625565,329.627557,391.995436].reduce((s,f)=>s+.06*Math.sin(2*Math.PI*f*t),0));
console.log('isolated major triad',chord.key,chord.keyConfidence);assert.equal(chord.keyIndex,0);assert.equal(chord.keyMinor,false);
console.log('PASS: five pulse tempos, noise/silence rejection, isolated triad spectral classification');

const steady=measure(t=>{let q=t%.5;return q<.055?.45*Math.exp(-q*65)*Math.sin(t*2*Math.PI*1000):0;},24);
assert.equal(steady.lowEnergy,false,'regular spaces between beats are not an energy break');
const drop=measure(t=>{let q=t%.5;return (t<26?1:.1)*(q<.055?.45*Math.exp(-q*65)*Math.sin(t*2*Math.PI*1000):0);},30);
assert.equal(drop.lowEnergy,true,'sustained energy reduction is detected');
console.log('PASS: multi-beat energy window rejects ordinary beat gaps and detects sustained reduction');

const bass=measure(t=>.1*Math.sin(2*Math.PI*90*t));
const mid=measure(t=>.1*Math.sin(2*Math.PI*1000*t));
assert(bass.bassRatio>.95&&mid.midRatio>.95,'spectral bands distinguish isolated calibration tones');
assert(n.flatness>.35&&n.keyIndex<0,'white noise is not assigned a musical key');
assert(steady.tempoStability>.95&&steady.accentPeriod===0,'equal pulses have stable tempo but no invented bar accent');
const accents=measure(t=>{const q=t%.5,beat=Math.floor(t/.5);return q<.055?(beat%4===0?.7:.2)*Math.exp(-q*65)*Math.sin(2*Math.PI*1000*t):0;},24);
assert.equal(accents.accentPeriod,4,'four-pulse accent cycle detected');
assert(accents.accentConfidence>.4);
assert(drop.boundaryTime>=26&&drop.boundaryTime<=30,'energy boundary anchored in sampled time');
console.log('PASS: spectral bands, noise key rejection, tempo stability, measured accent cycle, energy boundary');

{
  const a=new (require("./analysis.js"))();a.bpm=120;a.bpmConfidence=.9;a.beatOrigin=.2;a.tempoHistory=[120,120,120];a.tempoStability=.99;
  a.rebaseRate(1,1.04);
  if(Math.abs(a.bpm/1.04-120)>1e-8||Math.abs(a.beatOrigin*1.04-.2)>1e-8)throw Error('Rate change must retain native measured tempo and phase');
  if(a.levels.length||a.accentPeriod||a.boundaryTime>=0)throw Error('Rate change must not retain stale timing history');
  a.rebaseRate(1.04,1);if(Math.abs(a.bpm-120)>1e-8)throw Error('Rate rebase round trip');
  console.log('PASS: native measured tempo and phase survive playback-rate changes while fresh analysis restarts');
}

const stretched=measure(t=>{const p=60/124.8,q=t%p,k=Math.floor(t/p);return q<.055?(k%2?.25:.45)*Math.exp(-q*65)*Math.sin(2*Math.PI*1000*t):0;},20);
assert(Math.abs(stretched.bpm/1.04-120)<2,'alternating stretched transients retain the native pulse rather than its half-tempo');
assert(stretched.beatConfidence>.4,'grid phase has its own confidence measurement');
console.log('PASS: fractional-rate alternating pulses reject half-tempo locking');

const jittered=measure(t=>{const p=60/124.8,k=Math.round(t/p),q=t-(k*p+(k%2?.012:-.012));return q>=0&&q<.055?(k%2?.25:.45)*Math.exp(-q*65)*Math.sin(2*Math.PI*1000*t):0;},20);
assert(Math.abs(jittered.bpm/1.04-120)<2,'onset timing jitter does not cause half-tempo locking');
console.log('PASS: shifted stretched calibration transients preserve native pulse');


assert(steady.analysisStart>=0&&steady.analysisEnd>23.8&&steady.analysisEnd<24.1,'streaming sample coverage uses actual media timestamps');
const jumped=new (require('./analysis.js'))();jumped.process(new Float32Array(4410),44100,50);assert(jumped.result().analysisStart>=49.8&&jumped.result().analysisEnd<=50,'unheard intro is not marked analysed after a seek');
console.log('PASS: measured coverage excludes unheard audio');
