using UnityEngine;

namespace Sillyeok
{
    // Prop and rider share the exact pose set by StageCast. No independent
    // clock: a pause, reconnect or dropped render frame keeps the seat aligned.
    internal readonly struct StuntMotion
    {
        internal readonly Vector2 Feet;
        internal readonly float Face,Size,Time,Scale,Arc,Ground;
        internal readonly int Choice,Accent;
        internal StuntMotion(Vector2 ground,float lift,float size,float direction,float t,
            float show,float jump,int variant,int tint)
        {
            Feet=ground-Vector2.up*lift; Ground=ground.y;
            Size=size; Face=direction; Time=t; Scale=show; Arc=jump; Choice=variant; Accent=tint;
        }
    }

    public sealed partial class FestivalGame
    {
        // Score a landing lane against fixed feet, not animated silhouettes.
        // Bouncing neighbours must not flip the chosen side mid-flight.
        float BoardingLane(int seat,float facing)
        {
            var n=Trip;
            var rider=game.Players[seat];
            float y=rider.Y-(n.Leg==0?104:n.Leg==1?73:45);
            float origin=rider.X+facing*(n.Leg==0?-19:n.Leg==1?82:n.Leg==3?26:0);
            float room=n.Leg==5?237:n.Leg==0?166:195;
            float best=float.MaxValue,result=origin;
            for(int step=0;step<=30;step++) {
                float x=Mathf.Clamp(origin+((step+1)/2)*((step&1)==0?20:-20)*facing,136,1464);
                float cost=Mathf.Abs(x-origin);
                for(int i=0;i<game.Count+n.Units;i++) {
                    int px,py;
                    if(i<game.Count) {
                        if(i==seat) continue;
                        px=game.Players[i].X; py=game.Players[i].Y;
                    } else {
                        int id=i-game.Count;
                        if((n.Pack.InPlay&(1<<id))==0) continue;
                        StreetMap.Position(n,id,out px,out py);
                    }
                    float side=room-Mathf.Abs(px-x);
                    if(side>0) cost+=side*4*Mathf.Clamp01((171-Mathf.Abs(py-y))/85);
                }
                if(cost<best) { best=cost; result=x; }
            }
            return result-origin;
        }

        StuntMotion RideEmployee(float wind)
        {
            var n=Trip;
            if(!Street || n==null || !n.Mounted(game) || wind>NightStunt.Windup) return default;
            float p=Mathf.Clamp01(1-wind/NightStunt.Windup);
            if(feedback==0) p=.53f;
            // The preceding hit gets six frames of its own before boarding.
            float pop=Smooth((p-.14f)/.16f)*(1-Smooth((p-.86f)/.14f));
            if(pop<=0) return default;
            int seat=n.StuntBy;
            ref var f=ref cast[seat];
            float dir=game.Players[seat].X<800?1:-1;
            float load=Smooth((p-.24f)/.23f),release=Smooth((p-.72f)/.26f);
            float flight=load*(1-release);
            float bounce=Hop((p-.66f)/.32f);
            float phase=p*Mathf.PI;
            float drift=0,lift=0,rot=0;
            switch(n.Leg) {
                case 0:
                    lift=flight*107;
                    drift=flight*(29*Mathf.Sin(phase*4.5f)-22);
                    rot=flight*18*Mathf.Cos(phase*4.5f);
                    break;
                case 1:
                    drift=flight*(66-117*Mathf.Cos(phase*2)*.46f);
                    lift=flight*(66+26*Mathf.Sin(phase*5));
                    rot=flight*16*Mathf.Cos(phase*5);
                    break;
                case 2:
                    drift=pop*(-64+134*Smooth((p-.28f)/.52f));
                    lift=flight*40+28*bounce;
                    rot=-12*flight+42*bounce;
                    break;
                case 3:
                    lift=flight*(47+11*Mathf.Sin(phase*8));
                    rot=flight*14*Mathf.Sin(phase*5);
                    drift=flight*26;
                    break;
                case 4:
                    lift=28*flight+105*bounce;
                    drift=flight*-14+bounce*72;
                    rot=30*flight-72*bounce;
                    break;
                default:
                    drift=pop*(-73+142*Smooth((p-.21f)/.62f));
                    lift=flight*(42+8*Mathf.Abs(Mathf.Sin(phase*11)))+43*bounce;
                    rot=-13*flight+20*bounce;
                    break;
            }
            float amount=feedback==2?1:feedback==1?.56f:.48f;
            float room=BoardingLane(seat,dir)*Smooth((p-.14f)/.27f)*(1-Smooth((p-.72f)/.25f));
            f.Ground.x=Mathf.Clamp(f.Ground.x+drift*dir*amount+room,96+38*pop,1504-38*pop);
            f.Lift=Mathf.Max(f.Lift,Mathf.Min(lift*amount,Mathf.Max(0,f.Ground.y-206-f.Size*.88f)));
            f.Tilt+=rot*dir*amount;
            if(pop>.55f) {
                f.Left=dir<0;
                if(flight>.22f) f.Pose=(n.StuntId%4)==1?3:1;
                if(release>.25f && p<.92f) f.Pose=2;
                f.Step=0;
                strokes[seat]=-1;
            }
            return new StuntMotion(f.Ground,f.Lift,f.Size,dir,p,pop,flight,n.StuntId%4,Board.Colors[game.Players[seat].Hero]);
        }
    }
}
