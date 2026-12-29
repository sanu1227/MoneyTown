using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        // The pair owns the space between the cast and the floor. Two
        // simultaneous solo bursts would hide both props under the hit star.
        void Duet(Vector2 p,Vector2 feet,int pair,float size,float t,float a)
        {
            float spread=Out(t*1.51f);
            float full=240*Mathf.Min(size,1.21f);
            // Fit the recognizable part (dial, carriage, cabinet). Flying
            // fragments are free to travel outside this smaller rectangle.
            switch(pair) {
                case Duo.MalletBeat: full=FitProp(ref p,full,1.67f,1.14f,1.14f); break;
                case Duo.PopSmash: full=FitProp(ref p,full,1.65f,.88f,.73f); break;
                case Duo.WhistleHammer: full=FitProp(ref p,full,1.22f,1.34f,1.09f); break;
                case Duo.PopBeat: full=FitProp(ref p,full,1.31f,1.12f,1.21f); break;
                case Duo.WhistleBeat: full=FitProp(ref p,full,1.68f,1.03f,.83f); break;
                case Duo.PopWhistle: full=FitProp(ref p,full,1.78f,.91f,1.02f); break;
            }
            float r=full*(172+68*spread)/240;
            float w=r*(1-.64f*t);
            switch(pair) {
                case Duo.MalletBeat: SoundCheck(p,r,w,spread,a); break;
                case Duo.PopSmash: PopVolcano(p,feet,r,w,t,a); break;
                case Duo.WhistleHammer: StopTime(p,r,w,spread,a); break;
                case Duo.PopBeat: MusicWheel(p,r,w,spread,a); break;
                case Duo.WhistleBeat: HighNotes(p,r,w,spread,a); break;
                case Duo.PopWhistle: RoadBlock(p,r,w,spread,a); break;
            }
        }

        // A note that travels across the speaker pair. The lightning is
        // the waveform itself, with unequal intervals like an actual hit.
        void SoundCheck(Vector2 p,float r,float w,float t,float a)
        {
            var bass=SparkColors.For(0);
            var treble=SparkColors.For(1);
            var axis=Unit(-.136f+t*.094f);
            var n=Across(axis);
            for(int side=-1;side<=1;side+=2) {
                var d=axis*side;
                var ink=side<0?bass:treble;
                var echo=side<0?treble:bass;
                float beat=Mathf.Sin(13*t+side*.84f);
                var speaker=p+d*r*(1.05f+.24f*t+.052f*beat);
                float radius=w*(.454f+.052f*beat);
                Light(speaker,d,r,.73f*r,ink.Fire,.89f*a,2);
                var forward=d+Across(d)*side*.14f;
                var box=Across(axis);
                float high=radius*1.47f;
                var driver=speaker+box*radius*.18f;
                var badge=speaker-box*radius*.94f;
                Beam(speaker-box*high,speaker+box*high,1.03f*radius,.93f*radius,Night,Night,a,a);
                Beam(speaker-box*(high-5),speaker+box*(high-5),.96f*radius,.86f*radius,
                    ink.Edge,0x111329,a,a);
                Beam(speaker-box*r*.06f-forward*radius*.25f,speaker-box*high-forward*radius*.48f,
                    .17f*radius,.33f*radius,ink.Edge,ink.Fire,.01f*a,.51f*a);
                Disc(badge,axis,radius*.226f,radius*.226f,Night,a);
                Disc(badge,axis,radius*.162f,radius*.162f,echo.Core,a);
                Shine(badge,radius*.37f,.34f+t,echo.Core,a);
                speaker=driver;
                Disc(speaker,axis,.78f*radius,radius,Night,a);
                for(int j=0;j<3;j++) {
                    float q=radius*(1-.24f*j);
                    Arc(speaker,axis,q*.77f,q,0,Tau,11-j,ink.Fire,a,28,false);
                    Arc(speaker,axis,q*.77f,q,0,Tau,4,ink.Core,a,28,false);
                }
                Disc(speaker-d*radius*.14f,axis,radius*.256f,radius*.36f,ink.Core,a);
                for(int j=-1;j<=1;j+=2)
                    NeonArc(speaker+d*(radius*.28f),d,radius*1.23f,radius*1.53f,
                        j*.11f,j*1.36f,w*.057f,ink,a,18);
                var prev=p;
                for(int j=0;j<11;j++) {
                    float f=(j+1)/12f;
                    float height=Mathf.Abs(Mathf.Sin(j*.85f+side*.51f-8*t));
                    var center=p+d*f*r;
                    var rise=n*(.29f+.59f*height)*w;
                    Beam(center-rise,center+rise,r*.027f,r*.027f,ink.Core,ink.Fire,.78f*a,.33f*a);
                    Beam(center-rise-n*10,center-rise,r*.026f,r*.026f,White,ink.Core,a,a);
                    var next=center+rise*((j%2==0?.78f:-.53f)*(1-.71f*f));
                    Beam(prev,next,10,10,Night,Night,a,a);
                    Beam(prev,next,7,7,echo.Fire,echo.Core,a,a);
                    Beam(prev,next,3,3,White,White,a,a);
                    prev=next;
                }
                Quavers(speaker+n*(side*.73f*r),Unit(-.25f+.1f*beat),w*.137f,treble,a);
                Bolt(p,Turn(d,-.89f*side),r*1.26f,w*.0063f,bass,a);
            }
        }

        // The stopwatch stays readable on the hit-stop. At release
        // the dial splits into sectors, with the minute hand left behind.
        void StopTime(Vector2 p,float r,float w,float t,float a)
        {
            var gold=SparkColors.For(0);
            var violet=SparkColors.For(3);
            float split=Ease((t-.28f)/.67f);
            float spin=-.12f+split*.25f;
            Disc(p,Vector2.right,r,r,0x281550,a*(.70f-.56f*split));
            Light(p,Vector2.right,2.16f*r,2.16f*r,violet.Fire,.69f*a);
            for(int j=0;j<12;j++) {
                float angle=spin+j*Tau/12;
                var d=Unit(angle);
                float offset=split*(.11f+.32f*(j*7%9)/8f);
                var at=p+d*(r*offset);
                var frame=j%3==0?gold:violet;
                Arc(at,d,r,r,-.251f,.502f,28,Night,a,9,false);
                Arc(at,d,r,r,-.251f,.502f,19,frame.Fire,a,9,false);
                Arc(at,d,r*1.02f,r*1.02f,-.251f,.502f,6,frame.Core,a,9,false);
                float thick=j%3==0?13:5;
                Beam(at+r*d*(j%3==0?.59f:.72f),at+r*d*.9f,thick,thick,Sun,White,a,a);
                for(int k=-2;k<=2;k++) if(k!=0) {
                    var tick=Turn(d,k*.1047f);
                    Beam(at+r*tick*.845f,at+r*tick*.886f,2,2,violet.Core,violet.Core,.8f*a,.8f*a);
                }
                if(j%3==0) {
                    Beam(at+r*d*.59f,at+r*d*.91f,6,6,White,White,a,a);
                    Shine(at+d*r,w*.206f,angle,Sun,a);
                }
                else if(split>.01f)
                    Dart(at+d*r*.98f,at+Turn(d,split*.19f)*r*(1.03f+offset),w*.058f,frame,split*a);
            }
            // The winder stays outside the actor's silhouette. The dial
            // must still read when the very broad finalist hides its center.
            var crown=Unit(spin-2.08f-.6f*split);
            var cross=Across(crown);
            var rim=p+crown*r*(1.02f+.32f*split);
            var key=rim+crown*r*(.23f+.39f*split);
            Beam(rim,key,.096f*w,.096f*w,Night,Night,a,a);
            Beam(rim,key,.068f*w,.068f*w,gold.Fire,gold.Core,a,a);
            Beam(key-cross*w*.25f,key+cross*w*.25f,w*.125f,w*.125f,Night,Night,a,a);
            Beam(key-cross*w*.22f,key+cross*w*.22f,w*.095f,w*.095f,gold.Fire,Sun,a,a);
            for(int j=-2;j<=2;j++) {
                var ridge=key+cross*(w*.076f*j);
                Beam(ridge-crown*w*.073f,ridge+crown*w*.073f,2,3,gold.Edge,White,a,a);
            }
            // Two hands oppose each other, then spring apart.
            var minute=Unit(-.81f-1.53f*split);
            var hour=Unit(2.31f+1.84f*split);
            for(int i=0;i<2;i++) {
                var d=i==0?minute:hour;
                var end=p+d*r*(i==0?1.18f:1.01f);
                var back=p+d*r*.37f;
                var hue=i==0?gold:violet;
                Beam(back,end,.067f*w,.031f*w,Night,Night,a,a);
                Beam(back,end,.045f*w,.019f*w,hue.Core,White,a,a);
                Dart(end-d*(w*.49f),end+d*w*.18f,w*.115f,hue,a);
                Light(end,d,w*.27f,w*.14f,hue.Fire,a);
                Filament(end,Turn(d,i==0?.89f:-.89f),r*.52f,w*.0067f,hue,a*.8f);
            }
        }

        // Each carriage hangs from a pivot. The wheel rotates but a car
        // stays upright and swings a little behind its supporting spoke.
        void MusicWheel(Vector2 p,float r,float w,float t,float a)
        {
            var surf=SparkColors.For(1);
            var corn=SparkColors.For(2);
            float spin=t*.87f-.21f;
            Disc(p,Vector2.right,r,r,0x102161,a*.61f);
            for(int i=-1;i<=1;i+=2) {
                var foot=p+new Vector2(.74f*i,.91f)*r;
                Beam(p,foot,r*.033f,r*.101f,surf.Core,surf.Edge,a,a);
                Beam(p,foot,r*.02f,r*.05f,White,surf.Fire,a,a);
            }
            Arc(p,Vector2.right,r,r,0,Tau,25,Night,a,52,false);
            Arc(p,Vector2.right,r,r,0,Tau,18,surf.Fire,a,52,false);
            Arc(p,Vector2.right,r*1.018f,r*1.018f,0,Tau,6,surf.Core,a,52,false);
            Arc(p,Vector2.right,r*.78f,r*.78f,0,Tau,7,corn.Core,.9f*a,44,false);
            for(int j=0;j<8;j++) {
                var d=Unit(spin+j*Tau/8);
                var joint=p+d*r;
                Beam(p+d*r*.29f,joint,4,8,surf.Fire,surf.Core,a,a);
                Beam(p+d*r*.57f,joint,1,2,surf.Core,White,a,a);
                for(int k=1;k<4;k++) {
                    var bulb=p+Turn(d,k*Tau/32)*(.944f*r);
                    float glow=.57f+.43f*Mathf.Sin(j*2.36f+k*.785f-t*12);
                    Light(bulb,d,w*.14f,w*.14f,corn.Fire,glow*a);
                    Disc(bulb,d,6,6,glow>.6f?White:Sun,a);
                }
                float swing=.19f*Mathf.Sin(j*Tau/8-t*5);
                var u=Unit(swing);
                var v=Across(u);
                var car=joint+v*w*.12f;
                float m=w*(.137f+.018f*Mathf.Cos(j+t*8));
                Light(joint,u,3*m,3*m,corn.Fire,a);
                Kernel(car-v*m*.85f,Turn(u,.27f*j),m*1.06f,corn,a);
                Beam(car-v*m*.14f,car+v*m,1.18f*m,.67f*m,Night,Night,a,a);
                Beam(car,car+v*m*.83f,m,.61f*m,corn.Fire,corn.Edge,a,a);
                Beam(car-u*m,car+u*m,.11f*m,.11f*m,White,Sun,a,a);
                Shine(car+v*m*.39f,.43f*m,.32f,corn.Core,a);
                if(j%2==0) {
                    var mark=p+Turn(d,.38f)*r*1.36f;
                    var note=OnStage(mark,w*.254f);
                    note.x+=Mathf.Sign(mark.x-p.x)*Mathf.Abs(note.y-mark.y)*.92f;
                    Quavers(OnStage(note,w*.254f),Unit(-.26f+swing),w*.116f,surf,a);
                }
            }
        }

        // Red striped tub. The far lip is hidden by the spray and the
        // front rim sits above the foot shadow, below the nearest kernels.
        void PopVolcano(Vector2 p,Vector2 feet,float r,float w,float t,float a)
        {
            var heat=SparkColors.For(0);
            var corn=SparkColors.For(2);
            float burst=Out(t*1.8f);
            var brim=new Vector2(p.x,Mathf.Min(feet.y+11,p.y+.69f*r));
            float ceiling=Mathf.Max(r*.49f,brim.y-225);
            float lift=r*1.27f*(1+.63f*burst)-r*.51f*t*t;
            float rise=Mathf.Min(1,ceiling/Mathf.Max(1,lift));
            var axis=Unit(.076f-.15f*burst);
            var down=Across(axis);
            float radius=.87f*r;
            for(int j=0;j<13;j++) {
                float x=(j-6)/6f;
                float v=.83f+.21f*(j*13%5)*.25f;
                float height=r*(1.27f-.54f*x*x)*v;
                var start=brim+axis*(x*radius*.68f);
                // Turn height into width under the HUD. Keep the launch
                // order and the arc instead of clipping kernels at a line.
                var end=brim+axis*(x*r*(1.24f+.38f*burst+.21f*(1-rise)))
                    -down*((height*(1+.63f*burst)-r*.51f*t*t)*rise);
                var d=(end-start).normalized;
                var hue=j%2==0?corn:heat;
                if(j%3==1) {
                    Ribbon(start,(start+end)*.5f-down*w*.62f,end,w*.23f,hue,a,t,15);
                    Filament(start,d,r*.97f,w*.0062f,heat,a);
                } else Dart(start,end,w*(j%2==0?.072f:.044f),hue,a);
                float scale=w*(.118f+.055f*(j*7%3));
                var kernel=end+d*(r*.098f*Mathf.Sin(2.74f*j+7*t));
                if(j%3!=2) Kernel(kernel,Turn(d,j+t*6),scale,corn,a);
                else Shine(end,scale,.42f+t,corn.Core,a);
            }
            Light(brim,axis,r*1.4f,r,heat.Fire,.77f*a);
            var basePoint=brim+down*Mathf.Clamp(radius*.59f,63,Mathf.Max(63,764-brim.y));
            Beam(brim,basePoint,1.05f*radius,.8f*radius,Night,Night,a,a);
            for(int j=-4;j<=4;j++) {
                var tint=j%2==0?0xf4233e:0xffefce;
                var lo=j/4.5f;
                var start=brim+axis*(lo*radius);
                var end=basePoint+axis*(lo*radius*.74f)-down*6;
                Beam(start,end,radius*.115f,radius*.084f,tint,
                    j%2==0?heat.Edge:0xffb743,a,a);
            }
            Beam(brim-axis*radius,brim+axis*radius,13,13,Night,Night,a,a);
            Beam(brim-axis*radius,brim+axis*radius,7,7,corn.Core,White,a,a);
            var badge=Vector2.LerpUnclamped(brim,basePoint,.55f);
            float mark=(basePoint-brim).magnitude*.38f;
            Disc(badge,axis,mark*1.34f,mark,heat.Edge,a);
            Arc(badge,axis,mark*1.34f,mark,0,Tau,4,corn.Core,a,24,false);
            for(int i=0;i<5;i++) {
                var d=Turn(-down,i*Tau/5);
                Beam(badge-d*mark*.27f,badge+d*mark*.88f,mark*.33f,0,Sun,White,a,a);
            }
            Shine(brim+axis*radius,w*.18f,.31f,Sun,a);
        }

        // A pair of high ribbon wings. The staff and the quavers ride
        // the same ascending curve, even when the wings fold inwards.
        void HighNotes(Vector2 p,float r,float w,float t,float a)
        {
            var voice=SparkColors.For(1);
            var whistle=SparkColors.For(3);
            for(int side=-1;side<=1;side+=2) {
                var d=Vector2.right*side;
                var v=Vector2.up;
                var top=p+d*r*(1.39f+.22f*t)-v*r*(.92f+.31f*t);
                top.y=Mathf.Max(180+.23f*w,top.y);
                var bend=p+d*(1.36f*r)+v*(.58f*w);
                var start=p-d*r*.26f+v*r*.06f;
                var hue=side==1?whistle:voice;
                var alt=side==1?voice:whistle;
                Ribbon(start,bend,top,w*.47f,hue,a,.21f+.64f*t,26);
                for(int j=1;j<=4;j++) {
                    float fall=r*j*.19f;
                    var end=top+v*(1.31f*fall)-d*(.082f*j*j*r);
                    var middle=bend+v*fall*.71f-d*r*j*.081f;
                    Ribbon(start,middle,end,w*(.27f-j*.037f),j%2==0?hue:alt,a,t,16);
                    if(j==2 || j==4) Shine(end,w*.12f,.21f,alt.Core,a);
                }
                for(int i=0;i<3;i++) {
                    var shift=v*(w*(.42f+i*.11f));
                    Ribbon(start-shift*.5f,bend-shift,top-shift*.27f,w*.041f,alt,a,t,22);
                }
                for(int i=0;i<3;i++) {
                    float u=.39f+.207f*i+t*.14f;
                    var sound=Vector2.LerpUnclamped(Vector2.LerpUnclamped(start,bend,u),
                        Vector2.LerpUnclamped(bend,top,u),u)-v*(.34f*w);
                    Quavers(OnStage(sound,w*(.252f-.043f*i)),Unit(-.41f+u*.52f*side),w*(.124f-.023f*i),hue,a);
                }
                NeonArc(p,Unit(.37f*side),r*.5f,r*1.02f,side==1?-2.82f:-.32f,2.73f*side,
                    w*.116f,alt,a,22);
            }
        }

        // Two lengthwise torn bands spring back towards the four corners.
        // The black bars are cut to the slant of the tape, not screen axes.
        void RoadBlock(Vector2 p,float r,float w,float t,float a)
        {
            var violet=SparkColors.For(3);
            var corn=SparkColors.For(2);
            float gap=Ease((t-.18f)/.78f);
            for(int i=-1;i<=1;i+=2) {
                var hue=i>0?violet:corn;
                for(int j=-1;j<=1;j+=2) {
                    var d=Unit((.43f+.21f*gap)*i)*j;
                    var across=Across(d);
                    var start=p+d*r*(.17f+.76f*gap)-across*(.19f*r*gap);
                    var end=start+d*r*(1.59f-.44f*gap);
                    float half=w*.122f;
                    Light((start+end)*.5f,d,1.29f*r,.52f*r,hue.Fire,a*.83f);
                    Beam(start,end,half+7,half+7,Night,Night,a,a);
                    Beam(start,end,half,half,hue.Core,i>0?0x9930ff:0xff9400,a,a);
                    for(int b=0;b<8;b++) {
                        var middle=Vector2.LerpUnclamped(start,end,(b+.5f)/8);
                        var lean=(d*.43f+across)*half*.92f;
                        var span=(end-start)*.026f;
                        Panel(middle-lean-span,middle-lean+span,middle+lean+span,middle+lean-span,Night,a);
                    }
                    Beam(start-across*half,end-across*half,2,3,White,hue.Core,a,a);
                    Beam(start+across*half,end+across*half,4,3,hue.Fire,hue.Fire,a,a);
                    if(d.y<0) {
                        // A stamped warning at each top corner stays still
                        // with respect to the screen as the tape snaps.
                        var sign=Vector2.LerpUnclamped(start,end,.87f);
                        float b=w*.228f;
                        var baseLine=sign+Vector2.up*b*.71f;
                        var tip=sign-Vector2.up*b;
                        Light(sign,d,b*2.7f,b*2.41f,hue.Fire,.84f*a);
                        Beam(tip,baseLine,0,b*1.04f,Night,Night,a,a);
                        Beam(tip+Vector2.up*b*.19f,baseLine-Vector2.up*b*.11f,0,b*.84f,White,Sun,a,a);
                        Beam(sign-Vector2.up*b*.31f,sign+Vector2.up*b*.21f,b*.12f,b*.075f,Night,Night,a,a);
                        Disc(sign+Vector2.up*b*.407f,d,b*.105f,b*.105f,Night,a);
                        Shine(tip,b*.49f,.32f,hue.Core,a);
                    } else {
                        for(int k=-1;k<=1;k+=2) {
                            var line=end+across*(k*half*.49f);
                            var knot=line+d*w*(k==1?.19f:.29f);
                            Beam(line,knot,half*.53f,0,Night,Night,a,a);
                            Beam(line,knot-d*w*.04f,half*.4f,0,hue.Fire,hue.Core,a,a);
                        }
                    }
                    var burst=start+d*w*.31f;
                    Dart(burst,burst+Turn(d,1.14f)*r*.76f,w*.052f,hue,a);
                    Kernel(burst+Turn(d,1.09f)*r*.66f,Turn(d,4*t),w*.135f,corn,a);
                }
            }
            NeonArc(p,Unit(-.24f),r*.8f,r*.85f,-1.36f,2.31f,w*.087f,violet,a);
            NeonArc(p,Unit(-.24f),r*.8f,r*.85f,1.78f,2.31f,w*.087f,corn,a);
        }
    }
}
