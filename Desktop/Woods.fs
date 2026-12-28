#version 330
in vec3 wp;
in vec3 norm;
in vec3 col;
out vec4 finalColor;
uniform vec3 uEye,uMist,uSky,uSun,uBeam,uOrigin;
uniform vec4 uParams,uFire;
uniform int uMode;
float noiseCell(vec3 p) {
    p = fract(p * 0.1031);
    p += dot(p,p.yzx + 33.33);
    return fract((p.x+p.y)*p.z);
}
vec3 shade(vec3 w,vec3 N,vec3 base){
    vec3 v=w-uEye;
    float d=length(v); v/=max(d,.00001);
    float f=uParams.x,t=uParams.y,reach=uParams.z,heavy=uParams.w;
    float sunset=clamp(1.0-abs(f-.52)*2.24,0.0,1.0);
    vec3 horizon=uMist;
    float disc=distance(v,uSun);
    if(uMode==1){
        vec3 bg=mix(horizon,uSky,smoothstep(.015,.84,v.y));
        float night=1.-smoothstep(.02,.53,f);
        float band=abs(dot(v,normalize(vec3(.55,.64,-.38)))+.045*sin(v.x*23.));
        float grain=noiseCell(floor(v*150.));
        float dust=exp(-band*7.4)*smoothstep(.02,.4,v.y);
        bg+=night*dust*vec3(.19,.16,.34)*(.28+.58*grain+.12*sin(v.y*47.));
        vec3 cell=floor(v*380.0);
        float stars=step(.9974-dust*.009,noiseCell(cell));
        float sparks=step(.9992,noiseCell(floor(v*155.)));
        bg+=night*smoothstep(.025,.24,v.y)*(stars*vec3(.78,.86,1.)+sparks*vec3(1.,.82,.61))*(.75+.25*sin(t*1.93+cell.z));
        vec3 sun=mix(vec3(.78,.89,1.),vec3(1.,.91,.66),smoothstep(.0,.43,f));
        bg+=sun*(.16*exp(-disc*5.)+.33*exp(-disc*17.));
        float moon=1.-smoothstep(.054,.058,disc);
        float maria=noiseCell(floor(v*139.))*.14+noiseCell(floor(v*62.))*.16;
        bg=mix(bg,sun*(1.2-maria*night),moon);
        vec3 q=v/max(.13,v.y+.08);
        float c=sin(q.x*3.6+t*.027)+sin(q.z*6.+t*.039+sin(q.x*6.))+sin(q.z*9.7-q.x*4.+t*.042)*.48+.15*grain;
        float veil=(smoothstep(.45,1.51,c)*.55+step(1.43,c)*.26)*smoothstep(.02,.21,v.y);
        vec3 cloud=mix(vec3(.045,.058,.098),mix(vec3(1.,.96,.85),vec3(1.,.56,.31),sunset),f);
        return mix(bg,cloud,veil);
    }
    if(uMode==3)return mix(base*vec3(.46,.61,.77)*(.12+.89*f),horizon,clamp((d-122.)/189.,.14,.93));
    if(uMode==4&&base.r<.32)return vec3(.027,.023,.019);
    if(uMode==5)return base;
    if(uMode==6)return vec3(.28,.94,.7);
    if(uMode==7)return vec3(1.,.21,.13);
    N=normalize(N+vec3(.00001));
    if(dot(N,v)>0.)N=-N;
    vec3 pix=floor(w*14.);
    float tex=.81+.27*noiseCell(pix)+.14*noiseCell(floor(pix*.25));
    vec3 key=normalize(vec3(.56,.79,.34));
    float diffuse=max(0.,dot(N,key));
    float shadeTree=smoothstep(-.74,.64,sin(w.x*1.12+w.z*.34)+sin(w.z*.87-w.x*.71)+.42*sin(w.z*4.2+w.x*7.1));
    vec3 skyLight=mix(vec3(.067,.092,.169),vec3(.56,.63,.68),f);
    vec3 beam=mix(vec3(.074,.103,.173),vec3(.82,.73,.49),f);
    vec3 light=skyLight*(.84+.16*N.y)+beam*(.3+.7*shadeTree)*diffuse;
    light+=sunset*vec3(.29,.095,.004)*(.4+diffuse);
    if(uMode==2){
        float rip=sin(w.z*12.+t*1.36+sin(w.x*.73+t*.55))+.3*noiseCell(pix);
        base=mix(base,horizon,.16+.21*step(.91,rip));
    }
    float r=length(w-uFire.xyz);
    light+=vec3(2.36,.91,.28)*uFire.w*clamp(1.-r/8.,0.,1.)/(1.+r*.2);
    float spot=smoothstep(.867,.959,dot(normalize(w-uOrigin),uBeam));
    light+=vec3(1.58,1.42,1.09)*spot*heavy/(1.+d*d*.007);
    float a=clamp(d/reach,0.,1.);
    vec3 c=base*tex*light;
    if(uMode==8)c+=vec3(.52,.07,.05);
    c=mix(c,horizon,(.22*a+.78*a*a)*.965);
    float dither=noiseCell(floor(w*43.))-.5;
    return floor(max(c,vec3(0.,0.,0.))*63.+.5+dither*.84)/63.;
}
void main(){
    float alpha=uMode==9?.115:uMode==4?.235:(uMode==6||uMode==7?.43:1.);
    finalColor=vec4(shade(wp,norm,col),alpha);
}
