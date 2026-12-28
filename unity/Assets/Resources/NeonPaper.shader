Shader "Sillyeok/NeonPaper"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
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

            struct Vertex
            {
                float4 position : SV_POSITION;
                float3 brush : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };

            float4 _ClipRect;

            Vertex vert(appdata_full input)
            {
                Vertex o;
                o.position=UnityObjectToClipPos(input.vertex);
                o.local=input.vertex.xy;
                o.color=input.color;
                float mode=floor(input.texcoord.x*.25+.5);
                o.brush=float3(input.texcoord.xy-float2(mode*4,0),mode);
                return o;
            }

            half4 frag(Vertex v) : SV_Target
            {
                // Zero UV is opaque comic ink. A luminous brush writes
                // energy with zero coverage in the same premultiplied pass.
                half4 c=half4(v.color.rgb*v.color.a,v.color.a);
                if(v.brush.z>.5)
                {
                    float2 uv=v.brush.xy;
                    float r2=dot(uv,uv);
                    float rim=saturate(1-r2);
                    float halo=rim*rim/(1+7*r2);
                    float white=0;
                    float power=halo;
                    if(v.brush.z>2.5)
                    {
                        // Defocused, faceted mote at the front of the lens.
                        float2 q=abs(uv);
                        float h=max(q.y,.8660254*q.x+.5*q.y);
                        power=(1-smoothstep(.4,.85,h))*.54+halo*.42;
                        white=(1-smoothstep(.025,.15,abs(h-.63)))*.38;
                    }
                    else if(v.brush.z>1.5)
                    {
                        // Diffraction and a soft, hot center. No time noise:
                        // glints do not scintillate on slow-motion holds.
                        float2 scale=max(fwidth(uv),float2(.014,.014));
                        float2 blade=1/(1+abs(uv)*15/max(scale*10,.36));
                        power=halo*.87+rim*rim*(blade.x+blade.y)*.92;
                        white=halo*halo;
                    }
                    c=half4((v.color.rgb*power+white)*v.color.a,0);
                }
                #ifdef UNITY_UI_CLIP_RECT
                c*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
