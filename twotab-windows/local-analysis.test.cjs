const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const RhythmAnalyzer=require('./analysis.js');
const sr=44100,seconds=45,pcm=new Float32Array(sr*seconds);
for(let i=0;i<pcm.length;i++){const t=i/sr,q=t%.5;pcm[i]=(t<26?1:.1)*(q<.055?.45*Math.exp(-q*65)*Math.sin(t*2*Math.PI*1000):0);}
let plays=0,seeks=0;
const video={duration:seconds,paused:true,play(){plays++;},addEventListener(){}};
Object.defineProperty(video,'currentTime',{get:()=>3,set:()=>seeks++});
const info={textContent:''},canvas={width:800,height:140,getContext:()=>({clearRect(){},beginPath(){},moveTo(){},lineTo(){},stroke(){}})};
const context={window:{},RhythmAnalyzer,document:{querySelector:s=>s==='video'?video:s==='#info'?info:canvas},location:{href:'http://localhost/authorized-local/deck?v=fixture'},URL,Float32Array,ArrayBuffer,DataView,Map,Math,Promise,setTimeout,
 fetch:async url=>{assert.equal(url,'http://localhost/authorized-local/media/fixture');return {ok:true,arrayBuffer:async()=>new ArrayBuffer(0)};},
 OfflineAudioContext:class{async decodeAudioData(){return {duration:seconds,length:pcm.length,sampleRate:sr,numberOfChannels:1,getChannelData:()=>pcm};}}};
vm.runInNewContext(fs.readFileSync(__dirname+'/local-audio.js','utf8'),context);
(async()=>{
 await context.window.localAudio.analyze();const s=context.window.localAudio.status();
 assert.equal(s.error,'');assert.equal(s.progress,1);assert.equal(s.summary.duration,seconds);assert(Math.abs(s.summary.bpm-120)<2);
 assert(s.summary.windows.length>=11);assert(s.summary.windows.at(-1).analysisEnd>44.9);
 assert(s.summary.windows.some(x=>x.lowEnergy&&x.boundaryTime>=26&&x.boundaryTime<31));
 assert(s.overview.length>=590);assert.equal(plays,0);assert.equal(seeks,0);assert.equal(video.paused,true);
 context.window.localAudio.select(null,'original',3);assert.equal(context.window.localAudio.status().progress,0);assert.equal(context.window.localAudio.status().summary.duration,undefined,'changing source invalidates its old complete profile');
 console.log('PASS: complete local PCM coverage, tempo, measured energy boundary, full overview, unchanged playback and cue');
})().catch(e=>{console.error(e);process.exitCode=1;});
