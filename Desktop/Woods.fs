#version 330
in vec3 wp,localPos;
in vec3 norm;
in vec3 col;
out vec4 finalColor;
uniform vec3 uEye,uMist,uSky,uSun,uBeam,uOrigin,uLantern,uBeacon;
uniform vec4 uParams,uFire,uCave,uLunar;
uniform int uMode;
float airFog(float d,float reach) {
    float ratio=d/max(1.,reach);
    float air=(1.-exp(-ratio*(.24+.43*min(1.,ratio))))*mix(.987,.79,smoothstep(95.,225.,reach));
    return mix(air,1.,smoothstep(1140.,1500.,d));
}
float noiseCell(vec3 p) {
    p = fract(p * 0.1031);
    p += dot(p,p.yzx + 33.33);
    return fract((p.x+p.y)*p.z);
}
float grainNoise(vec3 coord) {
    vec3 p=floor(coord), t=fract(coord);
    t=t*t*(3.-2.*t);
    vec3 x=vec3(1.,0.,0.), y=vec3(0.,1.,0.), z=vec3(0.,0.,1.);
    float a=mix(noiseCell(p),noiseCell(p+x),t.x);
    float b=mix(noiseCell(p+y),noiseCell(p+x+y),t.x);
    float c=mix(noiseCell(p+z),noiseCell(p+x+z),t.x);
    float d=mix(noiseCell(p+y+z),noiseCell(p+x+y+z),t.x);
    return mix(mix(a,b,t.y),mix(c,d,t.y),t.z)-.5;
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
        sun=mix(sun,vec3(1.,.105,.036),uLunar.x);
        bg+=sun*(.16*exp(-disc*5.)+.33*exp(-disc*17.));
        float moon=1.-smoothstep(.054,.058,disc/(1.+1.96*uLunar.x));
        float maria=noiseCell(floor(v*139.))*.14+noiseCell(floor(v*62.))*.16;
        bg=mix(bg,sun*(1.2-maria*night),moon);
        vec3 q=v/max(.13,v.y+.08);
        q.x+=uLunar.x*(.18*sin(t*.21)-t*.053);
        float c=sin(q.x*3.6+t*.027)+sin(q.z*6.+t*.039+sin(q.x*6.))+sin(q.z*9.7-q.x*4.+t*.042)*.48+.15*grain;
        float veil=(smoothstep(.45,1.51,c)*.55+step(1.43,c)*.26)*smoothstep(.02,.21,v.y);
        vec3 cloud=mix(vec3(.045,.058,.098),mix(vec3(1.,.96,.85),vec3(1.,.56,.31),sunset),f);
        return mix(bg,cloud,veil);
    }
    if(uMode==3){
        // Terrain beyond the last tree tiles skips grain and local lights.
        vec3 n=normalize(N+vec3(.00001,.00001,.00001));
        float key=abs(dot(n,uSun));
        vec3 lit=base*(mix(vec3(.036,.055,.097),vec3(.59,.65,.69),f)
            +key*mix(vec3(.055,.067,.10),vec3(.61,.49,.35),f));
        return mix(lit,horizon,airFog(d,reach));
    }
    if(uMode==4&&base.r<.32)return vec3(.027,.023,.019);
    if(uMode==5)return base;
    if(uMode==6)return vec3(.28,.94,.7);
    if(uMode==7)return vec3(1.,.21,.13);
    N=normalize(N+vec3(.00001));
    if(dot(N,v)>0.)N=-N;
    // Keep the fine dither fixed to each facet. Broad grain fades with distance.
    float footprint=length(fwidth(localPos));
    float tex=1.;
    if(uMode==2){
        float ripple=sin(w.z*8.2+w.x*.62+t*1.48)+.63*sin(w.x*4.7-w.z*2.4-t*.84);
        tex=.91+.025*floor(ripple*2.)*(1.-smoothstep(.06,.26,footprint));
    } else if(footprint<.19){
        float fine=1.-smoothstep(.012,.05,footprint);
        float broad=1.-smoothstep(.05,.19,footprint);
        tex+=.114*broad*grainNoise(localPos*3.25);
        if(fine>0.) tex+=.10*fine*(noiseCell(floor(localPos*13.))-.5);
    }
    vec3 key=uSun;
    float diffuse=max(0.,dot(N,key));
    float shadeTree=smoothstep(-.74,.64,sin(w.x*1.12+w.z*.34)+sin(w.z*.87-w.x*.71)+.42*sin(w.z*4.2+w.x*7.1));
    vec3 skyLight=mix(vec3(.042,.061,.104),vec3(.56,.63,.68),f);
    vec3 beam=mix(vec3(.05,.068,.112),vec3(.82,.73,.49),f);
    vec3 light=skyLight*(.84+.16*N.y)+beam*(.67+.33*shadeTree)*diffuse;
    light*=mix(vec3(1.,1.,1.),vec3(.95,.51,.48),uLunar.x);
        light+=sunset*vec3(.29,.095,.004)*(.4+diffuse);
    // Attenuate skylight inside the mountain, leaving fire and carried lights intact.
    vec3 localCave=w-uCave.xyz;
    float tunnelZ=-localCave.z;
    float shelter=uCave.w*smoothstep(-1.,7.,tunnelZ)*(1.-smoothstep(83.,86.,tunnelZ))
        *(1.-smoothstep(26.,28.,abs(localCave.x)))*smoothstep(.15,2.75,-localCave.y);
    light=mix(light,vec3(.027,.034,.052),shelter);
    horizon=mix(horizon,vec3(.009,.013,.021),shelter);
    float r=length(w-uFire.xyz);
    light+=vec3(2.36,.91,.28)*uFire.w*clamp(1.-r/8.,0.,1.)/(1.+r*.2);
    float lamp=length(w-uLantern);
    light+=vec3(.74,.5,.21)*clamp(1.-lamp/6.,0.,1.)/(1.+lamp*.24);
    float field=(1.-smoothstep(12.,68.,length(w-uBeacon)))*(1.-shelter);
        light+=vec3(.92,1.15,1.28)*field;
        reach=max(reach,field*100.);
        float spot=smoothstep(.867,.959,dot(normalize(w-uOrigin),uBeam));
    light+=vec3(1.58,1.42,1.09)*spot*heavy/(1.+d*d*.007);
    float fogAmount=airFog(d,reach);
    vec3 c=base*tex*light;
    if(uMode==8)c+=vec3(.52,.07,.05);
    c=mix(c,horizon,fogAmount);
    return max(c,vec3(0.,0.,0.));
}
void main(){
    float alpha=uMode>=10?(19.5-uMode)*.1:uMode==9?.115:uMode==4?.29:(uMode==6||uMode==7?.43:1.);
    finalColor=vec4(shade(wp,norm,col),alpha);
}
