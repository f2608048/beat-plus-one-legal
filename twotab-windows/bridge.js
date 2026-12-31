(() => {
  if(window!==window.top||window.__twoTabDJ||!['www.youtube.com','youtube.com','m.youtube.com','127.0.0.1','localhost'].includes(location.hostname))return;
  const slot='__SLOT__';
  let managed=false,gain=1,saved=null,pending=false,id='',revision=0,error='',audioError='',wasAd=false;
  let ctx=null,stream=null,processor=null,source=null,captureInput=null,sourceVideo=null,retryAt=0,lastMediaTime=-1,lastRate=1;
  let lastPeak=0;let rhythm=new RhythmAnalyzer();let schedule=null;let scheduled=false;let cueFloor=0;
  const video=()=>document.querySelector('video.html5-main-video')||document.querySelector('video');
  const ad=()=>!!document.querySelector('.ad-showing,.ad-interrupting');
  let loopStart=0,loopEnd=0,loopEnabled=false,loopCycles=0,lastLocalSource='';
  let echoWet=0,reverbWet=0,echoBeat=.5,dryLevel=1;
  let fxWanted=false,fxActive=false,fx=null,eq={low:0,mid:0,high:0,filter:0};
  const studio=new StudioAudio(()=>({ctx,source,v:video(),meter:fx?.meter,fxActive,ad:ad()}));
  function dropFx(){
    if(fx){try{source?.disconnect(fx.low);for(const n of Object.values(fx))n.disconnect?.();}catch{}}
    fx=null;fxActive=false;
  }
  function configureFx(){
    if(!fxWanted||!ctx||!source)return;
    if(!fx){
      const low=ctx.createBiquadFilter(),mid=ctx.createBiquadFilter(),high=ctx.createBiquadFilter();
      low.type='lowshelf';low.frequency.value=120;mid.type='peaking';mid.frequency.value=1000;mid.Q.value=1;high.type='highshelf';high.frequency.value=4000;
      const hp=ctx.createBiquadFilter(),lp=ctx.createBiquadFilter(),volume=ctx.createGain(),meter=ctx.createAnalyser();
      const dry=ctx.createGain(),sum=ctx.createGain(),delay=ctx.createDelay(2),feedback=ctx.createGain(),echo=ctx.createGain(),send=ctx.createGain(),space=ctx.createConvolver(),spaceGain=ctx.createGain(),limiter=ctx.createDynamicsCompressor();
      hp.type='highpass';lp.type='lowpass';hp.Q.value=.707;lp.Q.value=.707;volume.gain.value=0;meter.fftSize=512;
      feedback.gain.value=.3;echo.gain.value=0;spaceGain.gain.value=0;send.gain.value=0;dry.gain.value=1;
      limiter.threshold.value=-1;limiter.knee.value=0;limiter.ratio.value=20;limiter.attack.value=.003;limiter.release.value=.1;
      const impulse=ctx.createBuffer(2,Math.floor(ctx.sampleRate*.9),ctx.sampleRate);let seed=73;
      for(let ch=0;ch<2;ch++){const data=impulse.getChannelData(ch);for(let i=0;i<data.length;i++){seed=(Math.imul(seed,1664525)+1013904223)>>>0;data[i]=(seed/4294967296-.5)*Math.exp(-i/ctx.sampleRate*7);}}
      space.buffer=impulse;
      source.connect(low);low.connect(mid);mid.connect(high);high.connect(hp);hp.connect(lp);
      lp.connect(dry);dry.connect(sum);lp.connect(send);send.connect(delay);delay.connect(feedback);feedback.connect(delay);delay.connect(echo);echo.connect(sum);
      send.connect(space);space.connect(spaceGain);spaceGain.connect(sum);
      sum.connect(volume);volume.connect(limiter);limiter.connect(meter);meter.connect(ctx.destination);
      fx={low,mid,high,hp,lp,volume,meter,dry,sum,delay,feedback,echo,send,space,spaceGain,limiter};
    }
    const t=ctx.currentTime;
    fx.delay.delayTime.setTargetAtTime(Math.max(.12,Math.min(1,echoBeat)),t,.02);
    fx.dry.gain.setTargetAtTime(dryLevel,t,.015);fx.send.gain.setTargetAtTime((echoWet>0||reverbWet>0)?dryLevel:0,t,.015);
    fx.echo.gain.setTargetAtTime(echoWet,t,.02);fx.spaceGain.gain.setTargetAtTime(reverbWet,t,.02);
    fx.low.gain.setTargetAtTime(eq.low,t,.015);fx.mid.gain.setTargetAtTime(eq.mid,t,.015);fx.high.gain.setTargetAtTime(eq.high,t,.015);
    fx.hp.frequency.setTargetAtTime(eq.filter>0?20*Math.pow(100,eq.filter):20,t,.02);
    fx.lp.frequency.setTargetAtTime(eq.filter<0?20000*Math.pow(.015,-eq.filter):20000,t,.02);
  }
  let scratchModuleContext=null;
  let scratchNode=null,scratchPending=false,scratchSeq=0,scratchAt=0,scratchSpeed=0,scratchSaved=null;
  async function scratchBegin(){
    if(!window.localAudio)throw Error('Scratch je dostupan za učitani lokalni fajl.');
    if(scratchPending||scratchNode)return;scratchPending=true;const seq=++scratchSeq;
    try{
      const b=await window.localAudio.scratchBuffer();if(seq!==scratchSeq)return;const v=video();
      scratchSaved={paused:v.paused,fxWanted,muted:v.muted,volume:v.volume};scratchAt=v.currentTime;
      if(!ctx){v.muted=true;await v.play();capture(v);if(!ctx){await new Promise(r=>setTimeout(r,150));capture(v);}v.pause();}
      if(!ctx||!source)throw Error('Audio putanja nije spremna. Pusti fajl jednom pa ponovi.');
      await ctx.resume();if(scratchModuleContext!==ctx){await ctx.audioWorklet.addModule(window.localAudio.base+'scratch-worklet.js');scratchModuleContext=ctx;}if(seq!==scratchSeq){scratchEnd();return;}
      v.pause();v.muted=scratchSaved.muted;if(!managed)control(scratchSaved.muted?0:scratchSaved.volume);captureInput?.disconnect(source);
      scratchNode=new AudioWorkletNode(ctx,'twotab-scratch',{numberOfInputs:0,numberOfOutputs:1,outputChannelCount:[2]});
      scratchNode.port.onmessage=e=>scratchAt=e.data.position/b.sampleRate;
      const channels=Array.from({length:Math.min(2,b.numberOfChannels)},(_,i)=>b.getChannelData(i).slice());
      scratchNode.port.postMessage({data:channels,position:scratchAt*b.sampleRate,rate:b.sampleRate,speed:scratchSpeed},channels.map(x=>x.buffer));scratchNode.connect(source);
      fxWanted=true;configureFx();fxActive=true;apply();
    }catch(e){audioError=e.message;scratchEnd();}finally{scratchPending=false;}
  }
  function scratchEnd(){
    scratchSeq++;scratchPending=false;if(scratchNode){scratchNode.disconnect();scratchNode.port.close();scratchNode=null;try{captureInput?.connect(source);}catch{}}
    if(scratchSaved){const v=video(),previous=scratchSaved;scratchSaved=null;if(v){v.currentTime=Math.max(0,Math.min(v.duration-.01,scratchAt));fxWanted=previous.fxWanted;if(!fxWanted)dropFx();apply();if(!previous.paused)v.play().catch(e=>audioError=e.message);}}
  }
  function rebaseRate(rate){if(Math.abs(lastRate-rate)>.0001){rhythm.rebaseRate(lastRate,rate);lastRate=rate;lastMediaTime=-1;}}
  function manualRate(value,keyLock=true){const v=video();if(v){if(!managed)control(v.muted?0:v.volume);v.preservesPitch=!!keyLock;v.playbackRate=Math.max(.5,Math.min(2,value));rebaseRate(v.playbackRate);}return state();}

  function release(){
    scratchEnd();clearTimeout(schedule);scheduled=false;loopEnabled=false;fxWanted=false;echoWet=reverbWet=0;dryLevel=1;dropFx();
    const v=video();managed=false;
    if(v&&saved){v.volume=saved.volume;v.muted=saved.muted;v.playbackRate=saved.rate;v.preservesPitch=saved.pitch;}
    saved=null;
  }
  function apply(){
    if(!document.title.startsWith('['+slot+'] '))document.title='['+slot+'] '+document.title;
    const v=video();if(!managed||!v)return;
    if(Math.abs(v.volume-gain)>.002)v.volume=gain;
    if(fxWanted){configureFx();if(fx&&ctx.state==='running'&&rhythm.recentRms>.000001)fxActive=true;}
    if(fxActive&&fx){fx.volume.gain.setTargetAtTime(gain,ctx.currentTime,.012);if(!v.muted)v.muted=true;}
    else if(v.muted!==(gain===0))v.muted=gain===0;
  }
  function control(value){
    const v=video();if(!v)return;
    if(!managed){saved={volume:v.volume,muted:v.muted,rate:v.playbackRate,pitch:v.preservesPitch};managed=true;}
    gain=Math.max(0,Math.min(1,value));apply();
  }
  function disconnect(){
    studio.reset();dropFx();
    try{processor?.disconnect();captureInput?.disconnect();source?.disconnect();stream?.getTracks().forEach(t=>t.stop());ctx?.close();}catch{}
    processor=source=captureInput=stream=ctx=sourceVideo=null;lastMediaTime=-1;
  }
  function capture(v){
    if(v.paused||v.readyState<3||ad())return;
    if(sourceVideo===v&&processor&&stream?.getAudioTracks().some(t=>t.readyState==='live'))return;
    if(Date.now()<retryAt)return;retryAt=Date.now()+3000;
    disconnect();
    try{
      stream=v.captureStream();if(!stream.getAudioTracks().length)throw Error('Nema dostupnog audio toka');
      sourceVideo=v;ctx=new AudioContext();captureInput=ctx.createMediaStreamSource(stream);source=ctx.createGain();captureInput.connect(source);
      // Independent read-only copy. Its output is silence; the original video audio is untouched.
      // A 512-frame analysis block lasts about 11 ms rather than 46 ms.
      // Shorter read-only blocks reduce one source of phase measurement quantization.
      processor=ctx.createScriptProcessor(512,1,1);
      processor.onaudioprocess=e=>{
        e.outputBuffer.getChannelData(0).fill(0);
        if(v.paused||v.seeking||v.readyState<3||ad())return;
        const t=v.currentTime;
        if(lastMediaTime>=0&&(t<lastMediaTime-.15||t-lastMediaTime>.6)){rhythm=new RhythmAnalyzer();}
        rebaseRate(v.playbackRate);
        lastMediaTime=t;const samples=e.inputBuffer.getChannelData(0);lastPeak=0;for(const x of samples)lastPeak=Math.max(lastPeak,Math.abs(x));rhythm.process(samples,e.inputBuffer.sampleRate,t/v.playbackRate);
      };
      source.connect(processor);processor.connect(ctx.destination);configureFx();ctx.resume().catch(e=>audioError=e.message);audioError='';
    }catch(e){audioError=e.message;disconnect();}
  }
  function state(){
    const key=new URL(location.href).searchParams.get('v')||'';
    if(key!==id){release();disconnect();rhythm=new RhythmAnalyzer();id=key;revision++;error='';audioError='';}
    const v=video();if(!v)return{id,revision,pending,hasVideo:false};
    if(window.localAudio&&v.currentSrc&&v.currentSrc!==lastLocalSource){lastLocalSource=v.currentSrc;release();disconnect();rhythm=new RhythmAnalyzer();retryAt=0;revision++;}
    const isAd=ad();
    if(isAd!==wasAd){disconnect();retryAt=0;if(isAd)rhythm=new RhythmAnalyzer();wasAd=isAd;}
    apply();capture(v);studio.tick();const measures=rhythm.result();
    measures.analysisStart*=v.playbackRate;measures.analysisEnd*=v.playbackRate;measures.bpm/=v.playbackRate;measures.beatOrigin*=v.playbackRate;measures.accentOrigin*=v.playbackRate;if(measures.boundaryTime>=0)measures.boundaryTime*=v.playbackRate;
    let fxRms=0,outputPeak=v.paused||v.muted?0:lastPeak*v.volume;if(fxActive&&fx){const data=new Float32Array(512);fx.meter.getFloatTimeDomainData(data);fxRms=Math.sqrt(data.reduce((a,b)=>a+b*b,0)/512);outputPeak=data.reduce((a,b)=>Math.max(a,Math.abs(b)),0);}
    const remix=window.localRemix?.status();const localStatus=window.localAudio?.status();const full=localStatus;
    if(full?.summary?.bpm&&measures.bpm===0){measures.bpm=full.summary.bpm;measures.bpmConfidence=full.summary.confidence;}
    const levels=rhythm.levels;const wave=[];for(let i=Math.max(0,levels.length-600);i<levels.length;i+=4)wave.push(levels[i]);
    return{id,revision,pending,hasVideo:true,title:document.querySelector('h1.ytd-watch-metadata')?.textContent?.trim()||document.title,
      sampledAt:performance.timeOrigin+performance.now(),paused:v.paused,ended:v.ended,seeking:v.seeking,time:v.currentTime,duration:Number.isFinite(v.duration)?v.duration:0,ready:v.readyState,
      ad:ad(),error:v.error?.message||error,volume:managed?gain:v.volume,muted:fxActive?gain===0:v.muted,rate:v.playbackRate,controlled:managed,scheduled,scratching:!!scratchNode,scratchPending,scratchAt,loopStart,loopEnd,loopEnabled,loopCycles,fxWanted,fxActive,fxRms,outputPeak,echoWet,reverbWet,dryLevel,eq,wave,
      blockReason:v.readyState===0&&/sign in to confirm you.re not a bot/i.test(document.body?.innerText||'')?'YouTube requires sign-in to confirm you are not a bot':'',
      remixBusy:remix?.busy||false,remixKind:remix?.kind||'original',remixError:remix?.error||'',pitchSemitones:remix?.semitones||0,local:!!window.localAudio,fullAnalyzing:full?.analyzing||false,fullAnalysisError:full?.error||'',fullProgress:full?.progress||0,fullDuration:full?.summary?.duration||0,fullBpm:full?.summary?.bpm||0,fullKey:full?.summary?.key||'',fullWave:full?.overview||[],fullWindows:full?.progress===1?full.summary.windows:[],analysisBlockMs:processor&&ctx?processor.bufferSize/ctx.sampleRate*1000:0,analysis:!!processor&&ctx?.state==='running',audioError,...measures};
  }
  window.__twoTabDJ={state,studio,
    scratchStart(){audioError='';scratchBegin().catch(e=>audioError=e.message);return state();},
    scratchRate(speed){scratchSpeed=Math.max(-4,Math.min(4,speed));scratchNode?.port.postMessage({speed:scratchSpeed});return state();},
    scratchStop(){scratchEnd();return state();},
    gain(value){control(value);return state();},
    manualRate,
    pitchLock(enabled){const v=video();if(v){if(!managed)control(v.muted?0:v.volume);v.preservesPitch=!!enabled;}return state();},
    loop(start,end,on){
      const v=video();loopStart=Math.max(0,Number(start)||0);loopEnd=Math.max(loopStart,Number(end)||0);
      loopEnabled=!!on&&loopEnd-loopStart>=.2&&!ad();
      if(loopEnabled&&v){if(!managed)control(v.muted?0:v.volume);if(v.currentTime<loopStart||v.currentTime>=loopEnd)v.currentTime=loopStart;}
      return state();
    },
    mixFx(low,mid,high,filter,echoAmount,spaceAmount,beat,dry=1,on=true){
      const v=video();eq={low:Math.max(-24,Math.min(12,low)),mid:Math.max(-12,Math.min(12,mid)),high:Math.max(-12,Math.min(12,high)),filter:Math.max(-1,Math.min(1,filter))};
      echoWet=Math.max(0,Math.min(.5,echoAmount));reverbWet=Math.max(0,Math.min(.4,spaceAmount));echoBeat=Math.max(.12,Math.min(1,beat));dryLevel=Math.max(0,Math.min(1,dry));fxWanted=!!on;
      if(!on){echoWet=reverbWet=0;dryLevel=1;dropFx();apply();}
      else if(v){if(!managed)control(v.muted?0:v.volume);capture(v);configureFx();apply();}
      return state();
    },
    fx(low,mid,high,filter,on=true){
      echoWet=reverbWet=0;dryLevel=1;
      const v=video();eq={low:Math.max(-12,Math.min(12,low)),mid:Math.max(-12,Math.min(12,mid)),high:Math.max(-12,Math.min(12,high)),filter:Math.max(-1,Math.min(1,filter))};
      fxWanted=!!on;
      if(!on){dropFx();apply();}
      else if(v){if(!managed)control(v.muted?0:v.volume);capture(v);configureFx();apply();}
      return state();
    },
    release(){release();return state();},
    togglePlay(){const v=video();if(v){error='';if(v.paused)v.play().catch(e=>error=e.message);else{clearTimeout(schedule);scheduled=false;v.pause();}}return state();},
    pause(){clearTimeout(schedule);scheduled=false;video()?.pause();return state();},
    play(){error='';video()?.play().catch(e=>error=e.message);return state();},
    seek(t){const v=video();if(v)v.currentTime=t;return state();},
    nudge(delta){const v=video();if(v&&managed&&gain===0&&!ad())v.currentTime=Math.max(cueFloor,v.currentTime+Math.max(-.25,Math.min(.25,delta)));return state();},
    rate(value){const v=video();if(v&&managed){v.preservesPitch=true;v.playbackRate=Math.max(.94,Math.min(1.06,value));rebaseRate(v.playbackRate);}return state();},
    playAfter(delay){clearTimeout(schedule);cueFloor=video()?.currentTime||0;scheduled=true;schedule=setTimeout(()=>{scheduled=false;video()?.play().catch(e=>error=e.message);},Math.max(0,Math.min(3000,delay)));return state();}
  };
  document.addEventListener('yt-navigate-start',()=>{pending=true;});
  document.addEventListener('yt-navigate-finish',()=>{pending=false;});
  new MutationObserver(apply).observe(document,{subtree:true,childList:true});
  document.addEventListener('ended',e=>{if(managed&&e.target===video()&&!ad())e.stopImmediatePropagation();},true);
  setInterval(()=>{apply();const v=video();if(v)capture(v);studio.tick();},100);
  setInterval(()=>{const v=video();if(loopEnabled&&v&&!v.paused&&!v.seeking&&!ad()&&v.currentTime>=loopEnd-.012){v.currentTime=loopStart;loopCycles++;}},20);
})();

