using UnityEngine;

namespace Sillyeok
{
    // Input to the scenery pass. The presenter reads the published stub, never
    // a future draw. Waiting time can animate the park without ticking a fight.
    internal readonly struct RideMotion
    {
        public readonly int Zone,Step,Turn,Light,Strength;
        public readonly float Time,Pulse,Progress,Left,Impact,ImpactAge,Wind,Pan,Roll;
        public readonly bool Active,Good,Spinning,Arena,Display;
        // Local secondary motion. A loose item takes a single arc, fixtures
        // overshoot their rest position on the way back. Never preview a roll.
        public readonly float Spring,Loose,Mistake;
        public readonly float DeckY,Pressure,Flash;
        public readonly bool Repair,LastQuarter;
        internal RideMotion(int leg,StuntMotion stunt)
        {
            this=default;
            Zone=leg*5;
            Stunt=stunt;
            Display=true;
        }
        internal RideMotion(RoadMotion road)
        {
            this=default;
            Zone=road.Zone;
            Time=road.Time;
            Road=road;
            Display=true;
        }
        internal readonly RoadMotion Road;
        internal readonly StreetFloor Course;
        public readonly Vector2[] Receivers;
        public readonly int ReceiverCount;
        public readonly Vector2 Contact;
        internal readonly StuntMotion Stunt;
        public int Area => Zone/5;
        public float Floor => 737-133*Roll;
        public RideMotion(Frame s,HitBeat beat,Vector2 point,float clock,float tick,int strength,float tray,Vector2[] targets,int count,StuntMotion stunt=default,RoadMotion road=default,StreetFloor course=null)
        {
            this=default;
            Stunt=stunt;
            Road=road;
            Course=course;
            var t=s.Turn;
            Zone=TurnTable.Zone(s);
            Arena=s.Night==null || s.Night.Boss;
            if(Arena) {
                DeckY=FestivalGame.DeckAnchor(s,tray);
                LastQuarter=beat.Enemy>0 && beat.Enemy*4<=s.MaxEnemy;
                // A fast or late hit briefly holds the recipient. Keep the
                // deck and props on that contact clock, leaving idle motion alone.
                if(strength>0 && beat.Landed && beat.Hit.To<0 && beat.Hit.Delta!=0 && beat.ContactAge<13) {
                    float age=beat.ContactAge/13;
                    Repair=beat.Hit.Delta>0;
                    Flash=strength*.5f*(1-age)*(beat.Heavy?1:.75f);
                    Pressure=Mathf.Sin(age*Mathf.PI*2)*Flash*(Repair?-.7f:1);
                }
            }
            Receivers=targets;
            ReceiverCount=count;
            Step=s.Night==null?s.Stage:s.Night.Round;
            Turn=t.Number;
            Strength=strength;
            Time=(strength>0?clock*(strength==1?.52f:1):0)+Zone*1.37f+Step*.92f;
            float elapsed=Mathf.Max(0,tick-t.At);
            Good=TurnTable.GoodRide(t.Stub);
            Spinning=t.Step==TurnStep.Spinning;
            Active=t.Kind==Surprise.Ride && s.Phase==Phase.Fight &&
                (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting && elapsed<9);
            if(Active) {
                int duration=TurnTable.Duration(t.Stub);
                float timeline=t.Step==TurnStep.Showing?elapsed:duration+elapsed;
                Progress=Mathf.Clamp01(timeline/(duration+9));
                Pulse=strength>0?Mathf.Sin(Progress*Mathf.PI):.75f;
            }
            Light=Active?(Good?0x8bffad:0xff695c):t.Kind==Surprise.Lucky?Board.Sun:
                t.Kind==Surprise.Unlucky?0xff6756:t.Kind==Surprise.Odd?0xe783ff:0xffdd4a;
            Left=(Zone+Step)%2==0?1:-1;
            Wind=strength==0?0:Mathf.Sin(Time*.74f);
            Pan=strength==0?0:Mathf.Sin(Time*.42f)*14f;
            Roll=tray;
            if(point!=Vector2.zero && beat.Landed && beat.ContactAge<11 && beat.Hit.Delta!=0) {
                Contact=point;
                ImpactAge=beat.ContactAge/11;
                Impact=(1-ImpactAge)*(beat.Heavy?1:.61f)*strength*.5f;
                if(!Active && strength>0 && (beat.Heavy || beat.Hit.Blunder)) {
                    float scale=strength*.5f,age=ImpactAge;
                    Spring=scale*Mathf.Sin(age*2.6f*Mathf.PI)*(1-age)*(1-age);
                    Loose=scale*4*age*(1-age);
                    if(beat.Hit.Blunder) Mistake=scale*(1-Mathf.SmoothStep(0,1,(age-.52f)*2.1f));
                }
            }
        }
    }

    public sealed partial class FestivalGame
    {
        float rideTime,ridePrevious;
        readonly Vector2[] rideTargets=new Vector2[6];

        // For direct effects, mark only actors on the affected side. A modifier
        // on our cards belongs to the crew. Hidden waves don't participate.
        int MarkReceivers()
        {
            if(game.Turn.Kind!=Surprise.Ride) return 0;
            bool good=TurnTable.GoodRide(game.Turn.Stub);
            int area=TurnTable.Zone(game)/5;
            bool foe=area==1?good:area==2?!good:false;
            int count=0;
            if(!foe) {
                for(int i=0;i<game.Count;i++) rideTargets[count++]=cast[i].Ground;
            } else if(!Street) rideTargets[count++]=cast[BossSlot].Ground;
            else for(int i=0;i<Trip.Units;i++)
                if((visibleUnits&Trip.Pack.InPlay&(1<<i))!=0) rideTargets[count++]=cast[BossSlot+i].Ground;
            return count;
        }
        float RideTime()
        {
            float now=Clock;
            float dt=now-ridePrevious;
            ridePrevious=now;
            if(dt>=0 && dt<.8f && (network || !menu && !turnGuide && !ReadingNight && !studyOdds)) rideTime+=dt;
            return rideTime;
        }
    }
}
