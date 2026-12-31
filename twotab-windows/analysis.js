/* Local streaming measurements only; no network, recording or source extraction. */
class RhythmAnalyzer {
  constructor(){this.reset();}
  reset(){
    this.levels=[];this.times=[];this.ring=new Float64Array(8192);this.ringPos=0;this.total=0;
    this.sum=0;this.hopCount=0;this.lastEstimate=0;this.lastSpectrum=0;this.chroma=new Float64Array(12);
    this.bandFrames=0;this.bassRatio=0;this.midRatio=0;this.highRatio=0;this.flatness=0;this.density=0;this.recentRms=0;
    this.tempoHistory=[];this.tempoStability=0;this.accentPeriod=0;this.accentOrigin=0;this.accentConfidence=0;
    this.tonalActivity=0;this.boundaryTime=-1;this.lastBoundary=-100;this.wasLow=false;
    this.periodBpm=0;this.periodConfidence=0;this.beatConfidence=0;this.seconds=0;this.bpm=0;this.bpmConfidence=0;this.beatOrigin=0;this.key='';this.keyIndex=-1;this.keyMinor=false;this.keyConfidence=0;this.rms=0;this.average=0;this.lowEnergy=false;
  }
  rebaseRate(oldRate,newRate){
    // Playback-speed changes do not change the track's native tempo. Retain the
    // measured estimate during the new eight-second analysis window, not a made-up BPM.
    const factor=newRate/oldRate;
    this.bpm*=factor;this.beatOrigin/=factor;
    this.tempoHistory=this.tempoHistory.map(x=>x*factor);
    this.levels=[];this.times=[];this.accentPeriod=0;this.accentConfidence=0;
    this.boundaryTime=-1;this.wasLow=false;
  }
  process(data,sr,endTime){
    const hop=Math.round(sr/100),base=endTime-data.length/sr;
    for(let i=0;i<data.length;i++){
      const x=data[i];this.ring[this.ringPos]=x;this.ringPos=(this.ringPos+1)%8192;this.total++;this.sum+=x*x;this.hopCount++;
      if(this.hopCount>=hop){
        const rms=Math.sqrt(this.sum/this.hopCount);this.sum=0;this.hopCount=0;
        this.rms=rms;this.average=this.levels.length<400?(this.average*this.levels.length+rms)/(this.levels.length+1):this.average*.9996+rms*.0004;
        this.levels.push(rms);this.times.push(base+i/sr);
        if(this.levels.length>3000){this.levels.shift();this.times.shift();}
      }
    }
    this.seconds=this.total/sr;
    const windowFrames=Math.round((this.bpm>0?Math.max(1.5,Math.min(4,240/this.bpm)):2)*100);
    const tail=this.levels.slice(-windowFrames);const recent=tail.reduce((a,b)=>a+b,0)/Math.max(1,tail.length);
    this.recentRms=recent;
    const ranked=[...tail].sort((a,b)=>a-b),threshold=(ranked[Math.floor(ranked.length*.9)]||0)*.3;
    this.density=threshold>.0001?tail.filter(x=>x>threshold).length/Math.max(1,tail.length):0;
    this.lowEnergy=this.seconds>=8&&this.average>.001&&recent<this.average*.48;
    if(this.lowEnergy&&!this.wasLow&&endTime-this.lastBoundary>4){this.boundaryTime=endTime;this.lastBoundary=endTime;}
    this.wasLow=this.lowEnergy;
    if(this.seconds-this.lastSpectrum>=.25&&this.total>=8192){this.spectrum(sr);this.lastSpectrum=this.seconds;}
    if(this.seconds-this.lastEstimate>=1){this.tempo();this.measureAccents();this.detectKey();this.lastEstimate=this.seconds;}
  }
  tempo(){
    const n=this.levels.length;if(n<800)return;
    // Positive energy change gives a drum/onset envelope, independent of loudness.
    const raw=new Float64Array(n),x=new Float64Array(n);let mean=0;
    for(let i=2;i<n;i++)raw[i]=Math.max(0,this.levels[i]-this.levels[i-2]);
    // A symmetric 30 ms onset window tolerates browser pitch-lock transient
    // jitter without introducing a phase delay or changing the media clock.
    for(let i=1;i<n-1;i++){x[i]=(raw[i-1]+2*raw[i]+raw[i+1])/4;mean+=x[i];}mean/=n;
    let variance=0;for(let i=0;i<n;i++){x[i]-=mean;variance+=x[i]*x[i];}
    if(variance<1e-8){this.bpm=0;this.bpmConfidence=0;return;}
    const scores=[];
    for(let lag=31;lag<=100;lag++){
      let ab=0,aa=0,bb=0;
      for(let i=lag;i<n;i++){ab+=x[i]*x[i-lag];aa+=x[i]*x[i];bb+=x[i-lag]*x[i-lag];}
      scores[lag]=ab/Math.sqrt(aa*bb||1);
    }
    let best=0;for(let lag=32;lag<100;lag++)if(scores[lag]>scores[best]||!best)best=lag;
    const max=scores[best];this.periodConfidence=max;
    if(max<.38){this.bpm=0;this.bpmConfidence=Math.max(0,max);return;}
    // Prefer the shortest strongly supported period, reducing half-tempo locking.
    for(let lag=32;lag<best;lag++)if(scores[lag]>=max*.91&&scores[lag]>=scores[lag-1]&&scores[lag]>=scores[lag+1]){best=lag;break;}
    const l=scores[best-1]||0,c=scores[best],r=scores[best+1]||0;
    const delta=Math.max(-.5,Math.min(.5,.5*(l-r)/(l-2*c+r||1)));
    let period=(best+delta)/100;
    const phaseFor=p=>{
      let re=0,im=0,w=0,count=0;
      for(let i=2;i<n-2;i++)if(x[i]>0&&x[i]>=x[i-1]&&x[i]>=x[i+1]){const a=2*Math.PI*this.times[i]/p;re+=x[i]*Math.cos(a);im+=x[i]*Math.sin(a);w+=x[i];count++;}
      return {re,im,count,concentration:Math.hypot(re,im)/(w||1)};
    };
    let phase=phaseFor(period);
    if(best>=64){
      const half=phaseFor(period/2);
      // Every-second-pulse locking cancels beat phase. Accept its half-period
      // only when the observed onsets strongly support that phase instead.
      if(half.concentration>=.55&&half.concentration>phase.concentration*1.3){period/=2;phase=half;}
    }
    const {re,im,count,concentration}=phase;
    this.periodBpm=60/period;this.beatConfidence=Math.min(1,concentration*1.5);
    this.bpmConfidence=Math.min(1,Math.max(0,c));
    if(count<8||this.bpmConfidence<.4){this.bpm=0;return;}
    this.bpm=60/period;this.tempoHistory.push(this.bpm);if(this.tempoHistory.length>6)this.tempoHistory.shift();
    const meanBpm=this.tempoHistory.reduce((a,b)=>a+b,0)/this.tempoHistory.length;
    const spread=Math.sqrt(this.tempoHistory.reduce((a,b)=>a+(b-meanBpm)**2,0)/this.tempoHistory.length)/meanBpm;
    this.tempoStability=this.tempoHistory.length>=3?Math.max(0,1-spread/.035):0;
    this.beatOrigin=((Math.atan2(im,re)/(2*Math.PI)*period)%period+period)%period;
  }
  measureAccents(){
    this.accentPeriod=0;this.accentConfidence=0;
    if(this.bpm<=0||this.bpmConfidence<.5||this.beatConfidence<.4)return;
    const p=60/this.bpm,beats=new Map();
    for(let i=0;i<this.times.length;i++){
      const pos=(this.times[i]-this.beatOrigin)/p,k=Math.round(pos);
      if(Math.abs(pos)<1e9&&Math.abs(pos-k)<.18)beats.set(k,Math.max(beats.get(k)||0,this.levels[i]));
    }
    const entries=[...beats.entries()];let best=0;
    for(const period of [3,4,5,7,9]){
      if(entries.length<period*3)continue;
      const sums=Array(period).fill(0),counts=Array(period).fill(0);
      for(const [k,v] of entries){let j=(k%period+period)%period;sums[j]+=v;counts[j]++;}
      const means=sums.map((v,i)=>v/Math.max(1,counts[i])),peak=Math.max(...means),where=means.indexOf(peak);
      const others=(means.reduce((a,b)=>a+b,0)-peak)/(period-1);
      const contrast=(peak-others)/(peak+1e-9),score=contrast*Math.min(1,entries.length/(period*4));
      if(score>best&&contrast>.32){best=score;this.accentPeriod=period;this.accentOrigin=this.beatOrigin+where*p;this.accentConfidence=score;}
    }
    if(this.accentConfidence<.4)this.accentPeriod=0;
  }
  spectrum(sr){
    const n=8192,re=new Float64Array(n),im=new Float64Array(n);
    for(let i=0;i<n;i++)re[i]=this.ring[(this.ringPos+i)%n]*(.5-.5*Math.cos(2*Math.PI*i/(n-1)));
    for(let i=1,j=0;i<n;i++){let b=n>>1;for(;j&b;b>>=1)j^=b;j^=b;if(i<j){const t=re[i];re[i]=re[j];re[j]=t;}}
    for(let len=2;len<=n;len*=2){const a=-2*Math.PI/len,wr=Math.cos(a),wi=Math.sin(a);for(let start=0;start<n;start+=len){let ur=1,ui=0;for(let j=0;j<len/2;j++){const p=start+j,q=p+len/2,tr=re[q]*ur-im[q]*ui,ti=re[q]*ui+im[q]*ur;re[q]=re[p]-tr;im[q]=im[p]-ti;re[p]+=tr;im[p]+=ti;const z=ur*wr-ui*wi;ui=ur*wi+ui*wr;ur=z;}}}
    const mag=new Float64Array(n/2);for(let i=0;i<mag.length;i++)mag[i]=Math.hypot(re[i],im[i]);
    let bass=0,mid=0,high=0,sumPower=0,logPower=0,bins=0;
    for(let i=Math.ceil(40*n/sr);i<Math.min(mag.length,Math.floor(12000*n/sr));i++){
      const power=mag[i]*mag[i],f=i*sr/n;sumPower+=power;logPower+=Math.log(power+1e-15);bins++;
      if(f<220)bass+=power;else if(f<2500)mid+=power;else high+=power;
    }
    if(sumPower>1e-7){
      const blend=this.bandFrames++===0?1:.3;
      this.bassRatio=this.bassRatio*(1-blend)+bass/sumPower*blend;this.midRatio=this.midRatio*(1-blend)+mid/sumPower*blend;this.highRatio=this.highRatio*(1-blend)+high/sumPower*blend;
      this.flatness=Math.exp(logPower/Math.max(1,bins))/(sumPower/Math.max(1,bins)+1e-15);
    }
    this.tonalActivity=this.density*this.midRatio*(1-Math.min(1,this.flatness*3));
    const frame=new Float64Array(12);
    for(let i=Math.ceil(100*n/sr);i<Math.min(mag.length-1,Math.floor(3500*n/sr));i++){
      if(mag[i]<=mag[i-1]||mag[i]<mag[i+1]||mag[i]<.02)continue;
      const l=Math.log(mag[i-1]+1e-12),c=Math.log(mag[i]+1e-12),r=Math.log(mag[i+1]+1e-12);
      const d=Math.max(-.5,Math.min(.5,.5*(l-r)/(l-2*c+r||1)));
      const midi=69+12*Math.log2((i+d)*sr/n/440),note=Math.round(midi);
      const weight=Math.pow(mag[i],.65)*Math.exp(-8*(midi-note)**2);
      frame[(note%12+12)%12]+=weight;
    }
    const sum=frame.reduce((a,b)=>a+b,0);if(sum>0)for(let i=0;i<12;i++)this.chroma[i]=this.chroma[i]*.96+frame[i]/sum*.04;
  }
  detectKey(){
    if(this.seconds<8)return;
    if(this.flatness>.35||this.density<.35){this.key='';this.keyIndex=-1;this.keyConfidence=0;return;}
    const major=[6.35,2.23,3.48,2.33,4.38,4.09,2.52,5.19,2.39,3.66,2.29,2.88];
    const minor=[6.33,2.68,3.52,5.38,2.6,3.53,2.54,4.75,3.98,2.69,3.34,3.17];
    const m=this.chroma.reduce((a,b)=>a+b,0)/12;let vv=0;for(const v of this.chroma)vv+=(v-m)**2;
    const sorted=[...this.chroma].sort((a,b)=>b-a);if(vv<1e-7||sorted[2]<(sorted[0]||1)*.12){this.key='';this.keyIndex=-1;return;}
    const matches=[];
    for(let mode=0;mode<2;mode++){const p=mode?minor:major,pm=p.reduce((a,b)=>a+b,0)/12;for(let root=0;root<12;root++){let dot=0,pv=0;for(let i=0;i<12;i++){const q=p[(i-root+12)%12]-pm;dot+=(this.chroma[i]-m)*q;pv+=q*q;}matches.push({root,mode,score:dot/Math.sqrt(vv*pv)});}}
    matches.sort((a,b)=>b.score-a.score);const a=matches[0],margin=a.score-matches[1].score;
    this.keyConfidence=Math.max(0,Math.min(1,a.score*Math.min(1,margin/.12)));
    if(a.score<.65||margin<.035){this.key='';this.keyIndex=-1;return;}
    this.keyIndex=a.root;this.keyMinor=!!a.mode;this.key=['C','C♯','D','E♭','E','F','F♯','G','A♭','A','B♭','B'][a.root]+(a.mode?' mol':' dur');
  }
  result(){return {analysisStart:this.times.length?Math.max(0,this.times[0]):0,analysisEnd:this.times.length?this.times[this.times.length-1]:0,periodBpm:this.periodBpm,periodConfidence:this.periodConfidence,beatConfidence:this.beatConfidence,bassRatio:this.bassRatio,midRatio:this.midRatio,highRatio:this.highRatio,flatness:this.flatness,density:this.density,recentRms:this.recentRms,tempoStability:this.tempoStability,accentPeriod:this.accentPeriod,accentOrigin:this.accentOrigin,accentConfidence:this.accentConfidence,tonalActivity:this.tonalActivity,boundaryTime:this.boundaryTime,sampleSeconds:this.seconds,bpm:this.bpm,bpmConfidence:this.bpmConfidence,beatOrigin:this.beatOrigin,key:this.key,keyIndex:this.keyIndex,keyMinor:this.keyMinor,keyConfidence:this.keyConfidence,rms:this.rms,average:this.average,lowEnergy:this.lowEnergy};}
}
if(typeof module!=='undefined')module.exports=RhythmAnalyzer;

