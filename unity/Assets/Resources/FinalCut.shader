Shader "Sillyeok/FinalCut"
{
    Properties
    {
        [PerRendererData] _MainTex ("Reaction portraits", 2D) = "white" {}
        _Crop ("Cell origin and span", Vector) = (0,1,.5,-.5)
        _Pose ("Face center, facing, zoom", Vector) = (.5,.44,1,.85)
        _Reel ("Reveal, time, edge seam, lower seam", Vector) = (1,0,1,1)
        _Curtain ("Matte width", Float) = 1
        _Edge ("Print", Color) = (1,.2,.1,1)
        _Paper ("Highlight", Color) = (1,.9,.2,1)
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
            float4 _ClipRect, _Crop, _Pose, _Reel;
            half4 _Edge, _Paper;
            float _Curtain;

            struct Vertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };

            Vertex vert(appdata_full input)
            {
                Vertex o;
                o.position=UnityObjectToClipPos(input.vertex);
                o.local=input.vertex.xy;
                o.uv=float2(input.texcoord.x,1-input.texcoord.y);
                o.color=input.color;
                return o;
            }

            half4 actor(float2 f)
            {
                // Follow the gap between Gunwoo's shoulder and Haena's
                // ponytail. Each row has a different safe horizontal edge.
                float seam=f.y<.67943?_Reel.z:_Reel.w;
                float lo=_Reel.z<0?seam:0;
                float hi=_Reel.z<0?1:seam;
                float2 cell=clamp(f,float2(lo+.002,.006),float2(hi-.002,.986));
                float4 color=tex2D(_MainTex,_Crop.xy+cell*_Crop.zw);
                color.a*=step(lo,f.x)*step(f.x,hi)*step(.006,f.y)*step(f.y,.986);
                return color;
            }

            half4 frag(Vertex v) : SV_Target
            {
                float open=_Reel.x;
                float2 p=v.uv+float2(.008+(1-open)*.14,0);
                float t=_Reel.y;
                float pixel=max(fwidth(p.x),fwidth(p.y));
                // Two parallel ruled edges and a diagonal lightning tear.
                float y=p.y+.104*p.x;
                float top=y-.154;
                float bottom=.976-y;
                float side=.957-.258*p.y-p.x;
                float nick=saturate(1-abs(p.y-.49)*5.3);
                side+=.143*nick*step(.49,p.y);
                side=min(side,open*1.27-.21-p.x-.09*p.y);
                float margin=min(min(top,bottom),side);
                float mask=smoothstep(0,pixel*1.5,margin);
                float slide=t*.51;
                float track=(y+.08)*77;
                float stripe=frac(sin(floor(track)*23.715)*456.98);
                float speed=saturate((frac(stripe+slide)-p.x)*3);
                float scan=step(.62,frac(track))*speed;
                float2 dots=frac(float2(p.x+p.y,p.y-p.x)*27)-.5;
                float inkDots=(1-smoothstep(.06,.13,dot(dots,dots)))*(.3+.7*p.x);
                half3 dark=half3(.039,.022,.105);
                half3 hue=_Edge.rgb;
                half3 bright=_Paper.rgb;
                half3 bg=lerp(dark,hue,.33+.54*(1-p.y))+bright*(.14*inkDots+.38*scan);
                bg+=hue*saturate(.45-side);

                // Slide and settle inside the matte independently of the
                // diagonal wipe. Only the existing source portrait is sampled.
                float2 q=(p-float2(.4,.5))*_Pose.w;
                q.x+=.081*(1-open)-.034*t;
                float2 uv=_Pose.xy+q*float2(_Pose.z,1);
                half4 face=actor(uv);
                half key=actor(uv+float2(-.014*_Pose.z,.017)).a;
                half rim=1-actor(uv+float2(.011*_Pose.z,-.007)).a;
                bg=lerp(bg,bright,key*.95);
                float shine=1-smoothstep(.006,.121,abs(p.x+.36*p.y-1.62*t));
                half3 paint=face.rgb*(.88+.2*p.x)+.07*hue+rim*bright*.46;
                paint+=shine*bright*.31;
                half3 art=lerp(bg,paint,face.a);
                art=lerp(dark,art,smoothstep(.026,.026+pixel,margin));
                art=lerp(art,bright,1-smoothstep(.019,.019+pixel,margin));
                art=lerp(art,half3(1,.99,.93),1-smoothstep(.014,.014+pixel,margin));
                art=lerp(art,dark,1-smoothstep(.008,.008+pixel,margin));
                art+=bright*.22*saturate(1-abs(side-.028)*12);
                // Let the stage recede under the cutout. In particular,
                // avoid a head poking out above its own portrait or a name
                // floating below it. Keep the spill off the damage readout.
                float x=v.uv.x/_Curtain;
                float preshow=smoothstep(.04,.64,open);
                float cover=(1-smoothstep(.61,.994,x+.017*(stripe-.5)))*preshow;
                float falloff=saturate(abs(p.y-.5)*1.7);
                half3 wings=dark+hue*(.14+.06*inkDots+.15*scan+.23*(1-falloff));
                wings+=bright*.16*(1-smoothstep(.0,.16,abs(margin)));
                half4 result=lerp(half4(wings*cover,cover),half4(art,1),mask)*v.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                result*=UnityGet2DClipping(v.local,_ClipRect);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
