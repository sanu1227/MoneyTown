using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    // One physical socket per occupied lane, never one per future enemy.
    // Read only the cast masks for this frame. A room snapshot can already
    // contain a replacement or splash damage when the strike is still flying.
    internal sealed class StreetFloor
    {
        internal struct Socket
        {
            public Vector2 At;
            public int Enemy;
            public bool Down, Key, Healing, Splash;
            public float Size, Hit, Drop, Open, Slide, Brake;
        }
        public readonly Socket[] Spots=new Socket[4];
        public const float TravelWidth=13;
        public static float Phase(float tick,int enemy) => tick*.145f+enemy*1.9f;
        public int Count;
        public StreetGoal Goal;
        public float Chain, Travel;
        public int From;
        public static bool Supports(StreetGoal goal) => goal==StreetGoal.Sweep || goal==StreetGoal.Waves ||
            goal==StreetGoal.Keys || goal==StreetGoal.Rush || goal==StreetGoal.Burst;
    }

    public sealed partial class FestivalGame
    {
        readonly StreetFloor floorSet=new StreetFloor();

        StreetFloor ReadFloor(HitBeat beat,float tick)
        {
            if(!Street || !StreetFloor.Supports(Trip.Goal)) return null;
            var view=floorSet;
            var n=Trip;
            var pack=n.Pack;
            float tray=Tray();
            view.Goal=n.Goal;
            view.Count=n.Front;
            view.Chain=view.Travel=0;
            view.From=-1;
            var hit=beat.Landed?pack.Trail[beat.Index]:new StreetContact { To=-1 };
            float power=feedback*.5f;
            bool touching=beat.Landed && beat.ContactAge<12 && hit.To>=0 && beat.Hit.Delta!=0;
            if(touching && hit.Spill!=0 && n.Goal==StreetGoal.Burst) {
                view.Chain=power*(1-beat.ContactAge/12);
                view.Travel=Clamp01(beat.ContactAge/10);
                view.From=hit.To;
            }
            for(int id=0;id<pack.Count;id++) {
                int flag=1<<id;
                bool down=(clearedUnits&flag)!=0;
                // A vacancy counts until the newcomer is actually shown. Two
                // waves have separate footprints. Rush reuses the old slot.
                if(id>=n.Front && (pack.Lane[id]<0 || !down && (visibleUnits&flag)==0)) continue;
                int index=n.Refill?pack.Lane[id]:id;
                view.Count=Max(view.Count,index+1);
                StreetMap.Position(n,id,out int x,out int y);
                bool splash=(hit.Spill&flag)!=0;
                float born=pack.Joined[id]==0?100:tick-pack.Joined[id]-HitBeat.Flight;
                float fallen=down?FallAge(beat,pack.Down[id],tick):0;
                bool belt=n.Goal==StreetGoal.Rush && id>=n.Front;
                view.Spots[index]=new StreetFloor.Socket {
                    At=new Vector2(x,TurnFight?LaneDepth(y,tray):y),
                    Enemy=id,
                    Slide=feedback==0?0:Sin(StreetFloor.Phase(tick,id)*.79f)*StreetFloor.TravelWidth,
                    Down=down,Key=(n.Marks&flag)!=0,
                    Size=Lerp(.86f,1.14f,InverseLerp(399,710,y))*(1-.105f*tray),
                    Healing=touching && power>0 && hit.To==id && beat.Hit.Delta>0,
                    Splash=touching && power>0 && splash,
                    Hit=touching && (splash || hit.To==id)?power*(1-beat.ContactAge/12):0,
                    Drop=down?(feedback==0?1:Smooth(fallen/7)):0,
                    Open=power*Hop(belt?(born-FeedStart)/FeedRun:born/12),
                    Brake=belt && !down?power*BeltBrake(born):0
                };
            }
            return view;
        }
    }
}
