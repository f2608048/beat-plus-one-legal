# Build-time assets only. Download model weights; never example songs/datasets.
from pathlib import Path
import urllib.request, hashlib, json, shutil, importlib.metadata, zipfile, sys
root=Path(__file__).resolve().parent
bundle=root/'stem-assets';models=bundle/'models';models.mkdir(parents=True,exist_ok=True)
revision='93ba771920ade509f8cbd6825b1a90856c797e08'
manifest={}
for name in ['vocals.fp16.onnx','accompaniment.fp16.onnx']:
    p=models/name
    if not p.exists():urllib.request.urlretrieve('https://huggingface.co/csukuangfj/sherpa-onnx-spleeter-2stems-fp16/resolve/'+revision+'/'+name,p)
    if p.stat().st_size<10_000_000:raise RuntimeError('Incomplete model '+name)
    manifest[name]={'size':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'revision':revision}
(bundle/'models.json').write_text(json.dumps(manifest,indent=2))
licenses=bundle/'licenses';licenses.mkdir(exist_ok=True)
for p in (root/'licenses').glob('*'):shutil.copy2(p,licenses/p.name)
python_license=Path(sys.base_prefix)/'LICENSE.txt'
if python_license.exists():shutil.copy2(python_license,licenses/'Python.txt')
for package in ['sherpa-onnx','numpy','pyinstaller']:
    dist=importlib.metadata.distribution(package)
    for entry in dist.files or []:
        if any(k in str(entry).upper() for k in ['LICENSE','NOTICE','COPYING']):
            path=Path(dist.locate_file(entry))
            if path.is_file():shutil.copy2(path,licenses/(package+'-'+path.name))
shutil.copy2(root/'separate_worker.py',bundle/'separate_worker.py')
shutil.copy2(root/'dist'/'TwoTabStems.exe',bundle/'TwoTabStems.exe')
with zipfile.ZipFile(root/'stems.zip','w',zipfile.ZIP_DEFLATED) as z:
    for p in bundle.rglob('*'):
        if p.is_file():z.write(p,p.relative_to(bundle))
print(json.dumps(manifest,indent=2))
