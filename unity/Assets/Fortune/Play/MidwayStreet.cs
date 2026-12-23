using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        internal void StreetSet(StreetFloor floor)
        {
            if(floor==null) return;
            At(0,0);
            if(floor.Goal==StreetGoal.Burst) FirecrackerWires(floor);
            for(int i=0;i<floor.Count;i++) {
                var p=floor.Spots[i];
                float spark=p.Hit,fall=p.Drop;
                float r=p.Size;
                int edge=p.Down?DeckGrey:p.Healing?0x71ffd0:p.Hit>0?White:
                    scene.Area==0?Gold:scene.Area==1?Sky:scene.Area==2?Peach:
                    scene.Area==3?0xc899ff:scene.Area==4?Pink:Green;
                At(p.At.x,p.At.y,r,0,p.At.x<800?-1:1);
                if(p.Down && fall>=1) {
                    E(0,4,82,20,K,.17f);
                    if(floor.Goal==StreetGoal.Keys && p.Key) OpenClasp();
                    else if(floor.Goal==StreetGoal.Rush) {
                        Panel(0,5,146,17,8,K,.55f);
                        L(-62,6,60,6,2,Slate,.46f);
                    } else if(floor.Goal==StreetGoal.Burst) {
                        E(0,1,51,16,Brown,.31f);
                        for(int j=0;j<3;j++) Box(j*34-42,j%2==0?10:-7,11,6,Cherry,.74f);
                    }
                    continue;
                }
                E(4,7,97,22,K,.19f);
                float roll=1-.66f*fall;
                float lift=-10*p.Open+7*spark+7*fall+6*p.Brake;
                At(p.At.x,p.At.y+lift,r*roll,0,p.At.x<800?-1:1);
                switch(floor.Goal) {
                    case StreetGoal.Sweep: TargetTrack(edge,p); break;
                    case StreetGoal.Keys: KeyCage(edge,p); break;
                    case StreetGoal.Waves: LaunchSpring(edge,p); break;
                    case StreetGoal.Rush: FeedRollers(edge,p); break;
                    case StreetGoal.Burst: PowderKeg(edge,p); break;
                }
                if(spark>0) {
                    float size=129-40*spark;
                    int hue=p.Healing?0x6fffc4:floor.Goal==StreetGoal.Burst?Peach:Gold;
                    Glow(0,0,138,45,hue,spark*.71f);
                    Arc(0,0,size,size*.32f,0,Tau,4,hue,spark);
                    for(int side=-1;side<=1;side+=2)
                        Spark(side*(98+16*spark),-21+14*spark,17*spark,White,spark);
                }
                if(floor.Goal==StreetGoal.Keys && p.Key && p.Down) {
                    // Keep the broken chain behind the actors and their hit
                    // numbers. The two ends leave the collapsing socket.
                    At(p.At.x,p.At.y,r,0,p.At.x<800?-1:1);
                    CageLinks(fall);
                }
            }
            At(0,0);
        }

        // Pop-up targets move on two short grooves in the gallery floor.
        void TargetTrack(int edge,StreetFloor.Socket p)
        {
            Panel(0,2,211,14,7,K,.88f);
            Box(0,2,201,5,DeckGrey);
            for(int side=-1;side<=1;side+=2) {
                Tile(side*96,0,15,20,4,Brown);
                Box(side*96,-6,14,4,Peach);
                Dot(side*96,2,3,Gold);
            }
            float x=p.Slide/p.Size;
            E(x,6,76,19,K);
            E(x,6,72,16,Brick);
            E(x,-1,76,18,K);
            E(x,-1,72,15,Cream);
            E(x,-1,59,12,Cherry);
            E(x,-1,40,8,White);
            E(x,-1,28,5,edge);
            for(int i=-1;i<=1;i++) L(x+i*38-6,16,x+i*38+5,16,3,Gold);
        }

        // The new wave steps off a compressed launcher on the opposite bank.
        void LaunchSpring(int edge,StreetFloor.Socket p)
        {
            float lift=p.Open*13-p.Hit*6;
            Panel(0,7+lift,169,27,11,K);
            Panel(0,7+lift,160,20,8,DeckBlue);
            for(int k=-1;k<=1;k+=2) {
                for(int j=0;j<3;j++) {
                    float y=4+j*(4+lift*.24f);
                    L(k*59-14,y+3,k*59+14,y-1,6,K);
                    L(k*59-14,y+3,k*59+14,y-1,3,Gold);
                }
            }
            Q(-80,-11,78,-11,91,8,-92,8,K);
            Q(-77,-8,75,-8,84,4,-85,4,Blue);
            Q(-48,-8,46,-8,52,4,-53,4,DeckBlue);
            int shift=scene.Strength==0?1:(int)(Time*5)%3;
            for(int b=0;b<3;b++) {
                float x=-52+51*b;
                int light=shift==b?Cream:edge;
                L(x+11,-7,x-5,-2,4,light);
                L(x-5,-2,x+11,3,4,light);
            }
            for(int j=0;j<2;j++) Bulb(86+8*j,-7-j*12,5,edge,j==p.Enemy/2);
        }

        void OpenClasp()
        {
            Panel(0,3,118,23,11,K,.52f);
            L(-45,2,-29,9,5,Cream);
            L(-29,9,-7,-5,5,Cream);
            Arc(29,-3,13,14,PI,2.1f*PI,6,K);
            Arc(29,-3,12,13,PI,2.1f*PI,3,Gold);
            Tile(38,5,26,14,3,Gold,2);
            Dot(38,4,3,K);
        }

        void KeyCage(int edge,StreetFloor.Socket p)
        {
            E(0,4,77,17,K,.85f);
            E(0,1,75,15,DeckGrey);
            E(0,0,69,12,Navy);
            for(int j=-3;j<=3;j++) L(j*17-4,-7,j*17+2,7,4,Steel,.82f);
            if(!p.Key) return;
            Arc(0,1,84,20,0,Tau,5,Gold);
            if(!p.Down) CageLinks(0);
            for(int d=-1;d<=1;d+=2) {
                Tile(d*84,0,17,23,4,Gold);
                Dot(d*84,0,4,K);
            }
            Bulb(84,-15,6,edge,true);
        }

        void CageLinks(float fall)
        {
            float strength=scene.Strength==2?1:.32f;
            float alpha=Clamp01((1-fall)*3);
            float bounce=4*fall*(1-fall)*strength;
            for(int d=-1;d<=1;d+=2) {
                for(int j=0;j<3;j++) {
                    float x=d*(47+12*j+fall*(29+8*j)*strength);
                    float y=11-2*j-bounce*(17+18*j);
                    float rx=11-4*bounce,ry=7+3*bounce;
                    E(x,y,rx,ry,K,alpha);
                    E(x,y,rx-2,ry-2,Gold,alpha);
                    E(x,y,4-2*bounce,2+2*bounce,Brown,alpha);
                }
                if(bounce>.1f && scene.Strength==2) Spark(d*(83+18*fall),-13-16*bounce,13*bounce,White,alpha);
            }
        }

        // Only the current lane moves. It accepts another enemy once the
        // departing one has let go of the belt.
        void FeedRollers(int edge,StreetFloor.Socket p)
        {
            Panel(0,5,188,31,12,K);
            Panel(0,5,181,25,10,DeckGrey);
            for(int j=-3;j<=3;j++) {
                float x=j*26,turn=Time*3+j*1.4f+5*p.Open;
                Dot(x,7,9,K);
                Dot(x,7,6,Steel);
                Dot(x+3*Cos(turn),7+3*Sin(turn),2,Navy);
            }
            Q(-74,-17,74,-17,93,1,-93,1,K);
            Q(-72,-14,72,-14,84,-2,-84,-2,DeckBlue);
            float travel=Repeat(Time*25+39*p.Open,25);
            for(int j=-2;j<=2;j++) {
                float x=j*25-travel+12;
                Q(x,-14,x+7,-14,x-2,-3,x-11,-3,edge,.78f);
            }
            // The two end stops close on the axle. Keep the motion under
            // the toy, clear of the previous target's number and portrait.
            for(int d=-1;d<=1;d+=2) {
                float push=p.Brake;
                float x=d*(90-17*push),y=-4-12*push;
                if(push>0) {
                    L(d*91,4,x,y,13,K);
                    L(d*91,4,x,y,6,Steel);
                    for(int k=0;k<2;k++) {
                        float a=d*(99+k*15-12*push);
                        L(a,-28,a-d*9,-17,5,Gold,push);
                        L(a-d*9,-17,a,-6,5,Gold,push);
                    }
                }
                Tile(x,y,14,22,5,Peach);
            }
            if(p.Open>0) for(int k=0;k<2;k++) Spark(-92-17*k,-16*p.Open-k*9,16*p.Open,White);
        }

        void FirecrackerWires(StreetFloor f)
        {
            int last=-1;
            for(int j=0;j<f.Count;j++) {
                var b=f.Spots[j];
                float shine=f.Chain;
                // Bridge past the spent sockets. A previous casualty must
                // never light up as a new victim of this splash.
                if(b.Down && !(shine>0 && (b.Splash || j==f.From))) continue;
                if(last<0) { last=j; continue; }
                var start=f.Spots[last].At; var end=b.At;
                last=j;
                var corner=new Vector2(start.x*.44f+end.x*.56f,start.y);
                FuseLine(start,corner,shine);
                FuseLine(corner,end,shine);
                if(shine>0) {
                    float travel=j>f.From?f.Travel:1-f.Travel;
                    var ember=travel<.56f?Vector2.Lerp(start,corner,travel/.56f):
                        Vector2.Lerp(corner,end,(travel-.56f)/.44f);
                    Glow(ember.x,ember.y,42,20,Gold,shine);
                    Spark(ember.x,ember.y,15*shine,White);
                }
            }
        }

        void FuseLine(Vector2 a,Vector2 b,float shine)
        {
            L(a.x,a.y,b.x,b.y,10,K,.55f+.32f*shine);
            L(a.x,a.y,b.x,b.y,5,shine>0?Gold:Peach,.76f);
            L(a.x,a.y-1,b.x,b.y-1,2,Cream,.48f);
        }

        void PowderKeg(int edge,StreetFloor.Socket p)
        {
            E(0,3,76,21,K);
            E(0,3,73,18,Brown);
            E(0,-4,76,17,K);
            E(0,-4,71,14,p.Splash?Gold:Cherry);
            E(0,-4,57,10,Brick);
            Arc(0,-4,67,13,.13f,PI-.13f,3,Cream);
            for(int d=-1;d<=1;d+=2) {
                Tile(d*68,-6,17,25,4,Cherry);
                Box(d*68,-12,16,5,Gold);
                Box(d*68,1,16,5,Gold);
                L(d*68,-19,d*74,-27,5,K);
                L(d*68,-19,d*74,-27,2,Peach);
                Spark(d*75,-28,6+2*Sin(Time*6+d),edge);
            }
        }
    }
}
