Shader "HushRidge/Letterpress" {
    Properties {
        _MainTex("Atlas",2D)="white"{}
        _DepthTest("Depth Test", Float) = 8
    }
    SubShader {
        Tags { "Queue"="Overlay+20" "RenderType"="Transparent" }
        Pass {
            ZTest [_DepthTest] ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct InputVert { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vert { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Vert vert(InputVert v) {
                Vert o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Vert,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;
            }
            sampler2D _MainTex;
            fixed4 frag(Vert v):SV_Target {return v.color*tex2D(_MainTex,v.uv);}
            ENDCG
        }
    }
}
