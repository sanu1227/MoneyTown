Shader "Sillyeok/PulseFloor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Arena", 2D) = "white" {}
        _Window ("Panorama UV window", Vector) = (0,0,1,1)
        _Strike ("Spot position, light, camera motion", Vector) = (800,450,0,0)
        _Wave ("Travel, strength, clock, wash", Vector) = (0,0,0,0)
        _Deck ("Foot point, height, reflection", Vector) = (800,540,200,0)
        _Tint ("Light", Color) = (1,1,1,1)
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
            float4 _ClipRect, _Window, _Strike, _Wave, _Deck;
            half4 _Tint;

            struct Vertex
            {
                float4 position : SV_POSITION;
                float2 pixel : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };

            Vertex vert(appdata_full input)
            {
                Vertex v;
                v.position=UnityObjectToClipPos(input.vertex);
                v.local=input.vertex.xy;
                float2 uv=(input.texcoord.xy-_Window.xy)/_Window.zw;
                v.pixel=(uv-.5)*float2(1648,-927)+float2(800,450);
                v.color=input.color;
                return v;
            }

            // Stay inside the drawn pane of a scrolling street. Refraction
            // must never reveal the next district, even at the far right.
            half4 surface(float2 p)
            {
                float2 uv=(p-float2(800,450))/float2(1648,-927)+.5;
                return tex2D(_MainTex,_Window.xy+_Window.zw*clamp(uv,.001,.999));
            }

            // A smooth deterministic pattern on the boards, stationary in
            // scene space. No camera sampling, history, random or wall time.
            float hash21(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }

            half grain(float2 p)
            {
                float2 cell=floor(p);
                float2 t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),t.x),
                    lerp(hash21(cell+float2(0,1)),hash21(cell+1),t.x),t.y);
            }

            half4 frag(Vertex v) : SV_Target
            {
                float2 offset=v.pixel-_Strike.xy;
                float distanceToHit=max(length(offset),1);
                float2 direction=offset/distanceToHit;
                float width=lerp(39,99,_Wave.x);
                float ring=(distanceToHit-lerp(55,635,_Wave.x))/width;
                float ridge=saturate(1-abs(ring));
                float bell=ridge*ridge*(3-2*ridge);
                float bend=_Strike.w*_Wave.y;
                // A single, short push past the subject. The arena falls
                // away from the point of contact while faces and UI keep
                // their own scale. A fixed camera gets exactly zero travel.
                float kick=smoothstep(.38,.91,_Wave.w)*_Wave.y;
                float push=kick*(1-smoothstep(.14,2.47,_Wave.z));
                float zoom=_Strike.w*push;
                float2 sampleAt=v.pixel-direction*(ring*bell*57*bend)
                    -offset*(_Strike.z*_Strike.w*.053+zoom*.078);
                // Only the speeding pressure front separates its colors.
                float2 shift=direction*(bell*bend*4.6);
                half4 base=surface(sampleAt);
                half3 scene=half3(surface(sampleAt+shift).r,base.g,surface(sampleAt-shift).b);
                float2 streak=offset*(.022*zoom);
                scene=lerp(scene,(surface(sampleAt+streak).rgb+surface(sampleAt-streak).rgb)*.5,
                    zoom*.59);

                float cone=saturate(1-distanceToHit/700);
                float2 border=abs(v.pixel-float2(800,450))/float2(865,572);
                float iris=saturate(dot(border,border)*.69);
                float sky=_Strike.z;
                float shade=saturate(.16*sky+.40*sky*iris+.32*_Wave.w);
                scene=lerp(scene,scene*half3(.31,.26,.5)+half3(.008,.012,.046),shade);
                scene=lerp(scene,scene*half3(.26,.19,.45),push*(.56+.42*iris));
                scene*=1-.26*bell*_Wave.y;

                // Long blades of colored light transmit through the rotating
                // gobo. The angle varies smoothly, including at the seam.
                float clock=_Wave.z;
                half beams=grain(direction*9.7+float2(clock*.26,clock*.38));
                half rays=grain(direction*44+distanceToHit*.002+clock*.57);
                half shaft=beams*beams*(.24+.76*rays);
                half3 tint=_Tint.rgb;
                half3 spill=tint*(.08+shaft*.76)*cone*sky;
                spill+=lerp(tint,half3(1,1,.96),.35)*pow(ridge,9)*(_Wave.y*.79);
                spill+=tint*bell*(.17*_Wave.y);
                // Lines emerge from the peripheral shadows, with a smooth
                // falloff around the impact and no noise between frames.
                float fan=smoothstep(.65,.92,grain(direction*106+3.71));
                float run=saturate((distanceToHit-206-154*beams-223*_Wave.x)/335);
                spill+=tint*(.63*fan+.11*rays)*push*run;
                scene+=spill;

                // Horizontal broken streaks of reflected light run downstage
                // from the foot of the actual victim. No mirrored text or HUD.
                float2 floorUV=(v.pixel-_Deck.xy)/_Deck.z;
                float y=floorUV.y;
                float ripples=grain(float2(floorUV.x*3.2,y*40-clock*3.7));
                float path=abs(floorUV.x+.064*(ripples-.5)*y);
                float shape=saturate(1-path/(.88+.24*y))*
                    saturate(1-abs(y)*.7)*smoothstep(-.23,.14,y);
                float glint=smoothstep(.45,.84,ripples);
                scene+=_Deck.w*shape*shape*(tint*(.55+glint)+glint*.29);
                half4 result=half4(scene*base.a,base.a)*v.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                result*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
