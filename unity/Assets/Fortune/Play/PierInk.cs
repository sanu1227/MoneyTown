using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // Light the bulbs in the painted rail, in the same camera space and
    // on the same canvas as the stage. No particles or per-bulb objects.
    internal readonly partial struct PierInk
    {
        readonly VertexHelper mesh;
        readonly PierCue cue;

        // Each row runs from the middle to one edge of the 1600 x 900 frame.
        // The artist left a different number of lamps on the two sides.
        static readonly Vector2[][] Rails={
            new[] {
                P(696,181),P(653,183),P(609,184),P(560,163),P(509,189),P(461,193),
                P(422,196),P(381,200),P(339,206),P(287,184),P(236,224),P(192,233),
                P(146,247),P(88,225),P(46,295),P(16,320)
            },
            new[] {
                P(924,181),P(960,183),P(998,184),P(1050,163),P(1105,190),P(1159,194),
                P(1210,199),P(1259,205),P(1314,184),P(1363,224),P(1410,234),P(1455,247),
                P(1512,225),P(1553,295),P(1584,320)
            },
            new[] {
                P(761,197),P(665,198),P(559,201),P(477,205),P(357,215),
                P(254,229),P(104,258),P(58,275),P(44,282),P(23,294)
            },
            new[] {
                P(887,197),P(970,198),P(1076,202),P(1152,206),P(1221,213),
                P(1264,218),P(1358,232),P(1481,258),P(1542,281),P(1575,298)
            },
            new[] {
                P(709,182),P(662,181),P(617,183),P(534,187),P(495,189),P(451,191),
                P(420,194),P(364,199),P(330,204),P(295,207),P(237,217),P(204,222),
                P(169,231),P(108,247),P(76,257),P(41,271)
            },
            new[] {
                P(955,181),P(999,182),P(1042,184),P(1117,188),P(1147,190),P(1176,194),
                P(1232,198),P(1263,202),P(1297,206),P(1358,215),P(1392,221),P(1428,228),
                P(1490,246),P(1524,257),P(1559,271)
            }
        };
        static Vector2 P(float x,float y) => new Vector2(x-800,450-y);

        internal PierInk(VertexHelper mesh,PierCue cue)
        {
            this.mesh=mesh;
            this.cue=cue;
        }

        public void Draw()
        {
            Rail(Rails[cue.Stage*2],-1);
            Rail(Rails[cue.Stage*2+1],1);
            if(cue.Stage==1 && cue.Full) Meter();
        }

        void Rail(Vector2[] lamps,int side)
        {
            // A slow reflection passes when the midway is idle.
            float sweep=(cue.Tick%96)/46f-.3f;
            for(int i=0;i<lamps.Length;i++) {
                float u=(float)i/(lamps.Length-1);
                float live=cue.Lamp(u);
                float glint=cue.Full?.32f*Mathf.Max(0,1-Mathf.Abs(sweep-u)*9):0;
                float amount=Mathf.Max(live,glint);
                if(amount<.02f) continue;
                int color=cue.Stage==0?0xffb62d:cue.Stage==1?0x46eaff:(i%2==0?0xffdc60:0x6dfffa);
                if(cue.Inward && live>=glint) color=0xff5570;
                Spark(lamps[i],side,amount,color);
            }
            if(cue.Stage!=1) {
                float last=cue.Lamp(1);
                if(last>.02f) {
                    var p=cue.Stage==0?P(800+704*side,759):P(800+721*side,749);
                    Spark(p,side,last,cue.Stage==0?0xffb223:0xff359e,1.55f);
                }
            }
        }

        static Color32 Ink(int value,float a) =>
            new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,(byte)(255*Mathf.Clamp01(a)));

        void Point(Vector2 p,Color32 tint) => mesh.AddVert(p,tint,Vector2.zero);

        static readonly Vector2[] Octagon=Wheel(8);

        void Glow(Vector2 p,float r,int tint,float alpha)
        {
            int root=mesh.currentVertCount;
            Point(p,Ink(tint,alpha));
            var edge=Ink(tint,0);
            for(int i=0;i<8;i++) Point(p+Octagon[i]*r,edge);
            for(int i=0;i<8;i++) mesh.AddTriangle(root,root+1+i,root+1+(i+1)%8);
        }

        void Diamond(Vector2 p,Vector2 axis,Vector2 side,Color32 color)
        {
            int n=mesh.currentVertCount;
            Point(p+axis,color); Point(p+side,color);
            Point(p-axis,color); Point(p-side,color);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }

        static Vector2[] Wheel(int count)
        {
            var a=new Vector2[count];
            for(int i=0;i<count;i++) {
                float angle=i*(Mathf.PI*2/count);
                a[i]=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            }
            return a;
        }
        static readonly Vector2[] Sound=Wheel(16),Star=Wheel(10);

        void Pulse(Vector2 p,float r,float amount)
        {
            var edge=Ink(0x98fcff,amount);
            var inner=Ink(0xf7ffed,amount);
            int root=mesh.currentVertCount;
            for(int i=0;i<Sound.Length;i++) {
                Point(p+Sound[i]*r,edge);
                Point(p+Sound[i]*(r-2.5f),inner);
            }
            for(int i=0;i<Sound.Length;i++) {
                int n=root+i*2,next=root+((i+1)%Sound.Length)*2;
                mesh.AddTriangle(n,n+1,next);
                mesh.AddTriangle(n+1,next,next+1);
            }
        }

        void Prize(Vector2 p,float r,int tint,float amount)
        {
            int root=mesh.currentVertCount;
            var edge=Ink(tint,amount);
            Point(p,Ink(0xffffff,1.4f*amount));
            for(int i=0;i<Star.Length;i++) Point(p+Star[i]*((i&1)==0?r:r*.48f),edge);
            for(int i=0;i<Star.Length;i++) mesh.AddTriangle(root,root+i+1,root+1+(i+1)%Star.Length);
        }

        void Spark(Vector2 p,int side,float amount,int tint,float size=1)
        {
            float r=size*(8+16*amount);
            Glow(p,r*1.7f,tint,.82f*amount);
            if(!cue.Full) return;
            if(cue.Stage==1) {
                Pulse(p,r*.78f,amount);
                return;
            }
            if(cue.Stage==2) {
                Prize(p,r*.78f,tint,amount);
                return;
            }
            var up=new Vector2(side*.19f,1);
            var across=new Vector2(1,-side*.19f);
            var shine=Ink(0xfffdde,1.3f*amount);
            Diamond(p,up*r,across*(r*.15f),shine);
            Diamond(p,across*(r*.73f),up*(r*.14f),shine);
        }

        // Exact segments in the DJ's booth. The lightning bolt cuts through
        // the two short center columns, so they have their own stops.
        static readonly int[] Columns={677,694,712,729,745,757,769,782,799,815,829,843,859,875,891,907,924,942};
        static readonly int[] Caps={5,6,9,6,6,4,5,2,4,4,6,5,7,8,6,9,6,6};
        static readonly int[] Rows={168,163,158,153,147,142,136,129,123};

        void Meter()
        {
            float pulse=cue.Power*Mathf.Clamp01(1-cue.Age/7);
            float t=cue.Tick*(Mathf.PI/10);
            var shade=Ink(0x180d45,.67f);
            var top=Ink(cue.Inward?0xff867c:0xfff4bc,.41f+.35f*pulse);
            for(int i=0;i<Columns.Length;i++) {
                int cap=Caps[i];
                float level=.55f+.17f*Mathf.Sin(t+i*.82f)+.09f*Mathf.Sin(2*t-i*.39f)+.42f*pulse;
                int lit=Mathf.Clamp(Mathf.RoundToInt(level*cap),1,cap);
                float half=i==5?4:i==9?5:6;
                for(int j=lit-1;j<cap;j++) {
                    var p=P(Columns[i],Rows[j]);
                    int n=mesh.currentVertCount;
                    var c=j==lit-1?top:shade;
                    Point(new Vector2(p.x-half,p.y+2),c);
                    Point(new Vector2(p.x+half,p.y+2),c);
                    Point(new Vector2(p.x+half,p.y-2),c);
                    Point(new Vector2(p.x-half,p.y-2),c);
                    mesh.AddTriangle(n,n+1,n+2);
                    mesh.AddTriangle(n,n+2,n+3);
                }
            }
            float bass=.26f+.16f*Mathf.Cos(t*2)+.55f*pulse;
            Glow(P(609,145),31,0xffb522,bass);
            Glow(P(1010,145),31,0xffb522,bass);
        }
    }
}
