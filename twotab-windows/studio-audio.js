// Device routing and explicit recording only. No network requests or audio assets.
class StudioAudio {
  constructor(get) {
    this.get=get;this.master='';this.cueId='';this.cueOn=false;this.cueLevel=.3;
    this.outputs=[];this.permission='';this.error='';this.route=null;this.routeWanted=false;
    this.cue=null;this.recording=false;this.packets=[];this.dropped=0;this.rec=null;
    this.devices();
    navigator.mediaDevices?.addEventListener('devicechange',()=>{this.cueOn=false;this.dropCue();this.devices();this.error='Promenjen audio uređaj. Ponovo proveri izlaze i uključi slušalice.';});
  }
  async devices(){try{this.outputs=(await navigator.mediaDevices.enumerateDevices()).filter(d=>d.kind==='audiooutput').map(d=>({id:d.deviceId,name:d.label||'Audio izlaz',group:d.groupId}));}catch(e){this.error=e.message;}}
  requestDevices(){
    if(this.permission==='pending')return;this.permission='pending';
    navigator.mediaDevices.getUserMedia({audio:true}).then(s=>{s.getTracks().forEach(t=>t.stop());this.permission='granted';return this.devices();}).catch(e=>{this.permission='denied';this.error=e.message;});
  }
  configure(master,cue,on,level){
    const canonical=x=>x==='default'?'':x;
    master=canonical(master);cue=canonical(cue);
    const m=this.outputs.find(d=>canonical(d.id)===master),c=this.outputs.find(d=>canonical(d.id)===cue);
    if(on&&(!cue||cue===master||(m?.group&&m.group===c?.group)))throw Error('Za odvojeno preslušavanje izaberi drugi fizički izlaz.');
    if(this.master!==master){this.master=master;this.route=null;}
    if(this.cueId!==cue){this.cueId=cue;this.dropCue();}
    this.routeWanted=true;this.cueOn=!!on;this.cueLevel=Math.max(0,Math.min(1,level));this.error='';this.tick();return this.status();
  }
  dropCue(){if(this.cue){try{this.cue.source.disconnect(this.cue.gain);this.cue.gain.disconnect();this.cue.audio.pause();this.cue.audio.srcObject=null;}catch{}}this.cue=null;}
  dropRecord(){if(this.rec){for(const n of this.rec.nodes){try{n.input.disconnect(n.processor);n.processor.disconnect();}catch{}}}this.rec=null;}
  reset(){this.dropCue();this.dropRecord();this.route=null;}
  tick(){
    const a=this.get();
    if(!a.v)return;
    if(this.routeWanted&&(!this.route||this.route.ctx!==a.ctx||this.route.v!==a.v||this.route.master!==this.master)){
      const route=this.route={ctx:a.ctx,v:a.v,master:this.master};
      Promise.all([a.v.sinkId!==this.master?a.v.setSinkId?.(this.master):undefined,a.ctx&&a.ctx.sinkId!==this.master?a.ctx.setSinkId?.(this.master):undefined]).catch(e=>{if(this.route===route)this.error='Izlaz: '+e.message;});
    }
    if(!this.cueOn||a.ad){this.dropCue();}
    else if(a.ctx&&a.source){
      if(this.cue?.source!==a.source)this.dropCue();
      if(!this.cue){
        const gain=a.ctx.createGain(),dest=a.ctx.createMediaStreamDestination(),audio=new Audio();gain.gain.value=0;
        a.source.connect(gain);gain.connect(dest);audio.srcObject=dest.stream;
        const current=this.cue={source:a.source,gain,dest,audio,ready:false};
        audio.setSinkId(this.cueId).then(()=>{if(this.cue!==current)return;return audio.play();}).then(()=>{if(this.cue===current)current.ready=true;}).catch(e=>{this.error='Slušalice: '+e.message;this.cueOn=false;this.dropCue();});
      }
      this.cue.gain.gain.setTargetAtTime(this.cue.ready?this.cueLevel:0,a.ctx.currentTime,.01);
    }
    if(!this.recording){this.dropRecord();return;}
    if(!a.ctx||!a.source)return;
    if(this.rec?.source!==a.source||this.rec?.fx!==a.meter){this.dropRecord();this.rec={source:a.source,fx:a.meter,nodes:[]};
      this.tap(a.source,false,a);if(a.meter)this.tap(a.meter,true,a);
    }
  }
  tap(input,processed,a){
    const p=a.ctx.createScriptProcessor(4096,2,1);let anchor=0,frames=0;
    p.onaudioprocess=e=>{
      e.outputBuffer.getChannelData(0).fill(0);
      const now=this.get();if(!this.recording||now.ad||now.fxActive!==processed)return;
      const n=e.inputBuffer.length,rate=e.inputBuffer.sampleRate;
      const clock=a.ctx.getOutputTimestamp?.();
      const observed=performance.timeOrigin+(clock?.performanceTime||performance.now())+((e.playbackTime||a.ctx.currentTime)-(clock?.contextTime||a.ctx.currentTime))*1000;
      if(!anchor||Math.abs(anchor+frames/rate*1000-observed)>180){anchor=observed;frames=0;}
      const time=anchor+frames/rate*1000;frames+=n;
      const l=e.inputBuffer.getChannelData(0),r=e.inputBuffer.getChannelData(Math.min(1,e.inputBuffer.numberOfChannels-1));
      const volume=processed?1:(now.v.muted?0:now.v.volume);
      const bytes=new Uint8Array(n*4),view=new DataView(bytes.buffer);
      for(let i=0;i<n;i++){view.setInt16(i*4,Math.round(Math.max(-1,Math.min(1,l[i]*volume))*32767),true);view.setInt16(i*4+2,Math.round(Math.max(-1,Math.min(1,r[i]*volume))*32767),true);}
      let raw='';for(let i=0;i<bytes.length;i+=8192)raw+=String.fromCharCode(...bytes.subarray(i,i+8192));
      if(this.packets.length>=96){this.packets.shift();this.dropped++;}
      this.packets.push({time,rate,data:btoa(raw)});
    };
    input.connect(p);p.connect(a.ctx.destination);this.rec.nodes.push({input,processor:p});
  }
  record(on){this.recording=!!on;if(on){this.packets=[];this.dropped=0;}this.tick();return this.status();}
  pull(){const packets=this.packets;this.packets=[];return {packets,dropped:this.dropped,recording:this.recording};}
  status(){return {outputs:this.outputs,permission:this.permission,error:this.error,master:this.master,cueId:this.cueId,cueOn:this.cueOn,cueReady:!!this.cue?.ready,cueLevel:this.cueLevel,recording:this.recording,dropped:this.dropped};}
}
