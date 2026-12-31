const vm=require('node:vm'),fs=require('node:fs'),assert=require('node:assert/strict');
class Buffer{constructor({length,sampleRate,numberOfChannels}){this.length=length;this.sampleRate=sampleRate;this.numberOfChannels=numberOfChannels;this.duration=length/sampleRate;this.channels=Array.from({length:numberOfChannels},()=>new Float32Array(length));}getChannelData(c){return this.channels[c];}}
const context={window:{},AudioBuffer:Buffer,Math,Number,Float32Array,ArrayBuffer,DataView};
vm.runInNewContext(fs.readFileSync(__dirname+'/local-remix.js','utf8'),context);
const input=new Buffer({length:44100*5,sampleRate:44100,numberOfChannels:2});for(let c=0;c<2;c++)for(let i=0;i<input.length;i++)input.channels[c][i]=1.1*Math.sin(2*Math.PI*(300+c*100)*i/44100);
const original=input.channels[0].slice();const roll=context.window.localRemix.rollBuffer(input,1,120);
assert.equal(roll.length,88200);assert.equal(roll.duration,2);assert.deepEqual(input.channels[0],original);
for(const x of roll.channels){for(const sample of x)assert(Number.isFinite(sample)&&Math.abs(sample)<=.900001);assert.equal(Math.abs(x[0]),0);assert.equal(Math.abs(x.at(-1)),0);}
assert.throws(()=>context.window.localRemix.rollBuffer(input,4.9,120));assert.throws(()=>context.window.localRemix.rollBuffer(input,0,0));
console.log('PASS: four measured beats, stereo preservation, bounded finite PCM, click ramps, unchanged original and invalid-cue rejection');
(async()=>{
 let resolve,selected=0;const decoded=new Promise(r=>resolve=r),video={currentTime:2,pause(){}};
 context.document={querySelector:()=>video};context.window.localAudio={decode:()=>decoded,base:'http://localhost/',select(){selected++;},status:()=>({current:'original'})};
 context.TwoTabPitch={processOffline:async({input})=>input};context.URL={revokeObjectURL(){}};
 const operation=context.window.localRemix.pitch(1);assert(context.window.localRemix.status().busy);
 context.window.localRemix.restore();resolve(input);await operation;
 assert.equal(selected,1,'cancelled render must not replace the restored original');assert.equal(context.window.localRemix.status().busy,false);
 console.log('PASS: restoring original cancels application of an unfinished render');
})().catch(e=>{console.error(e);process.exitCode=1;});
