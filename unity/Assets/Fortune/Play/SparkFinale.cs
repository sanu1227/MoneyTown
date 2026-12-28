using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct SparkInk
    {
        static readonly SparkColors Rose=new SparkColors(0xc21776,0xff277c,0xffc1f9);
        static readonly SparkColors Surf=new SparkColors(0x4d2acb,0x146cff,0x3efffc);
        static readonly SparkColors Gold=new SparkColors(0xe75312,0xffab13,0xfffa81);
        static readonly SparkColors Alarm=new SparkColors(0x880738,0xff2239,0xffad47);

        void Finale(Vector2 p,Vector2 floor,SparkColors hue,float age,float motion,bool loss)
        {
            float a=1-Ease((age-8.35f)/5.5f);
            if(a<=0) return;
            float t=Out(age/12);
            var rim=loss?Alarm:Gold;
            // Stage lighting stays up through the slam. There's no second
            // screen flash when the feet meet the floor.
            Panel(new Vector2(-24,-14),new Vector2(1624,-14),new Vector2(1624,914),new Vector2(-24,914),
                loss?0x330725:0x100734,a*(.49f+.2f*Ease(age/2)));
            for(int i=0;i<24;i++) {
                var u=Unit(i*Tau/24+.14f*t);
                int rgb=loss?i%2==0?Alarm.Fire:Alarm.Edge:i%4==0?Surf.Core:i%4==2?Rose.Fire:hue.Fire;
                Beam(p+u*90,p+u*1710,0,i%3==0?149:76,rgb,rgb,.4f*a,0);
            }
            if(!loss) {
                // Overlap shells of different diameters and flight times,
                // so the color travels from the rail towards center stage.
                Firework(new Vector2(284,321),244,(age+.86f)/10.9f,Rose,Gold,28,.16f);
                Firework(new Vector2(1312,364),264,(age-.34f)/11.1f,Surf,Gold,32,.04f);
                Firework(new Vector2(975,252),161,(age-2.6f)/10.6f,Gold,Rose,20,-.23f);
                Firework(new Vector2(558,387),157,(age-4.2f)/9.4f,Surf,Rose,18,.08f);
                Firework(new Vector2(1184,596),137,(age-5.9f)/7.9f,Rose,Gold,16,.23f);
            }
            for(int i=-1;i<=1;i+=2) {
                var start=new Vector2(800+i*742,845);
                var end=new Vector2(800+i*(272+133*t),-82);
                int color=loss?Alarm.Fire:i<0?Rose.Fire:Surf.Core;
                Beam(start,end,9,197,color,color,a*.86f,0);
                Beam(start,end,4,44,White,color,a*.68f,0);
                Flare(start,241,223,color,a);
                Light(start,(end-start).normalized,406,89,color,a*.74f);
                if(loss) {
                    // A blown fuse and two jagged fault lines, rather than
                    // a winner's firework behind a fallen teammate.
                    var inward=new Vector2(-i,0);
                    for(int j=0;j<3;j++) {
                        var v=Turn(inward,(j-1)*.57f*i);
                        Bolt(start-Vector2.up*413,v,428-112*t,1.45f-t*.7f,Alarm,a);
                    }
                }
                for(int j=0;j<15;j++) {
                    float x=(j+.56f)/15;
                    float y=898-x*794;
                    var b=new Vector2(800+i*824,y);
                    float reach=(64+(13*j%11)*13)*(1-.53f*t);
                    var v=(p-b).normalized;
                    float w=(j%4==0?26:11)*(1-.47f*t);
                    Beam(b,b+v*reach,w,0,Night,Night,a,a);
                    Beam(b,b+v*reach*.84f,w*.66f,0,rim.Fire,rim.Core,a,a);
                }
            }
            float hit=(motion-HitBeat.ToFloor)/5.6f;
            if(hit>=0 && hit<1) Aftershock(floor,hit,rim,a);
        }

        void Firework(Vector2 center,float radius,float time,SparkColors shell,SparkColors inside,
            int count,float offset)
        {
            if(time<0 || time>=1) return;
            float a=1-Ease((time-.54f)/.46f);
            float hang=time*time;
            float r=radius*(.14f+.86f*Out(time*1.24f));
            Flare(center,r*1.4f,r*1.4f,shell.Fire,.71f*a);
            Light(center,Vector2.right,r*1.92f,r*1.65f,shell.Fire,.58f*a);
            Light(center,Unit(.08f),r*1.78f,r*.27f,inside.Core,(1-Ease(time*1.74f))*.86f);
            Flare(center,r*.65f,r*.65f,inside.Core,(1-Ease(time*1.6f))*.86f);
            var fall=Vector2.up*(radius*.43f*hang);
            for(int i=0;i<count;i++) {
                var d=Unit(offset+i*Tau/count);
                var hue=i%4==0?inside:shell;
                float v=.81f+.045f*(i*13%6);
                float s=radius*(.029f+.009f*(i%3))*a;
                var tip=center+d*(r*v)+fall;
                var elbow=center+d*(r*v*(.63f+.28f*time))+fall*.37f;
                var start=center+d*(r*v*(.09f+.55f*time))+fall*.12f;
                // A two-part comet with a thin colored tail and a hot spark.
                Beam(start,elbow,s*.22f,s*.91f,hue.Fire,hue.Fire,0,.71f*a);
                Beam(elbow,tip,s*.91f,s*.56f,hue.Fire,hue.Core,.71f*a,.94f*a);
                Beam(start,elbow,0,s*.26f,hue.Core,hue.Core,0,a);
                Beam(elbow,tip,s*.26f,s*.2f,hue.Core,White,a,a);
                Light(tip,d,s*6,s*4,hue.Fire,a*.78f);
                if(i%4==0) Shine(tip,s*2.04f,.42f+time,hue.Core,a);
                else {
                    Flare(tip,s*2.8f,s*2.8f,hue.Fire,a,8);
                    Blade(tip-d*s,tip+d*s,s*.56f,.53f,hue.Core,White,hue.Core,a);
                }
                if(i%2!=0) {
                    var line=Turn(d,.11f);
                    var secondary=center+line*(r*.56f*v)+fall*.65f;
                    Blade(secondary-line*r*.26f,secondary+line*s,s*.47f,.92f,
                        inside.Fire,inside.Core,White,a);
                }
            }
            Shine(center,32*(1-time),time,shell.Core,a);
        }

        void Aftershock(Vector2 floor,float t,SparkColors hue,float a)
        {
            float r=94+332*Out(t);
            Flare(floor,r*1.52f,r*.41f,hue.Fire,a*.78f);
            Light(floor,Vector2.right,r*2.16f,r*.49f,hue.Core,a*(1-t));
            Arc(floor,Vector2.right,r,r*.31f,0,Tau,23*(1-t),hue.Fire,a,50,false);
            Arc(floor,Vector2.right,r,r*.31f,0,Tau,8*(1-t),White,a,50,false);
            for(int i=-1;i<=1;i+=2) {
                NeonArc(floor,Vector2.right*i,r*1.11f,r*.42f,-.24f,2.58f,24*(1-t),hue,a,26);
                for(int j=0;j<11;j++) {
                    var d=Unit(-(.09f+j*.124f));
                    d.x*=i;
                    float extent=74+(11*j%8)*19+134*Out(t);
                    var tip=floor+d*extent+Vector2.up*(t*t*139);
                    var tail=floor+d*extent*(.13f+.66f*t)+Vector2.up*(t*t*139);
                    float w=(5+2*(j%4))*(1-.76f*t);
                    Blade(tail,tip,w,.8f,hue.Fire,hue.Core,White,a);
                    if(j%3==0) Shine(tip,20*(1-.64f*t),.33f,hue.Core,a);
                }
            }
        }
    }
}
