(() => {
  if(window!==window.top||window.__twoTabDJ||!['www.youtube.com','youtube.com','m.youtube.com','127.0.0.1','localhost'].includes(location.hostname))return;
  const slot='__SLOT__';
  let managed=false,gain=1,saved=null,pending=false,id='',revision=0,error='',audioError='',wasAd=false;
  let ctx=null,stream=null,processor=null,source=null,sourceVideo=null,retryAt=0,lastMediaTime=-1;
  let rhythm=new RhythmAnalyzer();let schedule=null;let scheduled=false;let cueFloor=0;
  const video=()=>document.querySelector('video.html5-main-video')||document.querySelector('video');
  const ad=()=>!!document.querySelector('.ad-showing,.ad-interrupting');
  function release(){
    clearTimeout(schedule);scheduled=false;
    const v=video();managed=false;
    if(v&&saved){v.volume=saved.volume;v.muted=saved.muted;v.playbackRate=saved.rate;v.preservesPitch=saved.pitch;}
    saved=null;
  }
  function apply(){
    if(!document.title.startsWith('['+slot+'] '))document.title='['+slot+'] '+document.title;
    const v=video();if(!managed||!v)return;
    if(Math.abs(v.volume-gain)>.002)v.volume=gain;
    if(v.muted!==(gain===0))v.muted=gain===0;
  }
  function control(value){
    const v=video();if(!v)return;
    if(!managed){saved={volume:v.volume,muted:v.muted,rate:v.playbackRate,pitch:v.preservesPitch};managed=true;}
    gain=Math.max(0,Math.min(1,value));apply();
  }
  function disconnect(){
    try{processor?.disconnect();source?.disconnect();stream?.getTracks().forEach(t=>t.stop());ctx?.close();}catch{}
    processor=source=stream=ctx=sourceVideo=null;lastMediaTime=-1;
  }
  function capture(v){
    if(v.paused||v.readyState<3||ad())return;
    if(sourceVideo===v&&processor&&stream?.getAudioTracks().some(t=>t.readyState==='live'))return;
    if(Date.now()<retryAt)return;retryAt=Date.now()+3000;
    disconnect();
    try{
      stream=v.captureStream();if(!stream.getAudioTracks().length)throw Error('Nema dostupnog audio toka');
      sourceVideo=v;ctx=new AudioContext();source=ctx.createMediaStreamSource(stream);
      // Independent read-only copy. Its output is silence; the original video audio is untouched.
      processor=ctx.createScriptProcessor(2048,1,1);
      processor.onaudioprocess=e=>{
        e.outputBuffer.getChannelData(0).fill(0);
        if(v.paused||v.seeking||v.readyState<3||ad())return;
        const t=v.currentTime;
        if(lastMediaTime>=0&&(t<lastMediaTime-.15||t-lastMediaTime>.6)){rhythm.levels=[];rhythm.times=[];rhythm.bpm=0;rhythm.bpmConfidence=0;}
        lastMediaTime=t;rhythm.process(e.inputBuffer.getChannelData(0),e.inputBuffer.sampleRate,t);
      };
      source.connect(processor);processor.connect(ctx.destination);ctx.resume().catch(e=>audioError=e.message);audioError='';
    }catch(e){audioError=e.message;disconnect();}
  }
  function state(){
    const key=new URL(location.href).searchParams.get('v')||'';
    if(key!==id){release();disconnect();rhythm=new RhythmAnalyzer();id=key;revision++;error='';audioError='';}
    const v=video();if(!v)return{id,revision,pending,hasVideo:false};
    const isAd=ad();
    if(isAd!==wasAd){disconnect();retryAt=0;if(isAd)rhythm=new RhythmAnalyzer();wasAd=isAd;}
    apply();capture(v);const measures=rhythm.result();
    return{id,revision,pending,hasVideo:true,title:document.querySelector('h1.ytd-watch-metadata')?.textContent?.trim()||document.title,
      paused:v.paused,ended:v.ended,seeking:v.seeking,time:v.currentTime,duration:Number.isFinite(v.duration)?v.duration:0,ready:v.readyState,
      ad:ad(),error:v.error?.message||error,volume:v.volume,muted:v.muted,rate:v.playbackRate,controlled:managed,scheduled,
      blockReason:v.readyState===0&&/sign in to confirm you.re not a bot/i.test(document.body?.innerText||'')?'YouTube requires sign-in to confirm you are not a bot':'',
      analysis:!!processor&&ctx?.state==='running',audioError,...measures};
  }
  window.__twoTabDJ={state,
    gain(value){control(value);return state();},
    release(){release();return state();},
    pause(){clearTimeout(schedule);scheduled=false;video()?.pause();return state();},
    play(){error='';video()?.play().catch(e=>error=e.message);return state();},
    seek(t){const v=video();if(v)v.currentTime=t;return state();},
    nudge(delta){const v=video();if(v&&managed&&gain===0&&!ad())v.currentTime=Math.max(cueFloor,v.currentTime+Math.max(-.25,Math.min(.25,delta)));return state();},
    rate(value){const v=video();if(v&&managed){v.preservesPitch=true;v.playbackRate=Math.max(.94,Math.min(1.06,value));}return state();},
    playAfter(delay){clearTimeout(schedule);cueFloor=video()?.currentTime||0;scheduled=true;schedule=setTimeout(()=>{scheduled=false;video()?.play().catch(e=>error=e.message);},Math.max(0,Math.min(3000,delay)));return state();}
  };
  document.addEventListener('yt-navigate-start',()=>{pending=true;});
  document.addEventListener('yt-navigate-finish',()=>{pending=false;});
  new MutationObserver(apply).observe(document,{subtree:true,childList:true});
  document.addEventListener('ended',e=>{if(managed&&e.target===video()&&!ad())e.stopImmediatePropagation();},true);
  setInterval(()=>{apply();const v=video();if(v)capture(v);},200);
})();
