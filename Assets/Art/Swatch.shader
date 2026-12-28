Shader "HushRidge/Swatch" {
SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct app { float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR; };
        struct v2f { float4 pos:SV_POSITION;float4 color:COLOR; };
        v2f vert(app v) {
            v2f o; o.pos=UnityObjectToClipPos(v.vertex);
            float lambert=abs(dot(UnityObjectToWorldNormal(v.normal),normalize(float3(.5,.84,-.32))));
            o.color=float4(v.color.rgb*(.62+lambert*.56),1.0);return o;
        }
        fixed4 frag(v2f i):SV_Target {return i.color;}
        ENDCG
    }
}
}
