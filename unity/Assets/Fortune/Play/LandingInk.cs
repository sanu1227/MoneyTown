using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // One drawing under the cast. The ground mark opens on contact, the
    // loose pieces rise on different arcs and settle before the replay cut.
    internal readonly partial struct DuoArt
    {
        static float LiftOff(float t) => 4*t*(1-t);
        static float Outward(float t) => 1-(1-t)*(1-t);

        void FloorDisk(Vector2 p,float rx,float ry,int tint)
        {
            int first=mesh.currentVertCount;
            for(int i=0;i<circle.Length;i++) {
                Point(p+new Vector2(circle[i].x*rx,circle[i].y*ry),tint);
                if(i>1) mesh.AddTriangle(first,first+i-1,first+i);
            }
        }

        // Two broken halves of an oversized token, with a visible edge
        // below the face and a few bright cuts along the milled rim.
        void BankHalf(float side,float gap,float radius)
        {
            Vector2 p=Vector2.right*(side*gap);
            for(int band=0;band<5;band++) {
                float r=radius-(band==0?0:band==1?5:band==2?7:band==3?15:22);
                int tint=band==0?Ink:band==1?Orange:band==2?Sun:band==3?Orange:Gold;
                int start=mesh.currentVertCount;
                float y=band<2?14:0;
                for(int i=0;i<=12;i++) {
                    Point(p+new Vector2(circle[i].x*r*side,circle[i].y*r*.235f+y),tint);
                    if(i>=2) mesh.AddTriangle(start,start+i-1,start+i);
                }
            }
            // Give the torn edge a chipped profile. The far face sits
            // above a darker lip, as on the little flying tokens.
            Vector2 cut=p-Vector2.up*(radius*.235f);
            for(int i=1;i<=5;i++) {
                Vector2 next=p+new Vector2(i==5?0:side*((i%2==1?11:-6)-i),radius*.235f*(.4f*i-1));
                Vector2 mid=(next+cut)*.5f,edge=(next-cut).normalized;
                Box(mid,edge,(next-cut).magnitude*.53f,4,Ink);
                Box(mid+Vector2.right*side*3,edge,(next-cut).magnitude*.52f,1.3f,Milk);
                cut=next;
            }
            Vector2 seal=p+Vector2.right*(side*radius*.51f);
            FloorDisk(seal,radius*.28f,radius*.114f,Orange);
            FloorDisk(seal,radius*.235f,radius*.083f,Sun);
            for(int i=1;i<9;i++) {
                float x=.11f*i;
                float y=radius*.235f*Mathf.Sqrt(1-x*x);
                Box(p+new Vector2(x*radius*side,y+6),Vector2.right,2.6f,5,Ink);
                Box(p+new Vector2(x*radius*side-4,y+6),Vector2.right,1.5f,4,Sun);
            }
            InkArc(p,Vector2.right,radius-10,radius*.235f-3,side>0?.25f:2.92f,side*.93f,4,Milk,8);
        }

        void SpinningToken(Vector2 p,float size,float yaw)
        {
            float width=.27f+.73f*Mathf.Abs(Mathf.Cos(yaw));
            Vector2 edge=new Vector2(4*Mathf.Sin(yaw),3);
            FloorDisk(p+edge,size*width+3,size+3,Ink);
            FloorDisk(p+edge,size*width,size,Orange);
            FloorDisk(p,size*width+2,size+2,Ink);
            FloorDisk(p,size*width,size,Sun);
            FloorDisk(p,size*width*.78f,size*.78f,Orange);
            if(width>.58f) Emblem(p,size*.68f,Sun);
            else Box(p,Vector2.up,size*.64f,size*.09f,Gold);
            Glint(p-new Vector2(size*width*.71f,size*.67f),size*.47f);
        }

        void CashOut(float t)
        {
            float crack=Outward(Mathf.Min(1,4*t));
            float toss=Outward(t);
            for(int sign=-1;sign<=1;sign+=2) {
                BankHalf(sign,6+76*toss,109+45*crack);
                for(int i=0;i<4;i++) {
                    float flight=Mathf.Clamp01(t*(.89f+i*.084f));
                    float x=sign*(51+12*i+toss*(104+35*i));
                    float y=-28-LiftOff(flight)*(227-i*48)+flight*55;
                    float size=(i==1?27:16+i%3*3)*(.5f+.5f*crack);
                    Vector2 p=new Vector2(x,y);
                    if(flight<.42f) {
                        var u=new Vector2(sign*.22f*(i+1),-.78f+.12f*i).normalized;
                        PaperRay(p-u*106,u,100,13,Orange);
                        PaperRay(p-u*95,u,93,7,Sun);
                    }
                    SpinningToken(p,size,sign*(i*.78f+flight*(6+i))+.26f);
                }
                Glint(new Vector2(sign*(132+162*toss),-48-LiftOff(t)*145),12+17*crack);
            }
        }

        void NeedleSkip(float t)
        {
            float spin=Outward(t);
            float rim=132+119*Outward(Mathf.Min(1,t*2.5f));
            var zero=Vector2.zero;
            FloorDisk(Vector2.up*11,rim+6,rim*.253f+5,Ink);
            FloorDisk(Vector2.up*9,rim,rim*.253f,Grape);
            FloorDisk(zero,rim,rim*.253f,Electric);
            FloorDisk(zero,rim-8,rim*.253f-3,Ink);
            for(int i=0;i<4;i++) {
                float r=rim-16-24*i;
                InkArc(zero,Vector2.right,r,r*.25f,spin*4+i*.27f,2.38f,2.2f,i%2==0?Jam:Electric);
                InkArc(zero,Vector2.right,r,r*.25f,spin*4+i*.27f+3.14f,2.38f,2,Milk);
            }
            FloorDisk(zero,rim*.46f,rim*.108f,Jam);
            FloorDisk(zero,rim*.23f,rim*.055f,Sun);
            // The two channels trade bars when the needle jumps back.
            for(int side=-1;side<=1;side+=2) {
                int ink=side<0?Electric:Jam;
                for(int i=0;i<7;i++) {
                    float x=side*(68+i*22+61*spin);
                    float beat=.5f+.5f*Mathf.Sin(i*1.35f+13*t*side);
                    float envelope=Mathf.Clamp01(1.25f-i*.133f);
                    int levels=1+Mathf.RoundToInt((3+8*beat)*envelope*LiftOff(.19f+t*.81f));
                    for(int k=0;k<levels;k++) {
                        Vector2 cell=new Vector2(x,-26-k*15);
                        Box(cell,Vector2.right,11,8,Ink);
                        Box(cell,Vector2.right,8,5,k==levels-1?Sun:k>6?Milk:ink);
                    }
                }
                Vector2 p=new Vector2(side*(106+154*spin),-79-LiftOff(t)*153);
                Vector2 up=UnitTurn(Vector2.down,side*(.63f-1.19f*spin));
                Vector2 cross=new Vector2(-up.y,up.x);
                for(int i=0;i<=1;i++) {
                    int pen=i==0?Ink:ink;
                    Disk(p,23-i*6,pen,2);
                    Box(p+up*31+cross*15,up,34,10-i*6,pen);
                    Box(p+up*58+cross*32,cross,26-i*6,14-i*6,pen);
                }
                Glint(p-new Vector2(10,10),12);
                var ray=UnitTurn(new Vector2(side,0),side*(-.7f+.37f*spin));
                PaperRay(p+ray*34,ray,50,12,Ink);
                PaperRay(p+ray*38,ray,37,6,Sun);
            }
        }

        void Cotton(Vector2 p,float size)
        {
            // Ink the whole uneven outline first so the lobes share one edge.
            for(int i=0;i<2;i++) {
                int hue=i==0?Ink:Milk;
                float r=i==0?1:.82f;
                Disk(p+new Vector2(-.69f,-.08f)*size,size*.43f*r,hue,2);
                Disk(p+new Vector2(-.27f,-.39f)*size,size*.62f*r,hue,2);
                Disk(p+new Vector2(.37f,-.26f)*size,size*.54f*r,hue,2);
                Disk(p+new Vector2(.73f,.12f)*size,size*.40f*r,hue,2);
                Disk(p+new Vector2(-.19f,.21f)*size,size*.66f*r,hue,2);
                Disk(p+new Vector2(.39f,.33f)*size,size*.45f*r,hue,2);
            }
            InkArc(p+new Vector2(-.26f,-.26f)*size,Vector2.right,size*.43f,size*.46f,-2.98f,2.1f,
                size*.105f,0xffbc84,8);
            InkArc(p+new Vector2(.31f,.22f)*size,Vector2.right,size*.28f,size*.33f,.37f,2.05f,
                size*.12f,0xdba4a1,7);
        }

        void LooseThread(float t)
        {
            float pull=Outward(t);
            float r=144+136*pull;
            // A line of stitching around the landing ruptures at both ends.
            FloorDisk(Vector2.up*10,r+6,r*.20f+6,Ink);
            FloorDisk(Vector2.up*6,r,r*.20f,Orange);
            FloorDisk(Vector2.zero,r-8,r*.20f-7,Raspberry);
            for(int i=0;i<24;i++) {
                var dir=circle[i];
                Vector2 p=new Vector2(dir.x*(r-25),dir.y*(r*.20f-9));
                Box(p,UnitTurn(Vector2.right,-dir.x*dir.y),9,3,Milk);
            }
            for(int side=-1;side<=1;side+=2) {
                float spin=side*(2+7*pull);
                Vector2 link=new Vector2(side*(86+171*pull),-24-LiftOff(t)*216);
                Vector2 prev=new Vector2(59*side,9);
                for(int i=1;i<=14;i++) {
                    float k=i/14f;
                    Vector2 p=Vector2.Lerp(new Vector2(59*side,9),link,k);
                    p.x+=side*Mathf.Sin(k*13+6*t)*36*LiftOff(k);
                    p.y+=Mathf.Cos(k*8)*27*LiftOff(k);
                    var axis=(p-prev).normalized;
                    float length=(p-prev).magnitude;
                    Box((p+prev)*.5f,axis,length*.5f+2,6,Ink);
                    Box((p+prev)*.5f,axis,length*.5f+1,3,Chili);
                    prev=p;
                }
                for(int i=0;i<3;i++) {
                    float u=Mathf.Clamp01(t*(.88f+.21f*i));
                    Vector2 p=new Vector2(side*(104+i*26+pull*(89+i*27)),-9-LiftOff(u)*(165-41*i));
                    Cotton(p,(34+i*7)*(.73f+.27f*LiftOff(u)));
                }
                MaterialPiece(MaterialHit.Felt,link,UnitTurn(Vector2.right,spin),30);
                Glint(link+new Vector2(-19,-22),17);
            }
        }

        void ParkScatter(MaterialHit kind,float t)
        {
            float outwards=Outward(t);
            int color=RivalImpact.Light[(int)kind],baseInk=RivalImpact.Paint[(int)kind];
            for(int side=-1;side<=1;side+=2) {
                InkArc(Vector2.zero,Vector2.right,165+145*outwards,28+55*outwards,side<0?1.4f:-1.74f,2.88f,14,Ink);
                InkArc(Vector2.zero,Vector2.right,165+145*outwards,28+55*outwards,side<0?1.4f:-1.74f,2.88f,9,color);
                for(int i=0;i<3;i++) {
                    float age=Mathf.Clamp01(t*(.93f+.07f*i));
                    Vector2 p=new Vector2(side*(137+23*i+outwards*(85+26*i)),-25-(221-i*77)*LiftOff(age));
                    Vector2 ray=new Vector2(side*(.32f+.33f*i),-.82f+i*.29f).normalized;
                    if(age<.53f) {
                        float length=115*(1-age*1.8f);
                        PaperRay(p-ray*length,ray,length,15,baseInk);
                        PaperRay(p-ray*length,ray,length,6,color);
                    }
                    MaterialPiece(kind,p,UnitTurn(ray,-side*t*3),32-4*i);
                }
            }
        }

        // A short rubber skid leaves a broken tread behind the planted foot.
        // The far side carries the dust. A vertical blow splits it in two.
        public void SkidArt(float axis,int tint,bool sparks,float t)
        {
            float travel=Outward(t),lift=LiftOff(t);
            for(int sign=-1;sign<=1;sign+=2) {
                float side=sign;
                float load=.74f+.26f*axis*side;
                float span=(sparks?98:65)*load;
                var root=new Vector2(side*(22+24*load),5);
                var u=new Vector2(side,-.09f);
                float width=(sparks?9:6)*load*(1-.5f*t);
                float reach=span*(.65f+.35f*travel);
                PaperRay(root,u,reach,width+3,Ink);
                PaperRay(root+u*4,u,reach-8,width,sparks?tint:Milk);
                if(sparks && load>.6f) {
                    for(int j=1;j<4;j++) {
                        var at=root+u*(.12f*j*reach);
                        Box(at,new Vector2(.52f*side,-.85f),width*(1-.08f*j),1.8f,Ink);
                    }
                }

                var dust=root+u*(span*(.29f+.76f*travel));
                float radius=(sparks?17:12)*load*(.72f+.5f*lift);
                dust.y-=radius*(.42f+1.15f*lift);
                for(int layer=0;layer<2;layer++) {
                    float edge=layer==0?2.8f:0;
                    int pen=layer==0?Ink:Milk;
                    Disk(dust,radius+edge,pen,2);
                    Disk(dust+new Vector2(-side*.88f,.46f)*radius,.7f*radius+edge,pen,2);
                    Disk(dust+new Vector2(side*.9f,.22f)*radius,.57f*radius+edge,pen,2);
                }
                if(!sparks || load<.6f) continue;
                InkArc(dust,Vector2.right,radius*.66f,radius*.7f,3.1f,1.9f,2.1f,Orange,6);
                for(int j=0;j<2;j++) {
                    float phase=Mathf.Min(1,t*(1+.32f*j));
                    float jump=LiftOff(phase);
                    if(jump<.025f) continue;
                    var chip=root+new Vector2(side*(36+(112-47*j)*phase)*load,
                        -8-(43+26*j)*load*jump);
                    var ray=new Vector2(side,(-.89f-.6f*j)*(1-2*phase)).normalized;
                    float length=(j==0?30:22)*jump;
                    PaperRay(chip-ray*length,ray,length+7,6,Ink);
                    PaperRay(chip-ray*(length-3),ray,length+1,3.4f,j==0?Sun:White);
                }
            }
        }

        internal const int CrewFloor=3+(int)MaterialHit.Count;

        // Fragments belong to the person who hit the floor. Keep this mesh
        // behind every face, on the same plane as the first footprint.
        void CrewPiece(int hero,Vector2 p,Vector2 u,float r,int piece)
        {
            var v=new Vector2(-u.y,u.x);
            switch(hero) {
                case 0: // The spring and star cap from the strength tester.
                    if(piece==0) {
                        Disk(p,r,Ink);
                        Disk(p,r*.84f,Ruby);
                        Emblem(p,r*.8f,Ink);
                        Emblem(p,r*.61f,Sun);
                        Glint(p-.58f*r*(u+v),r*.33f);
                    } else {
                        for(int j=-1;j<=1;j++) {
                            var q=p+j*.57f*r*u;
                            Box(q,v,.77f*r,.25f*r,Ink);
                            Box(q,v,.63f*r,.12f*r,j==0?Ruby:Gold);
                            if(j<1) Box(q+u*.28f*r,v*.84f-u*.54f,.55f*r,.1f*r,Ink);
                        }
                    }
                    break;
                case 1: // One note and two brass jingles.
                    if(piece==0) {
                        for(int layer=0;layer<2;layer++) {
                            int ink=layer==0?Ink:Sky;
                            float edge=layer==0?4:0;
                            Disk(p+v*r*.42f,r*.48f+edge,ink);
                            Box(p+u*r*.37f-v*r*.22f,v,.78f*r+edge,.11f*r+edge,ink);
                            Box(p+u*r*.69f-v*r*.82f,u*.96f+v*.28f,.41f*r+edge,.16f*r+edge,ink);
                        }
                        Glint(p+v*r*.34f,8);
                    } else {
                        Disk(p,r,Ink);
                        Disk(p,.82f*r,Gold);
                        Box(p,u,.84f*r,3,Ink);
                        Glint(p-v*.41f*r,.4f*r);
                    }
                    break;
                case 2: // Air-popped kernels and strips of the carton.
                    if(piece==0) {
                        Box(p,u,.81f*r,.68f*r,Ink);
                        Box(p,u,.68f*r,.56f*r,Ruby);
                        for(int j=-1;j<=1;j+=2) Box(p+u*j*.35f*r,v,.56f*r,.16f*r,Milk);
                        Kernel(p-v*.72f*r,.72f*r);
                    } else Kernel(p,r);
                    break;
                default: // A chequered pennant and two bumper wheels.
                    if(piece==0) {
                        Box(p-u*r*.75f,v,r*1.15f,5,Ink);
                        Box(p-u*r*.75f,v,r*1.05f,2,Milk);
                        Box(p-v*r*.43f,u,r*.91f,r*.68f,Ink);
                        for(int j=0;j<3;j++) for(int k=0;k<2;k++)
                            Box(p+u*((j-1)*.52f*r)+v*((k-.5f)*.52f-.43f)*r,u,
                                .265f*r,.265f*r,(j+k)%2==0?Milk:Grape);
                    } else {
                        Disk(p,r,Ink);
                        Disk(p,.72f*r,Colors[3]);
                        Disk(p,.43f*r,Ink);
                        Box(p,u,.35f*r,2,Milk);
                    }
                    break;
            }
        }

        void CrewScatter(int hero,float t)
        {
            float swell=Outward(t);
            for(int side=-1;side<=1;side+=2) {
                float start=side<0?1.47f:-1.67f;
                float rx=85+141*swell,ry=17+28*swell;
                InkArc(Vector2.zero,Vector2.right,rx,ry,start,2.98f,13,Ink);
                InkArc(Vector2.zero,Vector2.right,rx,ry,start,2.98f,8,Colors[hero]);
                // The damage value follows the shoulder. Send one prop
                // high over it and skip the small piece along the floor.
                for(int i=1;i>=0;i--) {
                    float age=Mathf.Min(1,t*(1+i*.22f+(side>0?.04f:0)));
                    float lift=LiftOff(age);
                    float rise=(i==0?157:45)+(side>0?9:0);
                    float run=side*(i==0?102:191);
                    var p=new Vector2(side*(i==0?87:153)+age*run,-8-lift*rise);
                    if(age>0 && age<.47f) {
                        var velocity=new Vector2(run,-4*(1-2*age)*rise).normalized;
                        float length=53*lift;
                        PaperRay(p-velocity*length,velocity,length,7,Ink);
                        PaperRay(p-velocity*length,velocity,length,4,Colors[hero]);
                    }
                    var axis=UnitTurn(Vector2.right,side*(age*(1.7f+3*i)-.33f));
                    CrewPiece(hero,p,axis,(i==0?34:20)*(.58f+.42f*lift),i);
                }
            }
        }

        public void LandingArt(int style,float t)
        {
            if(style>=CrewFloor) { CrewScatter(style-CrewFloor,t); return; }
            switch(style) {
                case 0: CashOut(t); break;
                case 1: NeedleSkip(t); break;
                case 2: LooseThread(t); break;
                default: ParkScatter((MaterialHit)(style-3),t); break;
            }
        }
    }
}
