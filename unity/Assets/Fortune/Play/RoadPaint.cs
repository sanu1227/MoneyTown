using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        void RoadPaint(RoadMotion r)
        {
            At(0,0);
            bool calm=r.Mode==0;
            float age=r.Age;
            float pulse=calm?.7f:.5f+.5f*Sin(age*.52f);
            // The bollards remain after crossing. Nothing opaque on a player
            // label, and no moving direction cue after the contact is over.
            for(int i=0;i<2;i++) {
                float x=i==0?34:1566;
                float y=StreetMap.Ground(r.Zone,(int)x,r.Zone%2==0?31:67);
                bool launch=(i==0)==(r.Facing>0);
                At(x,y,.92f,0,i==0?1:-1);
                E(0,0,35,9,K,.34f);
                Tile(0,-9,41,10,4,Slate);
                Tile(0,-30,22,46,4,Cream);
                for(int j=0;j<2;j++) {
                    float h=-31+15*j;
                    Q(-11,h-3,11,h-13,11,h-5,-11,h+5,Cherry);
                }
                Tile(0,-51,32,8,4,Navy);
                int lamp=age>=0?Teal:launch?Gold:Cherry;
                Ball(0,-64,12,lamp,age>=0?Blue:Cherry);
                if(launch && age<0) Glow(0,-64,34,37,lamp,.38f+.37f*pulse);
            }
            if(age>=17) return;
            At(0,0);
            var a=r.Gate;
            var b=r.Aim;
            float side=r.Facing;
            float opacity=1-SmoothStep(0,1,(age-1)/10);
            // A broken pair of tire marks and a chevron marquee. The pink
            // dashed arc below belongs only to an actual change of address.
            for(int i=0;i<17;i++) {
                float t=i/17f;
                var v=Vector2.Lerp(a,b,t);
                var u=Vector2.Lerp(a,b,t+.059f);
                if(r.Mode==2) { v.y+=Sin(t*PI)*(Zone%2==0?50:-50); u.y+=Sin((t+.059f)*PI)*(Zone%2==0?50:-50); }
                L(v.x,v.y,u.x,u.y,48,K,opacity*.28f);
                for(int j=-1;j<=1;j+=2) {
                    float y=j*21;
                    L(v.x,v.y+y,u.x,u.y+y,6,K,opacity*.59f);
                    L(v.x,v.y+y,(v.x+u.x)/2,(v.y+u.y)/2+y,4,Cream,.79f*opacity);
                }
                if(i%2!=1 || i>=16) continue;
                float p=(calm?.64f:.55f+.42f*Sin(age*.45f-i*1.1f))*opacity;
                for(int j=-1;j<=1;j+=2) {
                    L(v.x-8*side,v.y+j*12,v.x+6*side,v.y,10,K,p);
                    L(v.x-8*side,v.y+j*12,v.x+6*side,v.y,6,Gold,p);
                }
            }
            if(r.Swerved) {
                RoadDetour(b,r.Actual,Cherry,opacity);
                L(b.x-31,b.y-17,b.x+31,b.y+17,10,K,opacity);
                L(b.x+31,b.y-17,b.x-31,b.y+17,10,K,opacity);
                L(b.x-31,b.y-17,b.x+31,b.y+17,6,Cherry,opacity);
                L(b.x+31,b.y-17,b.x-31,b.y+17,6,Cherry,opacity);
            }
            if(r.Across!=Vector2.zero) {
                float tail=1-SmoothStep(0,1,(age-9)/8);
                RoadDetour(r.Actual,r.Across,Sky,tail);
                RingRoad(r.Across,Sky,tail,age,calm);
            }
            RingRoad(r.Actual,r.Grounded?Cherry:Gold,1-SmoothStep(0,1,(age-6)/7),age,calm);
            if(!r.Grounded) {
                float ox=b.x+(b.x<800?1:-1)*94;
                float oy=b.y-84-(calm?0:pulse*9);
                At(ox,oy,1,side*9);
                T(0,-36,33,23,-33,23,K);
                T(0,-26,24,18,-24,18,Gold);
                Panel(0,-4,7,18,3,K); Dot(0,11,3.8f,K);
                At(0,0);
            }
            if(r.Size>0) RoadVehicle(r);
        }

        void RoadDetour(Vector2 from,Vector2 to,int color,float strength)
        {
            if(strength<=0) return;
            int n=Max(5,CeilToInt(Vector2.Distance(from,to)/45));
            for(int i=0;i<n;i++) {
                float f=i/(float)n,t=(i+.65f)/n;
                var a=Vector2.Lerp(from,to,f);
                var b=Vector2.Lerp(from,to,t);
                a.y-=78*Sin(f*PI);
                b.y-=78*Sin(t*PI);
                L(a.x,a.y,b.x,b.y,10,K,.67f*strength);
                L(a.x,a.y,b.x,b.y,5,color,strength);
            }
        }
        void RingRoad(Vector2 p,int color,float strength,float age,bool calm)
        {
            float size=calm?1:1+.09f*Cos(age*.57f);
            E(p.x,p.y,85*size,28*size,color,.17f*strength);
            for(int i=0;i<8;i++) {
                float t=i*Tau/8+(calm?0:age*.062f);
                Arc(p.x,p.y,92*size,32*size,t,t+.64f,9,K,.91f*strength);
                Arc(p.x,p.y,90*size,30*size,t,t+.64f,5,color,strength);
            }
        }
    }
}
