class ScratchProcessor extends AudioWorkletProcessor {
  constructor(){super();this.data=null;this.position=0;this.speed=0;this.target=0;this.frames=0;this.port.onmessage=e=>{const m=e.data;if(m.data){this.data=m.data;this.position=m.position;this.ratio=m.rate/sampleRate;}if(m.speed!==undefined)this.target=Math.max(-4,Math.min(4,m.speed));};}
  process(inputs,outputs){const out=outputs[0];if(!this.data)return true;const n=this.data[0].length;
    for(let i=0;i<out[0].length;i++){this.speed+=(this.target-this.speed)*.025;const a=Math.floor(this.position),f=this.position-a;
      for(let c=0;c<out.length;c++){const x=this.data[Math.min(c,this.data.length-1)];out[c][i]=a>=0&&a<n-1?(x[a]*(1-f)+x[a+1]*f)*Math.min(1,Math.abs(this.speed)*12):0;}
      this.position=Math.max(0,Math.min(n-1,this.position+this.speed*this.ratio));}
    this.frames+=out[0].length;if(this.frames>=1024){this.port.postMessage({position:this.position});this.frames=0;}return true;
  }
}registerProcessor('twotab-scratch',ScratchProcessor);
