// Offline synthesis of one-shot foley. 24 kHz mono PCM16.
const fs=require('fs'), {PI,sin,exp,min,max,pow}=Math;
let seed=131;const noise=()=>{seed=(seed*16807)%2147483647;return seed/1073741824-1};
function write(key,len,fn){
 let n=Math.floor(len*24000), b=Buffer.alloc(44+n*2);
 b.write('RIFF');b.writeUInt32LE(36+n*2,4);b.write('WAVEfmt ',8);b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(1,22);b.writeUInt32LE(24000,24);b.writeUInt32LE(48000,28);b.writeUInt16LE(2,32);b.writeUInt16LE(16,34);b.write('data',36);b.writeUInt32LE(n*2,40);
 let low=0,mid=0,dark=0;
 for(let j=0;j<n;j++){
   let t=j/24000,s=noise();low+=.058*(s-low);mid+=.32*(s-mid);dark+=.016*(low-dark);
   let value=fn(t,s,low,mid,dark)*min(1,t*520,(len-t)*88);
   b.writeInt16LE(Math.round(28800*Math.tanh(value)),44+2*j);
 }
 fs.writeFileSync('Assets/Resources/Sounds/'+key+'.wav',b);
}
const hit=(x,d)=>x<0?0:exp(-x*d),p=(x,d)=>exp(-x*x*d),w=(t,f)=>sin(t*f*PI*2);
write('step',.39,(t,s,l,m)=>(1.1*l+.25*m)*(p(t-.07,619)+.64*p(t-.15,270))+.12*w(t,84-70*t)*hit(t,19));
write('axe',.7,(t,s,l,m)=>1.9*l*hit(t,18)+.51*w(t,148)*hit(t,16)+.42*m*hit(t-.027,41)+.33*w(t,390)*hit(t,25)+.3*s*hit(t-.084,59));
write('thud',.41,(t,s,l,m)=>.59*m*p(t-.14,112)+l*hit(t-.24,27));
write('splash',.74,(t,s,l,m)=>.29*m*p(t-.18,24)+.16*w(t,345+t*1801)*p(t-.319,420)+l*p(t-.25,21));
write('bow',.56,(t,s,l,m)=>.32*w(t,167+t*126)*hit(t,13)+.5*m*p(t-.06,460)+.17*s*hit(t,17));
write('gun',1.7,(t,s,l,m,d)=>3.6*s*hit(t,37)+4*l*hit(t,4)+1.1*w(t,85-42*t)*hit(t,14)+3*d*hit(t-.25,3.5));
write('load',1.16,(t,s,l,m)=>(.61*m+.13*w(t,1667))*(hit(t-.06,31)+hit(t-.233,27)+hit(t-.87,32))+.14*s*p(t-.46,86));
write('pick',.23,(t,s,l,m)=>m*p(t-.06,763)+.17*w(t,665)*hit(t-.082,38));
write('build',.72,(t,s,l,m)=>(1.2*l+.33*w(t,189))*(hit(t-.03,23)+hit(t-.286,26)+hit(t-.44,25)));
write('whistle',3.32,(t,s,l,m)=>{let f=956*t+21*sin(1.92*t)+.138*sin(t*15);return (.33*sin(f*6.28)+.027*m)*(p(t-.69,14)+.74*p(t-1.61,4)+.11*p(t-2.28,4))});
write('twig',.58,(t,s,l,m)=>.85*s*hit(t-.072,61)+m*hit(t-.121,34)+.47*l*hit(t-.181,14));
write('grunt',.56,(t,s,l,m)=>.44*w(t,134-63*t+3*sin(44*t))*p(t-.15,49)+l*p(t-.15,62));
write('thunder',5.6,(t,s,l,m,d)=>5*d*hit(t,1.1)+3*l*hit(t-.12,3.6)+4*d*p(t-1.69,.74)+2.4*d*p(t-3.09,.87));
write('howl',3.4,(t,s,l,m)=>.27*w(t,316+74*sin(t*1.07)+.55*sin(t*22))*p(t-1.24,1.35)+.06*l);
write('breath',2.3,(t,s,l,m)=>(.37*l+.089*m)*(p(t-.48,6)+p(t-1.62,3.9)));
write('mimic',1.99,(t,s,l,m)=>.14*(w(t,222+11*sin(9*t))+.46*w(t,441+22*sin(9*t))+.35*m)*(p(t-.43,18)+p(t-1.09,8)));
write('chirp',1.03,(t,s,l,m)=>.115*w(t,1658+113*sin(10*t))*(p(t-.31,180)+p(t-.63,141)));
write('hiss',.95,(t,s,l,m)=>.22*s*hit(t,3.56)+.21*l);
write('roar',1.4,(t,s,l,m)=>.74*l*p(t-.68,7)+w(t,74+6*sin(t*16))*.22*p(t-.68,6));
write('rain',6,(t,s,l,m)=>.134*s+.174*m+.31*l);
write('water',7,(t,s,l,m)=>.11*m+.36*l+.05*sin(t*5169)*p(sin(4.89*t),90));
write('fire',5,(t,s,l,m)=>.41*l+.07*m+(s>.998?.51:0));

