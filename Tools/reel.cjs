// Run from the project root after --film. Uses only clips already in the project.
const fs=require('fs'),sub=require('child_process'),path=require('path');
const [frames,destination]=process.argv.slice(2);
const cues=fs.readFileSync(path.join(frames,'sounds.csv'),'utf8').trim().split(/\r?\n/).map(x=>x.split(','));
let args=['-y','-v','error','-framerate','24','-i',path.join(frames,'%04d.png')],layers=[];
for(const [frame,fx] of [['0','grove'],['133','hollow'],...cues]){
    const i=layers.length+1,delay=Math.round(Number(frame)*1000/24);
    args.push('-i','Assets/Resources/Sounds/'+fx+'.wav');
    const gain={grove:.65,hollow:.76,step:.31,gun:.48,pick:.29,whistle:.56,scream:.78,fracture:.84,chime:.46,impact:.83,grunt:.52,rasp:.49}[fx]||.62;
    let fade=fx==='grove'?',afade=t=out:st=3.95:d=2.1':'';
    layers.push('['+i+':a]volume='+gain+fade+',adelay='+delay+':all=1[a'+i+']');
}
let mix=layers.map((x,i)=>'[a'+(i+1)+']').join('')+'amix=inputs='+layers.length+':duration=longest:normalize=0,alimiter=limit=0.94,afade=t=out:st=12.08:d=0.42[sound]';
args.push('-filter_complex',layers.concat(mix).join(';'),'-map','0:v:0','-map','[sound]','-t','12.5','-c:v','libx264','-crf','17','-threads','4','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','128k','-movflags','+faststart',destination);
sub.execFileSync('ffmpeg',args,{stdio:'inherit'});

