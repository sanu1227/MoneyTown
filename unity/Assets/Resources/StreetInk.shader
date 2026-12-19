Shader "Sillyeok/StreetInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite atlas", 2D) = "white" {}
        _Bounds ("UV min and max", Vector) = (0,0,1,1)
        _Reach ("UV stroke radius", Vector) = (0,0,0,0)
        _Ink ("Stroke", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Bounds, _Reach, _ClipRect;
            half4 _Ink;
            struct Vertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };
            Vertex vert(appdata_full v)
            {
                Vertex o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xy;
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }

            // The quad is larger than its trimmed atlas cell. Discard the
            // contribution of neighbouring prints, including at flipped UVs.
            half4 readCell(float2 uv)
            {
                float2 inside=min(uv-_Bounds.xy,_Bounds.zw-uv);
                float2 pad=abs(_MainTex_TexelSize.xy)*0.5;
                float2 sampleUV=clamp(uv,_Bounds.xy+pad,_Bounds.zw-pad);
                return tex2D(_MainTex,sampleUV)*step(0.0,min(inside.x,inside.y));
            }
            half pairAlpha(float2 uv,float2 d)
            {
                return max(readCell(uv-d).a,readCell(uv+d).a);
            }
            half4 frag(Vertex v) : SV_Target
            {
                half4 face=readCell(v.uv);
                float2 d=_Reach.xy;
                half side=max(pairAlpha(v.uv,float2(d.x,0)),pairAlpha(v.uv,float2(0,d.y)));
                half corners=max(pairAlpha(v.uv,d*0.7071),pairAlpha(v.uv,d*float2(0.7071,-0.7071)));
                half edge=smoothstep(0.12,0.84,max(side,corners))*(1.0-face.a)*_Ink.a;
                half4 c=half4(face.rgb*v.color.rgb*face.a+_Ink.rgb*edge,face.a+edge)*v.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