// Breaks, close impacts, metal latches, wood strain and directional night calls.
write('fracture',1.68,(t,s,l,m,d)=>(1.1*m+.4*s+2*l)*(hit(t-.07,32)+hit(t-.243,38)+.75*hit(t-.316,42)+hit(t-.52,24))+d*4*p(t-.6,6)+.28*w(t,72-t*18)*hit(t-.51,4));
write('impact',1.06,(t,s,l,m,d)=>(1.7*m+2.8*l+.6*s)*hit(t-.014,33)+1.14*w(t,108-200*t)*hit(t,17)+(.49*w(t,185-86*t+sin(71*t))+.31*l)*p(t-.19,49)+1.8*d*hit(t,4));
write('chime',5.8,(t,s,l,m,d)=>(.34*w(t,244)+.26*w(t,246)+.144*w(t,687)+.126*w(t,485)+.08*m)*hit(t-.12,1.05)+d*.44);
write('creak',1.2,(t,s,l,m,d)=>.53*l*hit(t,6)+(.18*w(t,87+96*t+sin(26*t))+.11*w(t,351-71*t)+.36*l)*p(t-.31,12)+1.76*l*hit(t-.45,11));
write('rasp',2.1,(t,s,l,m,d)=>(.38*w(t,88+32*sin(5*t)+1.5*sin(31*t))+.42*m+1.1*l)*p(t-.58,7)+1.37*d*p(t-1.12,2));
write('pulse',1.42,(t,s,l,m,d)=>(.67*w(t,58)+1.4*d)*(p(t-.13,442)+.72*p(t-.35,256)+p(t-.79,441)+.54*p(t-1.01,226)));
write('latch',.76,(t,s,l,m,d)=>(.54*m+.26*w(t,791))*(hit(t-.05,41)+hit(t-.193,53))+(.39*w(t,127)+l)*hit(t-.25,17));
write('rustle',2.04,(t,s,l,m,d)=>(l+.25*m+.076*s)*(p(t-.21,128)+.7*p(t-.62,68)+.94*p(t-1,105)+.4*p(t-1.64,44)));
// Fibres tearing, accelerating leaf wash and two ground contacts.
write('timber',3.64,(t,s,l,m,d)=>{
 const snap=hit(t-.2,17)+.63*hit(t-.32,29)+.41*hit(t-.49,34)+.34*hit(t-.78,42);
 const impact=hit(t-1.86,5)+.45*hit(t-2.12,10);
 return snap*(.81*m+2.74*l+.39*w(t,147)) + p(t-1.52,2.5)*(.28*m+.81*l+.094*s)*(.88+.12*sin(87*t))
 + .14*sin(1090*t-301*t*t+sin(174*t))*p(t-.74,5)+impact*(3.2*d+2.2*l+.73*w(t,77-7*t))+.53*m*hit(t-2.27,5);
});
write('wings',2.6,(t,s,l,m,d)=>(2.3*l+.32*m+2*d)*pow(.5+.5*sin(t*16-1.3*t*t),4)*p(t-1.07,1.1));
write('call',3.76,(t,s,l,m,d)=>(.21*sin(4830*t+55*sin(t*3.41)+.51*sin(t*28))+.079*m+.64*d)*(p(t-.37,18)+p(t-1.3,3.1)+p(t-2.61,9)));
