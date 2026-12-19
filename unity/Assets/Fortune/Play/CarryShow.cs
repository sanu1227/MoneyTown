using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using Bag=Sillyeok.NightCarry;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A travelling trunk with the previous arena's boss as its luggage tag.
        // Only the final flight sees the destination chosen by the engine.
        static void Trunk(Board b,Vector2 p,int zone,float size,float twist,float a=1)
        {
            float w=size/100, x=p.x, y=p.y, angle=twist*Mathf.Deg2Rad;
            int hue=ParcelPaint[zone/5];
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            Vector2 At(float u,float v) => new Vector2(x+w*(c*u+s*v),y+w*(-s*u+c*v));
            void Tile(float u,float v,float length,float height,int color) {
                var mid=At(u,v);
                b.Box(mid.x-w*length/2,mid.y-w*height/2,w*length,w*height,color,0,a,twist);
            }
            Tile(0,-36,48,25,Ink);
            Tile(0,-35,33,13,Milk);
            Tile(0,2,100,75,Ink);
            Tile(0,0,90,61,hue);
            Tile(0,21,89,16,Indigo);
            Tile(0,19,89,11,hue);
            Tile(0,-25,89,5,Milk);
            for(int i=-1;i<=1;i+=2) {
                Tile(i*33,0,10,66,Ink);
                Tile(i*33,-4,5,55,Indigo);
                Tile(i*33,6,15,13,Milk);
                Tile(i*33,6,9,6,Ink);
                Tile(i*34,40,14,9,Ink);
            }
            var tag=At(0,1);
            b.Oval(tag.x,tag.y,51*w,51*w,Ink,0,a);
            b.Oval(tag.x,tag.y,45*w,45*w,Milk,0,a);
            b.Rival(zone*4+3,tag.x,tag.y+20*w,43*w,40*w,false,a,twist);
        }

        Vector2 ParcelPalm(int seat)
        {
            var f=Body(seat);
            return f.Chest+new Vector2((f.Chest.x>800?-1:1)*f.Size*.48f,Mathf.Max(-68,245-f.Chest.y));
        }

        void PassCase(float tick)
        {
            if(feedback==0 || ShowingHistory || !HasCarry || !Trip.InFlight(game)) return;
            float time=tick-Trip.CaseAt-4;
            if(time<0) return;
            Vector2 start=ParcelPalm(Trip.Incoming.Sender),end=ParcelPalm(Trip.CaseBy);
            float t=Mathf.Clamp01(time/15);
            float face=start.x>end.x?-1:1,arc=feedback==1?26:Mathf.Min(132,Mathf.Min(start.y,end.y)-211);
            float hand=Hop(t);
            float trail=Hop((time-13)/8);
            float size=69+13*hand+trail*21;
            var pick=Vector2.Lerp(start,end,t)+new Vector2(0,-arc*hand);
            if(feedback==2) {
                int color=ParcelPaint[Trip.Leg-1];
                for(int i=1;i<=3;i++) {
                    float v=Mathf.Max(0,t-.052f*i);
                    Vector2 behind=Vector2.Lerp(start,end,v)+new Vector2(0,-arc*Hop(v));
                    ui.Oval(behind.x,behind.y,45-i*6,30-i*4,color,0,hand*.43f);
                }
                if(time>14) {
                    float d=52+Smooth((time-14)/7)*89;
                    ui.Oval(end.x,end.y,d,d,color,5,trail);
                    ui.Oval(end.x,end.y,d+8,d+8,Ink,2,trail);
                }
            }
            Trunk(ui,pick,Trip.Origin,size,face*(feedback==2?24*hand-11*trail:0),Smooth(time/2));
        }

        void FlyCase(HitBeat beat,Vector2 target)
        {
            float t=beat.FlightProgress;
            Vector2 a=ParcelPalm(beat.Hit.From);
            float side=a.x>target.x?-1:1;
            var p=Vector2.Lerp(a,target,t)+new Vector2(-11*side*t,-64*Hop(t));
            float fade=beat.Landed?Mathf.Clamp01(1-beat.Age/1.2f):1;
            if(feedback>1) {
                Vector2 middle=(a+p)*.5f+new Vector2(0,-37);
                ui.Stroke(a,middle,p,19,Ink,.64f*fade);
                ui.Stroke(a,middle,p,11,ParcelPaint[Trip.Leg-1],.92f*fade);
            }
            Trunk(ui,p,Trip.Origin,79+24*Hop(t),feedback>1?side*(t*114-12):0,fade);
        }

        bool CarryBanner(HitBeat beat)
        {
            if(!HasCarry || beat.Recap || Trip.Leg==0) return false;
            var n=Trip;
            var h=beat.Hit;
            bool arriving=h!=null && Bag.Is(h.Source-1) && beat.Age<17;
            if(!arriving && (!n.InFlight(game) || Present-n.CaseAt<10)) return false;
            var p=n.Incoming;
            int receiver=arriving?h.From:n.CaseBy;
            bool landed=arriving && beat.Landed;
            string a=EmployeeName(p.Sender)+"   ›   "+EmployeeName(receiver)+"   /   "+Bag.Names[n.Origin];
            string b=landed?Bag.Stamp(n.Origin,p.Face)+"     "+StrikeTarget(h)+"   "+StrikeValue(h):
                Bag.Address[Bag.Aim(n.Kits[p.Sender])]+"   ·   "+Bag.Filling[Bag.Effect(n.Kits[receiver])]+"    /    개봉 중";
            int hue=landed?p.Trouble?Coral:Aqua:ParcelPaint[n.Leg-1];
            ui.Badge(430,92,744,92,Ink,13);
            ui.Badge(444,101,155,72,hue,11);
            ui.Words(landed?Bag.Rates[Bag.Kind(p.Face)]:"인계품",450,100,145,71,25,Ink);
            ui.Words(a,615,96,540,43,22,White,Left);
            ui.Words(b,615,135,540,39,21,hue,Left);
            return true;
        }

        static AudioClip CaseSound(int region)
        {
            var samples=new float[Hz];
            // Two brass clasps, followed by a rising or falling four-note call.
            Pop(samples,0,570,.20f);
            Pop(samples,.066f,821,.18f);
            float root=region==0?523:region==1?440:region==2?370:region==3?294:659;
            for(int i=0;i<4;i++) {
                float k=region==3?Mathf.Pow(.87f,i):Mathf.Pow(1.12f,i);
                float at=.126f+i*.083f;
                Note(samples,at,root*k,i==3?.38f:.125f,.155f,region==2?1:2);
                if(region==1 || region==3) Note(samples,at+.03f,root*k*1.5f,.19f,.075f);
                if(region==4 || region==0) Pop(samples,at+.015f,root*k*.54f,.108f);
            }
            return Clip("인계품 "+region,samples);
        }
    }
}
