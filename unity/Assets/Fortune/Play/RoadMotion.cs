using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    // A lane is public. Contact and the secondary recipient only become
    // visible on the same frame as the number above the first victim.
    internal readonly struct RoadMotion
    {
        public readonly int Zone,Mode;
        public readonly bool Visible,Grounded,Swerved;
        public readonly float Age,Time,Size,Facing,Lean;
        public readonly Vector2 Point,Gate,Aim,Actual,Across;

        internal RoadMotion(int zone,float x,float y,float size,float time=0)
        {
            this=default;
            Visible=true;
            Zone=zone;
            Point=new Vector2(x,y);
            Size=size;
            Facing=1;
            Time=time;
        }

        internal RoadMotion(int zone,int mode,float age,Vector2 aim,Vector2 actual,Vector2 across)
        {
            this=default;
            Zone=zone;
            Mode=mode;
            Visible=true;
            Grounded=age>=0;
            Age=age;
            Time=mode==0?0:age*.05f;
            Aim=aim;
            Actual=actual;
            Across=across;
            Swerved=actual!=aim;
            Facing=aim.x<800?-1:1;
            // A gate on the far edge leaves enough track even when the
            // victim stands right beside a barrier. Its footprint stays put.
            Gate=new Vector2(800-Facing*895,StreetMap.Ground(zone,Facing>0?104:1496,zone%2==0?31:67));
            if(age>=17) return;
            float u=Clamp01(1+age/(NightRoad.Lead+HitBeat.Flight));
            float run=.82f*u+.18f*u*u;
            Vector2 pos=Vector2.Lerp(Gate,aim,run);
            if(mode==2) pos.y+=Sin(run*PI)*(zone%2==0?50:-50);
            if(age>=0) {
                float chase=Swerved?4:0;
                float race=Max(0,age-1-chase);
                Vector2 outPoint=new Vector2(800+Facing*983,Clamp(actual.y-72,421,660));
                pos=Vector2.Lerp(aim,actual,SmoothStep(0,1,age/4));
                if(race>0) pos=Vector2.Lerp(actual,outPoint,race/11);
                if(mode==2) {
                    float hop=Clamp01(age/10);
                    pos.y-=4*hop*(1-hop)*(Swerved?106:55);
                    Lean=-Facing*Sin(hop*PI*2)*16;
                }
            }
            if(mode==0) {
                pos=Vector2.Lerp(Gate,aim,.33f);
                if(age>=0) pos=Vector2.Lerp(Gate,actual,.70f);
            }
            Point=pos;
            Size=(mode==0?age<6?.87f:0:1)*Lerp(.87f,1.23f,InverseLerp(403,717,pos.y));
        }
    }

    public sealed partial class FestivalGame
    {
        Vector2 RoadFeet(int seat,int unit)
        {
            if(seat>=0) {
                var f=game.Players[seat];
                return new Vector2(f.X,f.Y);
            }
            StreetMap.Position(Trip,unit,out int x,out int y);
            return new Vector2(x,y);
        }
        RoadMotion RoadFrame(float tick,float wind)
        {
            if(!Street) return default;
            var p=Trip.Crossing;
            if(!p.Seen) return default;
            float age=(p.Hit?tick-p.At:-wind)-HitBeat.Flight;
            var aim=RoadFeet(p.Aim,p.Unit);
            var actual=age<0?aim:RoadFeet(p.To,p.Unit);
            bool extra=age>=0 && p.HasEffect && p.Across!=-2;
            return new RoadMotion(Trip.Zone,feedback,age,aim,actual,
                extra?RoadFeet(p.Across,p.Unit):default);
        }
    }
}
