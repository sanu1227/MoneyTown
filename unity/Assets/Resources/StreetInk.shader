Shader "Sillyeok/StreetInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite atlas", 2D) = "white" {}
        _Bounds ("UV min and max", Vector) = (0,0,1,1)
        _Reach ("UV stroke radius", Vector) = (0,0,0,0)
        _Ink ("Stroke", Color) = (1,1,1,1)
        _Lamp ("Bounce color and strength", Vector) = (0,0,0,0)
        _Incident ("Direction and UV per pixel", Vector) = (1,0,0,0)
        _Wake ("Travel and inverse span (UV)", Vector) = (0,0,0,0)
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
            half4 _Ink, _Lamp;
            float4 _Incident, _Wake;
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

            half4 rush(Vertex v)
            {
                // A film of translucent pigment with a hot trailing edge.
                // Quantize the erosion in sprite space so it stays still
                // during hit-stop and never flickers as the camera pans.
                float2 travel=_Wake.xy;
                float2 local=(v.uv-_Bounds.xy)*_Wake.zw;
                float2 across=normalize(float2(-travel.y*_Wake.w,travel.x*_Wake.z));
                float band=floor(dot(local,across)*31);
                float cut=frac(band*.35829+band*band*.061);
                float trace=.46+cut*.48;
                half ink=0;
                half lip=0;
                [unroll]
                for (int i=0;i<7;i++)
                {
                    float sampleAt=trace*(1+i)/7;
                    half f=readCell(v.uv+travel*sampleAt).a;
                    ink+=f*(1.08-sampleAt);
                    lip=max(lip,f*(1-sampleAt));
                }
                float2 rim=travel*(trace+.043);
                half copy=readCell(v.uv+travel*trace).a;
                half hot=copy*(1-readCell(v.uv+rim).a);
                half strength=saturate(ink*.17+lip*.38);
                half3 strip=lerp(_Lamp.rgb,v.color.rgb,.11+.63*strength);
                half3 light=strip*strength*(.48+.33*cut)+copy*v.color.rgb*.16+hot*.64;
                half4 result=half4(light,.47*strength+.21*copy)*v.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                result*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return result;
            }
            half4 frag(Vertex v) : SV_Target
            {
                if (_Wake.w>0) return rush(v);
                half4 face=readCell(v.uv);
                float2 d=_Reach.xy;
                half edge=0;
                if (_Ink.a>0)
                {
                    half side=max(pairAlpha(v.uv,float2(d.x,0)),pairAlpha(v.uv,float2(0,d.y)));
                    half corners=max(pairAlpha(v.uv,d*0.7071),pairAlpha(v.uv,d*float2(0.7071,-0.7071)));
                    edge=smoothstep(0.12,0.84,max(side,corners))*(1.0-face.a)*_Ink.a;
                }
                half3 lit=face.rgb*v.color.rgb;
                if (_Lamp.a>0)
                {
                    float2 n=_Incident.xy;
                    float2 offset=n*_Incident.zw;
                    half sharp=1-readCell(v.uv+offset*3.6).a;
                    half soft=1-readCell(v.uv+offset*8.4).a;
                    float2 across=(v.uv-_Bounds.xy)/(_Bounds.zw-_Bounds.xy)-.5;
                    half side=saturate(.33+dot(across,n)*1.36);
                    // Keep the printed blacks in the face. The near edge of
                    // the silhouette catches a white rim and a colored bounce.
                    half3 flare=lerp(_Lamp.rgb,half3(1,.99,.96),.47);
                    lit+=_Lamp.a*(sharp*flare*.87+soft*_Lamp.rgb*.39+
                        _Lamp.rgb*side*(.1+.28*lit));
                }
                half4 c=half4(lit*face.a+_Ink.rgb*edge,face.a+edge)*v.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
