Shader "HushRidge/Film" {
Properties { _MainTex ("Frame",2D)="white"{} }
SubShader { Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment grade
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 _MainTex_TexelSize,film;
fixed4 grade(v2f_img i) : SV_Target {
    float2 uv=i.uv,t=abs(_MainTex_TexelSize.xy);
    float3 c=tex2D(_MainTex,uv).rgb;
    float3 n=(tex2D(_MainTex,uv+t*float2(1,0)).rgb+tex2D(_MainTex,uv-t*float2(1,0)).rgb+
        tex2D(_MainTex,uv+t*float2(0,1)).rgb+tex2D(_MainTex,uv-t*float2(0,1)).rgb)*.25;
    c=lerp(c,n,.14);
    float edge=smoothstep(.16,.77,length(uv-.5));
    c+=max(tex2D(_MainTex,uv+(uv-.5)*t*8).rgb-.74,0)*.078;
    c*=1.-edge*(.17+.19*(1.-film.x));
    c+=float3(.08,.008,.004)*edge*film.y;
    return fixed4(c,1);
}
ENDCG
}
}
Fallback Off
}
