Shader "HushRidge/Eyepiece"
{
    Properties { _MainTex ("Sight",2D)="black"{} _Sight ("Scope", Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Frag { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Frag vert(Vertex v)
            {
                Frag f;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Frag,f);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(f);
                f.pos=UnityObjectToClipPos(v.vertex);
                f.uv=v.uv;
                return f;
            }
            sampler2D _MainTex;
            float _Sight;
            fixed4 frag(Frag f):SV_Target
            {
                float2 p=abs(f.uv*2.-1.);
                float r=dot(p,p);
                clip(1.-r);
                float3 color=tex2D(_MainTex,f.uv).rgb*(1.-.53*smoothstep(.61,1.,r));
                float hair=1.-smoothstep(.006,.02,min(p.x,p.y));
                color=lerp(color,float3(.013,.012,.01),hair*_Sight);
                color=lerp(color,float3(1.,.19,.04),_Sight*(1.-smoothstep(.0004,.001,r)));
                float2 d=f.uv*2.-1.;
                float tick=step(.81,cos(atan2(d.y,d.x+.00001)*48.))*smoothstep(.87,.92,r);
                float mil=step(min(p.x,p.y),.033)*step(.85,cos(max(p.x,p.y)*69.))*step(r,.14);
                color=lerp(color,float3(.075,.084,.078),smoothstep(.84,.90,r)*_Sight);
                color=lerp(color,float3(.75,.68,.49),tick*_Sight);
                color=lerp(color,float3(.02,.02,.01),mil*_Sight*step(.004,r));
                return fixed4(color,1.);
            }
            ENDCG
        }
    }
}
