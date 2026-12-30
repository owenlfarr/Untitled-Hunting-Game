Shader "HushRidge/Timberline" {
Properties { [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 5
[Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 10
_ZWrite("Depth", Float) = 1 }
SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
    Cull Off ZWrite [_ZWrite] Blend [_Src] [_Dst]
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_instancing
    #pragma target 3.5
    #include "UnityCG.cginc"
    struct INP { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Vary { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; float3 localPos:TEXCOORD2; float3 no:TEXCOORD1; float3 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
float3 uEye,uMist,uSky,uSun,uBeam,uOrigin,uLantern,uBeacon,uPeak,uPeakB;
float4 uParams,uFire,uCave,uLunar;
float uMode;
    Vary vert(INP v){
        Vary o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(Vary,o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        if(uMode==20){
            float k=(uEye.y-.018)/max(.04,uEye.y+v.vertex.y);
            v.vertex.xz=lerp(uEye.xz,v.vertex.xz,k);
            v.vertex.x+=.067*sin(v.vertex.z*4.4+uParams.y*1.2);
            v.vertex.y=.018;
        }
        o.pos=UnityObjectToClipPos(v.vertex);
        o.localPos=v.vertex.xyz;
        o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
        o.no=UnityObjectToWorldNormal(v.normal);
        o.col=v.color.rgb;
        return o;
    }
float4 uComfort;
// Two mountain silhouettes are derived from the nearby summit positions.
// Sky, glints and the sun share the main view's lighting, without another pass.
float crest(float3 peak,float3 w,float3 ray) {
    float3 offset=peak-w;
    float depth=dot(offset.xz,ray.xz);
    float lateral=abs(offset.x*ray.z-offset.z*ray.x);
    float height=offset.y-depth*ray.y-1.66*lateral;
    return step(1.,depth)*(1.-smoothstep(520.,1320.,depth))*smoothstep(-8.,9.,height);
}
float airFog(float d,float reach) {
    float ratio=d/max(1.,reach);
    float air=(1.-exp(-ratio*(.24+.43*min(1.,ratio))))*lerp(.987,.79,smoothstep(95.,225.,reach));
    return lerp(air,1.,smoothstep(1140.,1500.,d));
}
float noiseCell(float3 p) {
    p = frac(p * 0.1031);
    p += dot(p,p.yzx + 33.33);
    return frac((p.x+p.y)*p.z);
}
float grainNoise(float3 coord) {
    float3 p=floor(coord), t=frac(coord);
    t=t*t*(3.-2.*t);
    float3 x=float3(1.,0.,0.), y=float3(0.,1.,0.), z=float3(0.,0.,1.);
    float a=lerp(noiseCell(p),noiseCell(p+x),t.x);
    float b=lerp(noiseCell(p+y),noiseCell(p+x+y),t.x);
    float c=lerp(noiseCell(p+z),noiseCell(p+x+z),t.x);
    float d=lerp(noiseCell(p+y+z),noiseCell(p+x+y+z),t.x);
    return lerp(lerp(a,b,t.y),lerp(c,d,t.y),t.z)-.5;
}
float3 shade(float3 w,float3 N,float3 base,float3 localPos){
    float3 v=w-uEye;
    float d=length(v); v/=max(d,.00001);
    float f=uParams.x,t=uParams.y,reach=uParams.z,heavy=uParams.w;
    float sunset=clamp(1.0-abs(f-.52)*2.24,0.0,1.0);
    float3 horizon=uMist;
    // Keep grain attached to the mesh. Fade frequencies smaller than a pixel.
    float3 qMat=uMode==2 ? w : localPos;
    float footprint=length(fwidth(qMat));
    float3 result=base;
    if(uMode==20) return float3(.045,.115,.137)*(.26+.74*f);
    if(uMode==1){
        float disc=distance(v,uSun);
        float3 bg=lerp(horizon,uSky,smoothstep(.015,.84,v.y));
        float night=1.-smoothstep(.02,.53,f);
        float band=abs(dot(v,normalize(float3(.55,.64,-.38)))+.045*sin(v.x*23.));
        float grain=noiseCell(floor(v*150.));
        float dust=exp(-band*7.4)*smoothstep(.02,.4,v.y);
        bg+=night*dust*float3(.19,.16,.34)*(.28+.58*grain+.12*sin(v.y*47.));
        float3 cell=floor(v*380.0);
        float stars=step(.9974-dust*.009,noiseCell(cell));
        float sparks=step(.9992,noiseCell(floor(v*155.)));
        bg+=night*smoothstep(.025,.24,v.y)*(stars*float3(.78,.86,1.)+sparks*float3(1.,.82,.61))*(.75+.25*sin(t*1.93+cell.z));
        float3 sun=lerp(float3(.78,.89,1.),float3(1.,.91,.66),smoothstep(.0,.43,f));
        sun=lerp(sun,float3(1.,.105,.036),uLunar.x);
        bg+=sun*(.16*exp(-disc*5.)+.33*exp(-disc*17.));
        float moon=1.-smoothstep(.054,.058,disc/(1.+1.96*uLunar.x));
        float maria=noiseCell(floor(v*139.))*.14+noiseCell(floor(v*62.))*.16;
        bg=lerp(bg,sun*(1.2-maria*night),moon);
        float3 q=v/max(.13,v.y+.08);
        q.x+=uLunar.x*(.18*sin(t*.21)-t*.053);
        float c=sin(q.x*3.6+t*.027)+sin(q.z*6.+t*.039+sin(q.x*6.))+sin(q.z*9.7-q.x*4.+t*.042)*.48+.15*grain;
        float veil=(smoothstep(.45,1.51,c)*.55+step(1.43,c)*.26)*smoothstep(.02,.21,v.y);
        float3 cloud=lerp(float3(.045,.058,.098),lerp(float3(1.,.96,.85),float3(1.,.56,.31),sunset),f);
        result=lerp(bg,cloud,veil);
    }
    else if(uMode==3){
        // Terrain beyond the last tree tiles skips grain and local lights.
        float3 n=normalize(N+float3(.00001,.00001,.00001));
        float key=abs(dot(n,uSun));
        float3 lit=base*(lerp(float3(.036,.055,.097),float3(.59,.65,.69),f)
            +key*lerp(float3(.055,.067,.10),float3(.61,.49,.35),f));
        result=lerp(lit,horizon,airFog(d,reach));
    }
    else if(uMode==4&&base.r<.32)result=float3(.027,.023,.019);
    else if(uMode==6)result=float3(.28,.94,.7);
    else if(uMode==7)result=float3(1.,.21,.13);
    else if(uMode!=5){
        N=normalize(N+float3(.00001,.00001,.00001));
        if(dot(N,v)>0.)N=-N;
        float fine=1.-smoothstep(.012,.05,footprint);
        float broad=1.-smoothstep(.05,.19,footprint);
        #if defined(SHADER_API_MOBILE)
        // Band-limited, mesh-locked grain with a single octave for both eyes.
        float grainB=broad>0. ? grainNoise(qMat*4.5) : 0.;
        float grainA=0.;
        #else
        float grainA=fine>0. ? grainNoise(qMat*13.) : 0.;
        float grainB=broad>0. ? grainNoise(qMat*3.25) : 0.;
        #endif
        float tex=1.+.165*fine*grainA+.114*broad*grainB;
        float3 key=uSun;
        float diffuse=max(0.,dot(N,key));
        float shadeTree=smoothstep(-.74,.64,sin(w.x*1.12+w.z*.34)+sin(w.z*.87-w.x*.71)+.42*sin(w.z*4.2+w.x*7.1));
        float3 skyLight=lerp(float3(.042,.061,.104),float3(.56,.63,.68),f);
        float3 beam=lerp(float3(.05,.068,.112),float3(.82,.73,.49),f);
        float3 light=skyLight*(.84+.16*N.y)+beam*(.67+.33*shadeTree)*diffuse;
        light*=lerp(float3(1.,1.,1.),float3(.95,.51,.48),uLunar.x);
        light+=sunset*float3(.29,.095,.004)*(.4+diffuse);
        // Attenuate skylight inside the mountain, leaving fire and carried lights intact.
        float3 localCave=w-uCave.xyz;
        float tunnelZ=localCave.z;
        float shelter=uCave.w*smoothstep(-1.,7.,tunnelZ)*(1.-smoothstep(83.,86.,tunnelZ))
            *(1.-smoothstep(26.,28.,abs(localCave.x)))*smoothstep(.15,2.75,-localCave.y);
        light=lerp(light,float3(.027,.034,.052),shelter);
        horizon=lerp(horizon,float3(.009,.013,.021),shelter);
        float r=length(w-uFire.xyz);
        light+=float3(2.36,.91,.28)*uFire.w*clamp(1.-r/8.,0.,1.)/(1.+r*.2);
        float lamp=length(w-uLantern);
        light+=float3(.74,.5,.21)*clamp(1.-lamp/6.,0.,1.)/(1.+lamp*.24);
        float field=(1.-smoothstep(12.,68.,length(w-uBeacon)))*(1.-shelter);
        light+=float3(.92,1.15,1.28)*field;
        reach=max(reach,field*100.);
        float spot=smoothstep(.867,.959,dot(normalize(w-uOrigin),uBeam));
        light+=float3(1.58,1.42,1.09)*spot*heavy/(1.+d*d*.007);
        float fogAmount=airFog(d,reach);
        float3 c=base*tex*light;
        if(uMode==2){
            float chop=sin(w.z*8.2+w.x*.62+t*1.48)+.63*sin(w.x*4.7-w.z*2.4-t*.84);
            float wave=floor(chop*4.)*.25*(.25+.75*broad);
            float3 ray=reflect(v,normalize(float3(wave*.037,1.,wave*.068+grainB*.045)));
            float3 skyColor=lerp(horizon,uSky,smoothstep(.01,.74,ray.y));
            float ridge=max(crest(uPeak,w,ray),crest(uPeakB,w,ray));
            skyColor=lerp(skyColor,lerp(uSky,float3(.04,.08,.105),.58),ridge*.76);
            float sunDot=max(0.,dot(ray,uSun));
            float shine=(.15*smoothstep(.93,.998,sunDot)+1.1*smoothstep(.996,.9995,sunDot))*(1.-ridge);
            float slope=1.-clamp(abs(v.y),0.,1.);
            float mirror=.17+.68*slope*slope*slope;
            c=lerp(c*float3(.54,.79,.87),skyColor,mirror*(1.-shelter));
            c+=lerp(float3(.6,.78,1.),float3(1.,.85,.54),f)*shine*(1.-shelter);
        }
        if(uMode==8)c+=float3(.52,.07,.05);
        c=lerp(c,horizon,fogAmount);
        result=max(c,float3(0.,0.,0.));
    }
    return result;
}
    fixed4 frag(Vary i):SV_Target{
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float alpha=uMode==20 ? (.22+.064*sin(i.wp.z*14.+uParams.y*1.7)) : uMode>=10?(19.5-uMode)*.1:uMode==9?.115:uMode==4?.29:(uMode==6||uMode==7?.43:1.);
        float3 result=shade(i.wp,i.no,i.col,i.localPos);
        if(uComfort.w>0.) result*=1.-uComfort.w*(1.-smoothstep(.54,.88,dot(normalize(i.wp-uEye),uComfort.xyz)));
        return float4(result,alpha);
    }
    ENDCG
  }
}
}
