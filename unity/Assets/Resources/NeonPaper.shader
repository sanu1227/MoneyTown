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
                    if(v.brush.z>4.5)
                    {
                        // Shock front. Local y points out of a projected
                        // ellipse, so the sharp lip leads the torn wake on
                        // either side of the screen. x is arc distance.
                        float x=uv.x, y=uv.y;
                        float dx=max(.0001,fwidth(x));
                        float detail=saturate(1.25-dx*42);
                        float fibre=abs(frac(x*23.0+.31)-.5)*2;
                        float rake=abs(frac(x*8.0+.14)-.5)*2;
                        float cut=rake*rake+fibre*.28*detail;
                        float lip=.41+.086*sin(x*14.7)+.035*detail*sin(x*57.9);
                        float d=lip-y;
                        float aa=clamp(fwidth(y)*.74,.015,.19);
                        float body=1-smoothstep(.34,.66,cut)*.74;
                        float thickness=.16+body*.56;
                        float cover=smoothstep(-.08-aa,-.08+aa,d)*
                            (1-smoothstep(thickness+.04-aa,thickness+.04+aa,d));
                        float crest=1-smoothstep(.064,.095+aa,abs(d-.074));
                        float hot=saturate(1-abs(d-.21)*3.4);
                        float edge=smoothstep(-aa,aa,d)*(1-smoothstep(thickness-aa,thickness+aa,d));
                        float filament=1-smoothstep(.025,.065+aa,abs(d-thickness*.81));
                        float3 ink=lerp(float3(.045,.023,.12),v.color.rgb*(.51+1.42*hot),edge);
                        ink+=float3(1,.96,.84)*(crest+.48*filament)*edge;
                        float glow=saturate(1-abs(y-.19));
                        float3 haloColor=v.color.rgb*glow*glow*.94;
                        c=half4(ink*cover+haloColor*(1-cover),cover)*v.color.a;
                    }
                    else if(v.brush.z>3.5)
                    {
                        // Printed ribbon. Its ink keyline remains opaque in a
                        // bright scene. Fine grain fades on subpixel strokes.
                        float side=abs(uv.y);
                        float aa=clamp(fwidth(uv.y)*.63,.012,.18);
                        float cover=1-smoothstep(.61-aa,.61+aa,side);
                        float fill=1-smoothstep(.50-aa,.50+aa,side);
                        float hot=saturate(1-abs(uv.x)*6);
                        float edge=1-smoothstep(.035,.075+aa,abs(uv.y-.34));
                        float strand=1-smoothstep(.025,.075+aa,abs(uv.y+.06+uv.x*.28));
                        float2 q=float2(uv.x*46+uv.y*1.8,uv.y*5);
                        float lod=saturate(1.4-max(fwidth(q).x,fwidth(q).y)*1.5);
                        float2 cell=frac(q)-.5;
                        float dots=(1-smoothstep(.07,.13,dot(cell,cell)))*lod;
                        float3 dye=v.color.rgb*(1.1-.47*dots*saturate(-uv.y*3));
                        float3 paper=lerp(float3(.052,.024,.14),dye,fill);
                        paper+=float3(1,.97,.89)*fill*(edge*.84+strand*.65+hot*hot);
                        float glow=saturate(1-side);
                        float3 shine=v.color.rgb*glow*glow*(1.65+hot);
                        c=half4(paper*cover+shine*(1-cover),cover)*v.color.a;
                    }
                    else
                    {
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
