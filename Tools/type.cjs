// Offline typography atlas for both rendering targets. npm install @napi-rs/canvas
const {createCanvas,GlobalFonts}=require('@napi-rs/canvas'), fs=require('fs');
GlobalFonts.registerFromPath('/usr/share/fonts/truetype/artifacts/oswald/Oswald_700Bold.ttf','Tall');
GlobalFonts.registerFromPath('/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf','Face');
let c=createCanvas(1024,1024), g=c.getContext('2d'),white='#ffffff';
g.fillStyle=white;g.font='bold 36px Face';g.textAlign='center';g.textBaseline='middle';
for(let j=0;j<96;j++)g.fillText(String.fromCharCode(32+j),(j%16)*32+16,24+48*Math.floor(j/16));
g.fillRect(980,20,28,28);
let state=48;let R=()=>{state=(state*16807)%2147483647;return state/2147483647};
for(let j=0;j<2;j++){
 let t=['HUSH','RIDGE'][j],y=320+j*183;
 g.save();g.font='bold 221px Tall';g.textBaseline='alphabetic';g.textAlign='left';
 let m=g.measureText(t);
 g.translate(3,y+174);g.scale(590/m.width,167/m.actualBoundingBoxAscent);g.fillText(t,0,0);g.restore();
 g.save();g.globalCompositeOperation='destination-out';
 for(let i=0;i<2900;i++){g.globalAlpha=.26+.66*R();g.fillRect(R()*598,y+R()*179,.9+R()*(i<90?15:3.4),.52+1.8*R());}
 for(let i=0;i<11;i++){g.globalAlpha=.45;g.fillRect(R()*392,y+R()*174,216*R(),.52+R());}
 g.restore();
}
let gradient=g.createLinearGradient(0,0,960,0);gradient.addColorStop(0,'#fff');gradient.addColorStop(.4,'#ffffffb6');gradient.addColorStop(1,'#ffffff00');
g.fillStyle=gradient;g.fillRect(0,698,960,32);
g.fillStyle=white;
let path=(arr,w)=>{g.lineWidth=w;g.strokeStyle=white;g.beginPath();for(let v of arr)g.lineTo(...v);g.stroke()};
for(let sign of [-1,1]){
 g.save();g.translate(129,868);g.scale(sign,1);
 path([[3,45],[24,13],[71,-4],[102,-36],[116,-97]],10);
 path([[66,-4],[61,-36],[68,-64]],7);
 path([[40,7],[32,-20],[37,-41]],7);
 path([[26,23],[60,19],[33,37],[16,41]],9);
 path([[27,34],[11,77],[0,86]],10);
 path([[0,82],[0,29],[14,19]],6);g.restore();
}
require('./icons.cjs')(g);
fs.writeFileSync('Assets/Resources/Textures/Print.png',c.toBuffer('image/png'));
