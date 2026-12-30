# Converts only our generated local calibration speech/noise fixture. No downloads.
from pathlib import Path
import sys,subprocess,wave,numpy as np,imageio_ffmpeg
folder=Path(sys.argv[1]);folder.mkdir(exist_ok=True)
with wave.open(str(folder/'voice.wav'),'rb') as f:
    rate=f.getframerate();channels=f.getnchannels();samples=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').astype(np.float32).reshape(-1,channels)/32768
samples=np.repeat(samples[:,:1],2,axis=1);rng=np.random.default_rng(73);noise=rng.normal(0,.025,samples.shape).astype(np.float32);mix=np.clip(samples+noise,-.95,.95)
with wave.open(str(folder/'voice-mixture.wav'),'wb') as f:f.setnchannels(2);f.setsampwidth(2);f.setframerate(rate);f.writeframes((mix*32767).astype('<i2').tobytes())
ff=imageio_ffmpeg.get_ffmpeg_exe()
for ext,codec in [('mp3','libmp3lame'),('flac','flac'),('m4a','aac'),('aac','aac'),('ogg','libvorbis'),('opus','libopus'),('webm','libopus'),('mp4','aac')]:
    subprocess.run([ff,'-y','-i',str(folder/'voice-mixture.wav'),'-t','4','-c:a',codec,str(folder/('fixture.'+ext))],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
