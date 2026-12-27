using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // Slanted comic plates, rings, and triangular player pointers share one UI material.
    public sealed class InkShape : MaskableGraphic
    {
        int mode;
        float amount;
        Vector2 tip;
        Vector2 start,bend;
        // The hit value is positioned after the actors. Fade only the
        // tapered part passing through that value, in the brush's own space.
        Rect lettering;
        public void LeaveSpace(Rect label,Vector2 offset)
        {
            if(mode!=5 && (mode!=1 || amount<=0)) return;
            var center=rectTransform.anchoredPosition;
            label.x+=offset.x-center.x;
            label.y=-label.yMax-offset.y-center.y;
            if(!label.Overlaps(rectTransform.rect)) return;
            if(mode==5) {
                // Project the curve onto the normal of its chord. At its
                // widest the bow is half the distance to the control point.
                // Skip distant diagonal strokes before rebuilding any mesh.
                var n=new Vector2(tip.y-start.y,start.x-tip.x).normalized;
                float bow=.5f*Vector2.Dot(n,bend-start);
                float distance=Vector2.Dot(label.center-start,n);
                float margin=Mathf.Abs(n.x)*label.width*.5f+Mathf.Abs(n.y)*label.height*.5f+amount;
                if(distance>Mathf.Max(0,bow)+margin || distance<Mathf.Min(0,bow)-margin) return;
            }
            lettering=label;
            SetVerticesDirty();
        }

        public void Brush(Vector2 a,Vector2 b,Vector2 c,float width)
        {
            if(mode==5 && start==a && bend==b && tip==c && amount==width && lettering.width==0) return;
            lettering=default;
            mode=5;
            start=a;
            bend=b;
            tip=c;
            amount=width;
            SetVerticesDirty();
        }

        // One tapered quadratic stroke. Short straight ones double as comic ink splinters.
        void DrawBrush(VertexHelper mesh)
        {
            int segments=(bend-(start+tip)*.5f).sqrMagnitude<1?4:22;
            bool protect=lettering.width>0,open=true;
            // The tangent of a quadratic is at most twice the longer arm.
            // Keep adjacent samples within 8 units. A nonzero edge and its
            // neighbour then stay on the same side of the reserved box.
            const float gap=16;
            if(protect) {
                float arm=Mathf.Max((start-bend).magnitude,(bend-tip).magnitude);
                segments=Mathf.Max(segments,Mathf.CeilToInt(4*arm/gap));
            }
            for(int i=0;i<=segments;i++) {
                float t=(float)i/segments;
                Vector2 a=Vector2.Lerp(start,bend,t),b=Vector2.Lerp(bend,tip,t);
                var p=Vector2.Lerp(a,b,t);
                var normal=new Vector2(a.y-b.y,b.x-a.x).normalized;
                float radius=amount*.5f*(4*t*(1-t))*(.45f+t);
                float clear=1;
                if(protect) {
                    float horizontal=Mathf.Abs(p.x-lettering.center.x)-lettering.width*.5f;
                    float vertical=Mathf.Abs(p.y-lettering.center.y)-lettering.height*.5f;
                    clear=Mathf.Clamp01((Mathf.Max(horizontal,vertical)-gap)/Mathf.Max(24,amount));
                }
                var side=normal*(radius*clear);
                mesh.AddVert(p+side,color,Vector2.zero);
                mesh.AddVert(p-side,color,Vector2.zero);
                bool draw=open || clear>0;
                open=clear>0;
                if(i==0 || !draw) continue;
                int v=i*2;
                mesh.AddTriangle(v-2,v-1,v);
                mesh.AddTriangle(v,v-1,v+1);
            }
        }
#if FESTIVAL_PROBE
        // Rebuild both versions of this exact stroke. Separating axes are
        // the bounds of the label and the three normals of each triangle.
        internal int CheckLettering(VertexHelper mesh,System.Collections.Generic.List<UIVertex> vertices)
        {
            if(mode!=5 && mode!=1 || lettering.width==0 || color.a<.08f) return 0;
            Rect box=lettering;
            Vector2 center=box.center,half=box.size*.5f;
            bool Across(Vector2 x,Vector2 y,Vector2 z)
            {
                Vector2 n=new Vector2(y.y-x.y,x.x-y.x);
                float depth=Mathf.Abs(n.x)*half.x+Mathf.Abs(n.y)*half.y;
                float a=Vector2.Dot(n,x),b=Vector2.Dot(n,z);
                return Mathf.Min(a,b)>=depth || Mathf.Max(a,b)<=-depth;
            }
            bool Touches()
            {
                OnPopulateMesh(mesh);
                vertices.Clear();
                mesh.GetUIVertexStream(vertices);
                for(int i=0;i<vertices.Count;i+=3) {
                    Vector2 a=(Vector2)vertices[i].position-center,b=(Vector2)vertices[i+1].position-center;
                    Vector2 c=(Vector2)vertices[i+2].position-center;
                    var low=Vector2.Min(a,Vector2.Min(b,c));
                    var high=Vector2.Max(a,Vector2.Max(b,c));
                    if(low.x>=half.x || low.y>=half.y || high.x<=-half.x || high.y<=-half.y) continue;
                    if(Mathf.Abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x))<.001f) continue;
                    if(!Across(a,b,c) && !Across(b,c,a) && !Across(c,a,b)) return true;
                }
                return false;
            }
            int after=Touches()?2:0;
            lettering=default;
            try { return after|(Touches()?1:0); }
            finally { lettering=box; }
        }
