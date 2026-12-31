const path=require('node:path'),fs=require('node:fs');
const pkg=path.dirname(require.resolve('@soundtouchjs/audio-worklet/package.json'));
require('esbuild').buildSync({entryPoints:[path.join(pkg,'.dist/index.js')],bundle:true,format:'iife',globalName:'TwoTabPitch',outfile:path.join(__dirname,'soundtouch-api.js')});
fs.copyFileSync(path.join(pkg,'.dist/soundtouch-processor.js'),path.join(__dirname,'soundtouch-processor.js'));
fs.copyFileSync(path.join(pkg,'LICENSE'),path.join(__dirname,'../licenses/SoundTouchJS.txt'));
