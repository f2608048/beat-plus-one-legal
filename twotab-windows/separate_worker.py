"""Local-file-only Spleeter inference; no music download or network access."""
import json, sys, wave, os, time
from pathlib import Path
import numpy as np
import sherpa_onnx

def main():
    source, destination, models = map(Path, sys.argv[1:4])
    with wave.open(str(source), 'rb') as w:
        if w.getsampwidth()!=2 or w.getnchannels()!=2: raise ValueError('Expected stereo PCM16 WAV')
        rate=w.getframerate(); data=np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').astype(np.float32).reshape(-1,2).T/32768
    config=sherpa_onnx.OfflineSourceSeparationConfig(model=sherpa_onnx.OfflineSourceSeparationModelConfig(
        spleeter=sherpa_onnx.OfflineSourceSeparationSpleeterModelConfig(vocals=str(models/'vocals.fp16.onnx'),accompaniment=str(models/'accompaniment.fp16.onnx')),
        num_threads=max(1,min(2,(os.cpu_count() or 2)//2)), debug=False,provider='cpu'))
    if not config.validate(): raise RuntimeError('Invalid bundled source separation model')
    separator=sherpa_onnx.OfflineSourceSeparation(config);destination.mkdir(parents=True,exist_ok=True)
    started=time.monotonic();output=separator.process(sample_rate=rate,samples=np.ascontiguousarray(data))
    if len(output.stems)!=2:raise RuntimeError('Separation did not return two stems')
    metrics=[]
    for name,stem in zip(('vocals','instrumental'),output.stems):
        x=np.asarray(stem.data,dtype=np.float32)
        if x.ndim!=2 or x.shape[0]!=2 or not np.all(np.isfinite(x)) or x.shape[1]<1:raise RuntimeError('Invalid separated audio')
        pcm=np.clip(x.T,-1,1);path=destination/(name+'.wav')
        with wave.open(str(path)+'.partial','wb') as w:w.setnchannels(2);w.setsampwidth(2);w.setframerate(output.sample_rate);w.writeframes(np.rint(pcm*32767).astype('<i2').tobytes())
        os.replace(str(path)+'.partial',path);metrics.append({'stem':name,'samples':x.shape[1],'rms':float(np.sqrt(np.mean(x*x)))})
    report={'status':'complete','model':'Spleeter 2-stems (Deezer), sherpa-onnx CPU','rate':output.sample_rate,'elapsed':time.monotonic()-started,'stems':metrics}
    (destination/'separation.json').write_text(json.dumps(report),encoding='utf-8');print(json.dumps(report),flush=True)
if __name__=='__main__':
    try:main()
    except Exception as e:print(str(e),file=sys.stderr,flush=True);sys.exit(1)