#endif
        public void Rays(Vector2 point,float progress)
        {
            if(mode==6 && tip==point && amount==progress) return;
            mode=6;
            tip=point;
            amount=progress;
            SetVerticesDirty();
        }

        static void Wedge(VertexHelper mesh,Vector2 root,Vector2 side,Vector2 end,Color32 tint)
        {
            int first=mesh.currentVertCount;
            mesh.AddVert(root+side,tint,Vector2.zero);
            mesh.AddVert(root-side,tint,Vector2.zero);
            mesh.AddVert(end,tint,Vector2.zero);
            mesh.AddTriangle(first,first+1,first+2);
        }

        // One mesh for the entire border. Keep the centre clear, and never draw new
        // random numbers each frame: a held impact must be a still comic panel.
        void DrawRays(VertexHelper mesh,Rect r)
        {
            Color32 outline=color;
            var light=new Color32(255,245,198,outline.a);
            for(int edge=0;edge<4;edge++) {
                bool horizontal=edge<2;
                Vector2 axis=horizontal?Vector2.right:Vector2.up;
                int count=horizontal?18:11;
                for(int i=0;i<count;i++) {
                    int id=17*edge+7*i;
                    float u=(i+.16f+.05f*(id%13))/count;
                    Vector2 root=horizontal?
                        new Vector2(Mathf.Lerp(r.xMin,r.xMax,u),edge==0?r.yMin:r.yMax):
                        new Vector2(edge==2?r.xMin:r.xMax,Mathf.Lerp(r.yMin,r.yMax,u));
                    Vector2 d=tip-root;
                    float span=d.magnitude;
                    if(span<=225) continue;
                    float depth=Mathf.Min(1-210/span,(.15f+(id*5%17)*.012f)*(1-.58f*amount));
                    float width=(3+id*3%10)*(1-.48f*amount);
                    Wedge(mesh,root,axis*width,root+d*depth,outline);
                    Wedge(mesh,root,axis*width*.48f,root+d*(depth*.84f),light);
                    if(id%3==0) {
                        Vector2 twin=root+axis*(width+9);
                        Wedge(mesh,twin,axis*3,Vector2.Lerp(twin,tip,depth*.77f),outline);
                    }
                }
            }
        }

        internal void Prize(float time) => Set(13,time);

        // The paper and both glints share one retained graphic. The centre of
        // its rectangle is beside the portrait, clear of buttons and numbers.
        void IssueTicket(VertexHelper mesh)
        {
            float spring=amount<1?Mathf.Sin(amount*Mathf.PI):0;
            float ease=1-(1-amount)*(1-amount);
            var center=new Vector2(-8*spring,-78+95*ease+53*spring);
            float side=98*(.54f+.46f*ease);
            float angle=(14-37*(1-ease)+spring*9)*Mathf.Deg2Rad;
            var right=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var up=new Vector2(-right.y,right.x);
            new DuoArt(mesh,new Rect(0,0,side,side),255).Draw((int)ParkProp.GoldenTicket);
            var point=UIVertex.simpleVert;
            for(int i=0;i<mesh.currentVertCount;i++) {
                mesh.PopulateUIVertex(ref point,i);
                point.position=center+right*point.position.x+up*point.position.y;
                mesh.SetUIVertex(point,i);
            }
            if(spring<=0) return;
            void Spark(Vector2 p,float size)
            {
                float s=size*spring;
                DrawStar(mesh,new Rect(p.x-s/2,p.y-s/2,s,s));
            }
            Spark(center+new Vector2(-32,-43),22);
            Spark(center+new Vector2(42,28),31);
        }

        int stop;
        internal void RidePass(int stage,float press)
        {
            if(mode==12 && stage==stop && press==amount) return;
            mode=12;
            stop=stage;
            amount=press;
            SetVerticesDirty();
        }

        PierCue lights;
        RideMotion road;
        int foil;
        float foilScale,foilAge;
        internal void Foil(int ticket,float scale,float tick)
        {
            mode=16; foil=ticket; foilScale=scale; foilAge=tick;
            SetVerticesDirty();
        }
        internal void Midway(RideMotion motion,bool front)
        {
            mode=front?15:14;
            road=motion;
            SetVerticesDirty();
        }
        internal void Lights(PierCue cue)
        {
            mode=10;
            lights=cue;
            SetVerticesDirty();
        }

        int paper;
        public void Balloon(Vector2 point,bool shout,int fill)
        {
            int kind=shout?4:3;
            if(mode==kind && tip==point && paper==fill) return;
            paper=fill;
            mode=kind;
            tip=point;
            SetVerticesDirty();
        }

        // The word balloon and its tail share a single outline. The first ray aims at the speaker.
        void DrawBalloon(VertexHelper mesh,Rect r)
        {
            bool shout=mode==4;
            int n=shout?36:80;
            var fill=new Color32((byte)(paper>>16),(byte)(paper>>8),(byte)paper,255);
            var radius=r.size*.5f;
            float start=Mathf.Atan2(tip.y/radius.y,tip.x/radius.x);
            mesh.AddVert(Vector2.zero,fill,Vector2.zero);
            for(int i=0;i<n;i++) {
                float a=start+i*(2*Mathf.PI/n);
                var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float k=1+.023f*Mathf.Sin(3*a)+.013f*Mathf.Cos(5*a);
                if(shout) k*=(i%2==0?1.04f:.815f)+.038f*Mathf.Sin(i*7);
                var edge=Vector2.Scale(radius,ray)*k;
                float line=shout?6:4.6f+1.1f*Mathf.Sin(5*a);
                var inner=edge-ray*line;
                if(i==0) {
                    inner=Vector2.Lerp(tip,edge,.32f);
                    edge=tip;
                }
                mesh.AddVert(inner,fill,Vector2.zero);
                mesh.AddVert(inner,color,Vector2.zero);
                mesh.AddVert(edge,color,Vector2.zero);
                int p=1+i*3,q=1+((i+1)%n)*3;
                mesh.AddTriangle(0,p,q);
                mesh.AddTriangle(p+1,p+2,q+1);
                mesh.AddTriangle(q+1,p+2,q+2);
            }
        }
        // One warm paper plume, mirrored about its low, narrow end. The contour and curl are
        // fixed while it expands, so the texture never jumps to a new random shape mid-step.
        static readonly Vector2[] Sand={
            new Vector2(0,.08f), new Vector2(.19f,.11f), new Vector2(.26f,.31f),
            new Vector2(.31f,.59f), new Vector2(.46f,.49f),
            new Vector2(.48f,.92f), new Vector2(.65f,.93f),
            new Vector2(.85f,.98f), new Vector2(.84f,.54f),
            new Vector2(1,.53f), new Vector2(.98f,.27f),
            new Vector2(.97f,.02f), new Vector2(.74f,.05f),
            new Vector2(.35f,-.01f), new Vector2(0,.08f)
        };

        void DrawDust(VertexHelper mesh,Rect r)
        {
            Vector2 At(Vector2 p) => new Vector2(r.center.x+amount*(p.x-.5f)*r.width,r.yMin+p.y*r.height);
            var pivot=At(new Vector2(.61f,.30f));
            Color32 outline=color;
            var cream=new Color32(255,245,211,outline.a);
            var gold=new Color32(251,172,84,outline.a);
            mesh.AddVert(pivot,cream,Vector2.zero);
            const int slices=6;
            for(int k=0;k<Sand.Length-2;k+=2) {
                for(int i=0;i<slices;i++) {
                    float t=i/(float)slices;
                    var a=Vector2.Lerp(Sand[k],Sand[k+1],t);
                    var b=Vector2.Lerp(Sand[k+1],Sand[k+2],t);
                    var p=Vector2.Lerp(a,b,t);
                    var edge=At(p);
                    float distance=(edge-pivot).magnitude;
                    float inset=Mathf.Min(distance*.29f,1.9f+.014f*r.width);
                    var inner=Vector2.MoveTowards(edge,pivot,inset);
                    mesh.AddVert(inner,p.y<.15f?gold:cream,Vector2.zero);
                    mesh.AddVert(inner,outline,Vector2.zero);
                    mesh.AddVert(edge,outline,Vector2.zero);
                }
            }
            int count=mesh.currentVertCount;
            for(int i=1;i<count;i+=3) {
                int j=i+3>=count?1:i+3;
                mesh.AddTriangle(0,i,j);
                mesh.AddTriangle(i+1,i+2,j+1);
                mesh.AddTriangle(j+1,i+2,j+2);
            }
            var eye=At(new Vector2(.665f,.56f));
            const int segments=14;
            for(int i=0;i<=segments;i++) {
                float t=i/(float)segments;
                float angle=1.4f+5.6f*t;
                Vector2 dir=new Vector2(amount*Mathf.Cos(angle),Mathf.Sin(angle));
                var p=eye+dir*r.height*(.22f-.18f*t);
                var side=dir*(.035f*r.height*4*t*(1-t));
                int j=mesh.currentVertCount;
                mesh.AddVert(p-side,outline,Vector2.zero);
                mesh.AddVert(p+side,outline,Vector2.zero);
                if(i==0) continue;
                mesh.AddTriangle(j-2,j-1,j);
                mesh.AddTriangle(j,j-1,j+1);
            }
        }

        // Two nested five-point stars. A plus sign would mean healing.
        void DrawStar(VertexHelper mesh,Rect r)
        {
            for(int layer=0;layer<2;layer++) {
                Color32 tint=layer==0?new Color32(19,19,42,(byte)(color.a*255)):(Color32)color;
                float radius=r.width*(layer==0?.5f:.32f);
                int hub=mesh.currentVertCount;
                mesh.AddVert(r.center,tint,Vector2.zero);
                for(int i=0;i<10;i++) {
                    float a=i*(Mathf.PI/5);
                    float length=(i&1)==0?radius:.48f*radius;
                    mesh.AddVert(r.center+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*length,tint,Vector2.zero);
                }
                for(int i=0;i<10;i++) mesh.AddTriangle(hub,hub+1+i,hub+1+(i+1)%10);
            }
        }

        // A soft pool fading up into the rafters. One mesh with feathered
        // edges so the stage doesn't blink as crew change position.
        void DrawFootLight(VertexHelper mesh,Rect r)
        {
            Color32 lit=color;
            for(int row=0;row<3;row++) {
                float y=r.yMin+r.height*(row==0?0:row==1?.24f:1);
                float radius=r.width*(row==0?.5f:row==1?.44f:.18f);
                for(int i=-2;i<=2;i++) {
                    Color32 ink=lit;
                    int edge=Mathf.Abs(i);
                    ink.a=(byte)(lit.a*(row==2 || edge==2?0:edge==1?.72f:1)*(row==1?.84f:1));
                    mesh.AddVert(new Vector2(r.center.x+i*.5f*radius,y),ink,Vector2.zero);
                    if(row==0 || i==-2) continue;
                    int n=mesh.currentVertCount-1;
                    mesh.AddTriangle(n-6,n-1,n);
                    mesh.AddTriangle(n-6,n,n-5);
                }
            }
        }

        // Two continuous strips. Separate rotated plates leave hairline gaps
        // at each bend and stack several layers of alpha on a moving crest.
        internal void Surf(float time,float impact)
        {
            if(mode==27 && tip.x==time && tip.y==impact) return;
            tip=new Vector2(time,impact);
            mode=27;
            SetVerticesDirty();
        }

        void DrawSurf(VertexHelper mesh,Rect r)
        {
            const int steps=96;
            const int rows=4;
            for(int layer=0;layer<2;layer++) {
                Color32 crest=new Color32(236,255,255,225);
                Color32 face=layer==0?new Color32(35,226,244,180):new Color32(10,171,255,185);
                Color32 deep=layer==0?new Color32(15,128,230,130):new Color32(32,68,208,84);
                for(int k=0;k<=steps;k++) {
                    float u=(float)k/steps;
                    float edge=Mathf.Clamp01(11*Mathf.Min(u,1-u));
                    float phase=layer*1.75f+u*16-tip.x*.185f;
                    float height=(13+15*tip.y)*Mathf.Sin(phase)+4*Mathf.Sin(2*phase+.5f);
                    float x=r.xMin+r.width*u;
                    float y=r.center.y+33-34*layer+height;
                    float w=edge*(4+Mathf.Sin(phase));
                    float curl=edge*(4+3*Mathf.Cos(phase));
                    int first=mesh.currentVertCount;
                    mesh.AddVert(new Vector2(x+curl,y),crest,Vector2.zero);
                    mesh.AddVert(new Vector2(x+curl,y-w),crest,Vector2.zero);
                    mesh.AddVert(new Vector2(x+curl,y-w-2*edge),face,Vector2.zero);
                    mesh.AddVert(new Vector2(x,y-edge*(49+height*.44f)),deep,Vector2.zero);
                    if(k==0) continue;
                    for(int i=first;i<first+rows-1;i++) {
                        mesh.AddTriangle(i-rows,i,i-rows+1);
                        mesh.AddTriangle(i-rows+1,i,i+1);
                    }
                }
            }
        }

        // At the end of the exchange the scenery briefly becomes the
        // outside of a printed ticket. All the teeth live under the actors.
        internal void FinalPrint(Vector2 point,float progress,int index)
        {
            if(mode==38 && tip==point && amount==progress && contactStyle==index) return;
            mode=38;
            tip=point;
            amount=progress;
            contactStyle=index;
            SetVerticesDirty();
        }

        void PrintBorder(VertexHelper mesh,Rect bounds)
        {
            Color32 ink=color;
            int rgb=Board.Colors[contactStyle&3];
            var hue=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,ink.a);
            var shade=new Color32(13,10,42,(byte)(ink.a*.83f));
            var space=new Color32(23,12,58,0);
            var shine=new Color32(255,242,189,(byte)(ink.a*.87f));
            var tint=hue;
            tint.a=(byte)(ink.a*.41f);
            float close=1-amount;
            for(int edge=0;edge<4;edge++) {
                bool xAxis=edge<2;
                Vector2 axis=xAxis?Vector2.right:Vector2.up;
                Vector2 root=new Vector2(edge==3?bounds.xMax:bounds.xMin,edge==1?bounds.yMax:bounds.yMin);
                float length=xAxis?bounds.width:bounds.height;
                Vector2 tail=root+axis*length;
                int k=mesh.currentVertCount;
                mesh.AddVert(root,shade,Vector2.zero);
                mesh.AddVert(tail,shade,Vector2.zero);
                mesh.AddVert(tip,space,Vector2.zero);
                mesh.AddTriangle(k,k+1,k+2);
            }
            for(int edge=0;edge<4;edge++) {
                bool xAxis=edge<2;
                Vector2 axis=xAxis?Vector2.right:Vector2.up;
                Vector2 start=new Vector2(edge==3?bounds.xMax:bounds.xMin,edge==1?bounds.yMax:bounds.yMin);
                int count=xAxis?19:11;
                float length=xAxis?bounds.width:bounds.height;
                for(int i=0;i<count;i++) {
                    int id=(i+13*edge)*31;
                    var root=start+axis*((i+.3f+(id%7)*.064f)/count*length);
                    float distance=(tip-root).magnitude;
                    if(distance<=218) continue;
                    float depth=Mathf.Min(1-201/distance,(.28f+.023f*(id%16))*(.59f+.41f*close));
                    var ray=(tip-root)*depth;
                    if(i%3==1) {
                        Wedge(mesh,root,axis*(66+id%43),root+ray,tint);
                        Wedge(mesh,root+axis*24,axis*4,root+ray*.93f,hue);
                    } else {
                        Wedge(mesh,root,axis*(12+id%21),root+ray*.91f,ink);
                        Wedge(mesh,root,axis*7,root+ray*(i%2==1?.68f:.93f),hue);
                    }
                    if(i%3!=1) Wedge(mesh,root+axis*17,axis*(2+id%4),root+ray*.8f,shine);
                    // Screen-tone dots thin towards the middle of the panel.
                    if(i%2!=0) continue;
                    for(int j=0;j<5;j++) {
                        float d=(j+1)*29f;
                        if(d>distance-205) break;
                        Vector2 p=root+axis*35+ray.normalized*d;
                        float r=(9-j*1.4f)*close;
                        Wedge(mesh,p,Vector2.right*r,p+Vector2.up*r,tint);
                        Wedge(mesh,p,Vector2.right*r,p-Vector2.up*r,tint);
                    }
                }
            }
        }

        int contactStyle;
        internal void Missile(int material,Vector2 direction,float travel)
        {
            if(mode==40 && contactStyle==material && tip==direction && amount==travel) return;
            mode=40;
            contactStyle=material;
            tip=direction;
            amount=travel;
            SetVerticesDirty();
        }

        internal void Ruling(int verdict,float zoom,float phase,float tilt)
        {
            if(mode==54 && contactStyle==verdict && amount==phase && tip.x==zoom && tip.y==tilt) return;
            mode=54;
            contactStyle=verdict;
            amount=phase;
            tip=new Vector2(zoom,tilt);
            SetVerticesDirty();
        }

        internal void HitStub(int trim,float release)
        {
            if(mode==57 && contactStyle==trim && amount==release) return;
            mode=57;
            contactStyle=trim;
            amount=release;
            SetVerticesDirty();
        }

        internal void PressStrip(int holes,float seconds)
        {
            if(mode==53 && contactStyle==holes && seconds==amount) return;
            mode=53;
            contactStyle=holes;
            amount=seconds;
            SetVerticesDirty();
        }

        internal void TicketBorder(int stub,float age,int tint)
        {
            if(mode==39 && contactStyle==stub && amount==age && paper==tint) return;
            mode=39;
            contactStyle=stub;
            amount=age;
            paper=tint;
            SetVerticesDirty();
        }

        Vector2 faceEdge;
        int contactVerb;
        public void Contact(int style,Vector2 direction,float life,bool front,Vector2 edge,int verb)
        {
            int next=front?37:36;
            if(mode==next && contactStyle==style && tip==direction && amount==life && faceEdge==edge && contactVerb==verb) return;
            faceEdge=edge;
            contactVerb=verb;
            mode=next;
            contactStyle=style;
            tip=direction;
            amount=life;
            SetVerticesDirty();
        }

        internal void ToyBreak(MaterialHit kind,float side,float progress,bool splash)
        {
            int next=splash?44:43;
            if(mode==next && contactStyle==(int)kind && amount==progress && tip.x==side) return;
            mode=next;
            tip=new Vector2(side,0);
            contactStyle=(int)kind;
            amount=progress;
            SetVerticesDirty();
        }

        internal void LandingPrint(int style,float time)
        {
            if(mode==42 && contactStyle==style && amount==time) return;
            mode=42;
            contactStyle=style;
            amount=time;
            SetVerticesDirty();
        }

        internal void DoubleTicket(Vector2 origin,Vector2 edge,int style,float time)
        {
            if(mode==49 && tip==edge && bend==origin && contactStyle==style && amount==time) return;
            mode=49;
            tip=edge;
            bend=origin;
            contactStyle=style;
            amount=time;
            SetVerticesDirty();
        }

        internal void PropCue(int hero,float side,float time,bool loose)
        {
            int kind=loose?51:48;
            if(mode==kind && contactStyle==hero && tip.x==side && amount==time) return;
            mode=kind;
            contactStyle=hero;
            tip=new Vector2(side,0);
            amount=time;
            SetVerticesDirty();
        }

        internal void Skid(float side,int tint,bool sparks,float time)
        {
            int next=sparks?47:46;
            if(mode==next && tip.x==side && contactStyle==tint && amount==time) return;
            mode=next;
            tip=new Vector2(side,0);
            contactStyle=tint;
            amount=time;
            SetVerticesDirty();
        }

        internal void Bumper(float side,float bounce,float gap)
        {
            if(mode==45 && tip.x==side && tip.y==bounce && amount==gap) return;
            mode=45;
            tip=new Vector2(side,bounce);
            amount=gap;
            SetVerticesDirty();
        }

        internal void MistakeMark(Slip slip,bool left,float time)
        {
            if(mode==41 && contactStyle==(int)slip && tip.x==(left?-1:1) && amount==time) return;
            mode=41;
            contactStyle=(int)slip;
            tip=left?Vector2.left:Vector2.right;
            amount=time;
            SetVerticesDirty();
        }

        public void Set(int kind,float value)
        {
            if(kind==mode && value==amount && lettering.width==0) return;
            lettering=default;
            mode=kind;
            amount=value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            if(mode==57) {
                new DuoArt(mesh,r,((Color32)color).a,136,76).HitStub(contactStyle,amount);
                return;
            }
            if(mode==56) {
                new DuoArt(mesh,r,((Color32)color).a,65,52).SplashStub(amount);
                return;
            }
            if(mode==55) {
                new DuoArt(mesh,r,((Color32)color).a,200,200).SplashFan(amount);
                return;
            }
            if(mode==54) {
                new MidwayInk(mesh,default).Ruling(contactStyle,tip.x,amount,tip.y);
                return;
            }
            if(mode==53) {
                new DuoArt(mesh,r,((Color32)color).a,DuoArt.PressWidth,DuoArt.PressHeight)
                    .PressStrip(contactStyle,amount,amount>=0);
                return;
            }
            if(mode==52) {
                new DuoArt(mesh,r,((Color32)color).a,DuoArt.PlungerWidth,DuoArt.PlungerHeight).Pinball(amount);
                return;
            }
            if(mode==51) {
                new DuoArt(mesh,r,((Color32)color).a).LooseArt(contactStyle,tip.x,amount);
                return;
            }
            if(mode==50) {
                new DuoArt(mesh,r,((Color32)color).a,64,88).FullHeart(amount);
                return;
            }
            if(mode==49) {
                new DuoArt(mesh,r,((Color32)color).a,DuoArt.SplitSize,DuoArt.SplitSize)
                    .DoubleArt(bend,tip,contactStyle,amount);
                return;
            }
            if(mode==48) {
                new DuoArt(mesh,r,((Color32)color).a).ReadyArt(contactStyle,tip.x,amount);
                return;
            }
            if(mode==46 || mode==47) {
                new DuoArt(mesh,r,((Color32)color).a,480,192).SkidArt(tip.x,contactStyle,mode==47,amount);
                return;
            }
            if(mode==45) {
                new DuoArt(mesh,r,((Color32)color).a).Bumper(tip.x,tip.y,amount);
                return;
            }
            if(mode==43 || mode==44) {
                new DuoArt(mesh,r,((Color32)color).a,360,360)
                    .ToyPieces((MaterialHit)contactStyle,tip.x,amount,mode==44);
                return;
            }
            if(mode==42) {
                new DuoArt(mesh,r,((Color32)color).a,760,760).LandingArt(contactStyle,amount);
                return;
            }
            if(mode==41) {
                new DuoArt(mesh,r,((Color32)color).a,112,112).MistakeMark((Slip)contactStyle,amount,tip.x<0);
                return;
            }
            if(mode==40) {
                new DuoArt(mesh,r,((Color32)color).a,88,88).Missile(contactStyle,tip,amount);
                return;
            }
            if(mode==39) {
                new DuoArt(mesh,r,((Color32)color).a,1600,620).TicketArt(contactStyle,amount,paper);
                return;
            }
            if(mode==38) { PrintBorder(mesh,r); return; }
            if(mode==36 || mode==37) {
                new DuoArt(mesh,r,((Color32)color).a,440,440).ContactArt(contactStyle,tip,amount,mode==37,faceEdge,contactVerb);
                return;
            }
            if(mode==35) {
                new DuoArt(mesh,r,((Color32)color).a).RepairUnit((int)amount);
                return;
            }
            if(mode==34) {
                new DuoArt(mesh,r,((Color32)color).a).Globe();
                return;
            }
            if(mode==33) {
                new DuoArt(mesh,r,((Color32)color).a).KickBoot((int)amount);
                return;
            }
            if(mode==32) {
                new DuoArt(mesh,r,((Color32)color).a).SkyBall(amount>0);
                return;
            }
            if(mode==31) {
                new DuoArt(mesh,r,((Color32)color).a).CourtBall((int)amount);
                return;
            }
            if(mode==30) {
                new DuoArt(mesh,r,((Color32)color).a,64,64).RivalMark((int)amount);
                return;
            }
            if(mode==29) {
                new DuoArt(mesh,r,((Color32)color).a).SodaCup((int)amount);
                return;
            }
            if(mode==28) {
                new DuoArt(mesh,r,((Color32)color).a).RescueRing((int)amount);
                return;
            }
            if(mode==27) { DrawSurf(mesh,r); return; }
            if(mode==26) {
                new DuoArt(mesh,r,((Color32)color).a).Parade((int)amount);
                return;
            }
            if(mode==25) {
                new DuoArt(mesh,r,((Color32)color).a).LuckyBag((int)amount);
                return;
            }
            if(mode==24) {
                new DuoArt(mesh,r,((Color32)color).a).Clapper((int)amount);
                return;
            }
            if(mode==23) { DrawFootLight(mesh,r); return; }
            if(mode==22) {
                new DuoArt(mesh,r,((Color32)color).a,64,64).TapeRoll((int)amount);
                return;
            }
            if(mode==21) {
                new DuoArt(mesh,r,((Color32)color).a,64,64).ChanceIcon((int)amount);
                return;
            }
            if(mode==20) {
                new DuoArt(mesh,r,((Color32)color).a,64,48).RouteSign((RouteStamp)(int)amount);
                return;
            }
            if(mode==19) {
                new DuoArt(mesh,r,((Color32)color).a,160,56).FloorMark((FloorSignal)(int)amount);
                return;
            }
            if(mode==17) {
                new DuoArt(mesh,r,((Color32)color).a,328,248).StaffPhoto((int)amount);
                return;
            }
            if(mode==18) {
                new DuoArt(mesh,r,((Color32)color).a).StaffPin((int)amount);
                return;
            }
            if(mode==16) {
                new MidwayInk(mesh,default).Foil(foil,foilScale,foilAge);
                return;
            }
            if(mode==14 || mode==15) {
                new MidwayInk(mesh,road).Draw(mode==15);
                return;
            }
            if(mode==13) {
                IssueTicket(mesh);
                return;
            }
            if(mode==12) {
                new DuoArt(mesh,r,((Color32)color).a,DuoArt.PassWidth,DuoArt.PassHeight).Pass(stop,amount);
                return;
            }
            if(mode==11) {
                new PierInk(mesh,default).Poster(amount,color.a);
                return;
            }
            if(mode==10) {
                new PierInk(mesh,lights).Draw();
                return;
            }
            if(mode==9) {
                new DuoArt(mesh,r,((Color32)color).a).Draw((int)amount);
                return;
            }
            if(mode==8) {
                DrawStar(mesh,r);
                return;
            }
            if(mode==7) {
                DrawDust(mesh,r);
                return;
            }
            if(mode==6) {
                DrawRays(mesh,r);
                return;
            }
            if(mode==5) {
                DrawBrush(mesh);
                return;
            }
            if(mode==3 || mode==4) {
                DrawBalloon(mesh,r);
                return;
            }
            if(mode==1) {
                // Keep each small echo ring whole. Only echoes drawn in the
                // flight pass yield to a number, never gauges or actors.
                if(lettering.width>0) return;
                const int segments=48;
                float rx=r.width/2,ry=r.height/2;
                float ix=amount>0 ? Mathf.Max(0,rx-amount) : 0;
                float iy=amount>0 ? Mathf.Max(0,ry-amount) : 0;
                for(int i=0;i<segments;i++) {
                    float angle=2*Mathf.PI*i/segments, x=Mathf.Cos(angle), y=Mathf.Sin(angle);
                    mesh.AddVert(r.center+new Vector2(rx*x,ry*y),color,Vector2.zero);
                    mesh.AddVert(r.center+new Vector2(ix*x,iy*y),color,Vector2.zero);
                    int a=i*2,b=(a+2)%(segments*2);
                    mesh.AddTriangle(a,a+1,b);
                    if(amount>0) mesh.AddTriangle(b,a+1,b+1);
                }
                return;
            }
            if(mode==2) {
                mesh.AddVert(new Vector2(r.xMin,r.yMax),color,Vector2.zero);
                mesh.AddVert(new Vector2(r.xMax,r.yMax),color,Vector2.zero);
                mesh.AddVert(new Vector2(r.center.x,r.yMin),color,Vector2.zero);
                mesh.AddTriangle(0,1,2);
                return;
            }
            float slant=Mathf.Clamp(amount,-r.width*.48f,r.width*.48f);
            float l=Mathf.Max(0,slant),m=Mathf.Max(0,-slant);
            mesh.AddVert(new Vector2(r.xMin+l,r.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-m,r.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-l,r.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin+m,r.yMin),color,Vector2.zero);
            mesh.AddTriangle(0,1,2);
            mesh.AddTriangle(0,2,3);
        }
    }
}
