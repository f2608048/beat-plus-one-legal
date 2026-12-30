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
