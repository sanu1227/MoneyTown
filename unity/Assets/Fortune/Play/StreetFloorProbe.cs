#if FESTIVAL_PROBE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        sealed class FloorAudit
        {
            public readonly HashSet<int> Places=new HashSet<int>();
            public readonly HashSet<StreetGoal> Goals=new HashSet<StreetGoal>();
            public int Drops,Spills,Second,Refills,Hits,Special,High,Restores,Brakes;
            public bool KeyShot;
            public bool Ready => Places.Count==30 && Goals.Count==5 && Drops>0 && Spills>0 &&
                Second>0 && Refills>0 && Restores>0 && Special>0;
        }

        uint TestFloorMesh(StreetFloor board,float tick,float clock,int setting,FloorAudit check)
        {
            using var mesh=new VertexHelper();
            var beat=new HitBeat(game,tick);
            var view=new RideMotion(game,beat,Vector2.zero,clock,tick,setting,Tray(),rideTargets,0,course:board);
            new MidwayInk(mesh,view).StreetSet(board);
            int used=mesh.currentVertCount;
            CheckThat(used>40 && used<12500,"street props "+Trip.Goal+" "+used);
            uint signature=17;
            var v=new UIVertex();
            unchecked {
                for(int i=0;i<used;i++) {
                    mesh.PopulateUIVertex(ref v,i);
                    CheckThat(Mathf.Abs(v.position.x)<823 && v.position.y<165 && v.position.y> -332,"props inside "+Trip.Goal);
                    signature=signature*31+(uint)Mathf.RoundToInt(v.position.x*4);
                    signature=signature*31+(uint)Mathf.RoundToInt(v.position.y*4);
                    signature=signature*31+(uint)v.color.GetHashCode();
                }
            }
            mesh.Clear();
            new MidwayInk(mesh,view).Draw(false);
            check.High=Mathf.Max(check.High,mesh.currentVertCount);
            CheckThat(mesh.currentVertCount<64000,"street batch vertex limit");
            return signature;
        }

        StreetFloor SampleFloor(float tick)
        {
            var beat=new HitBeat(game,tick);
            PlacePack(beat,tick);
            return ReadFloor(beat,tick);
        }
        string InspectFloorStart(FloorAudit check)
        {
            var floor=SampleFloor(game.Now);
            if(!StreetFloor.Supports(Trip.Goal)) {
                CheckThat(floor==null,"special goals keep their own floor");
                check.Special++;
                return null;
            }
            bool capture=check.Goals.Add(Trip.Goal);
            bool fresh=check.Places.Add(Trip.Zone);
            if(!capture && !fresh) return null;
            CheckThat(floor!=null && floor.Count==Trip.Front && floor.Chain==0,"new floor "+Trip.Zone);
            int keys=0;
            for(int i=0;i<floor.Count;i++) {
                var p=floor.Spots[i];
                if(p.Key) keys++;
                CheckThat(!p.Down && p.Hit==0 && p.Enemy==i && p.At.y<590,"only starting enemies");
            }
            CheckThat(keys==(Trip.Goal==StreetGoal.Keys?2:0),"marked cages");
            TestFloorMesh(floor,game.Now,2,2,check);
            feedback=0;
            floor=SampleFloor(game.Now);
            CheckThat(TestFloorMesh(floor,game.Now,2,0,check)==TestFloorMesh(floor,game.Now,76,0,check),
                "quiet floor "+Trip.Zone);
            feedback=2;
            return capture?"floor-"+Trip.Goal:null;
        }

        // Step the real enemy and its lane on both sides of contact. Sample
        // all three effects levels at the same time in the same match.
        void CheckFeedStop(FloorAudit check,float at,int id)
        {
            int saved=feedback,lane=Trip.Pack.Lane[id];
            StreetMap.Position(Trip,id,out int x,out int y);
            for(int level=0;level<=2;level++) {
                feedback=level;
                var air=SampleFloor(at+8).Spots[lane];
                var before=cast[BossSlot+id];
                var touch=SampleFloor(at+9).Spots[lane];
                var foot=cast[BossSlot+id];
                var deck=SampleFloor(at+11);
                var stop=deck.Spots[lane];
                var brake=cast[BossSlot+id];
                float amount=level*.5f;
                CheckThat(air.Enemy==id && touch.Enemy==id && stop.Enemy==id &&
                    air.Brake==0 && touch.Brake==0 && touch.Open==0 && stop.Brake==amount &&
                    stop.Hit==0 && !stop.Splash && !stop.Down,"belt reacts once on this lane");
                CheckThat((level>0?before.Lift>0 && air.Open>0:before.Lift==0 && air.Open==0) &&
                    foot.Lift==0 && foot.Ground.x==x && foot.Ground.y==y && foot.ResponseLean==0 &&
                    brake.Ground.y==y+amount*6 && brake.Lift==0 &&
                    Mathf.Abs(brake.ResponseLean)==9*amount,"feet follow the belt "+level+"/"+id);
                TestFloorMesh(deck,at+11,3,level,check);
                for(int i=1;i<=8;i++) {
                    float tick=at+9+i*.5f;
                    var pad=SampleFloor(tick).Spots[lane];
                    var pose=cast[BossSlot+id];
                    CheckThat(pose.Lift==0 && pose.Ground.x==x && pose.Ground.y==y+pad.Brake*6 &&
                        Mathf.Abs(pose.ResponseLean)==pad.Brake*9,"planted through belt release "+level+"/"+id+"/"+i);
                    if(i==8) CheckThat(pad.Brake==0,"belt release");
                }
                check.Brakes++;
            }
            feedback=saved;
        }

        string InspectFloorHit(FloorAudit check)
        {
            if(!StreetFloor.Supports(Trip.Goal)) return null;
            var p=Trip.Pack;
            var h=game.Latest;
            if(h.To>=0 || h.Delta==0 || h.Cause==Technique.Overtime) return null;
            var c=p.Trail[game.Hits.Count-1];
            float at=h.At+HitBeat.Flight;
            var floor=SampleFloor(at-.125f);
            for(int i=0;i<floor.Count;i++) {
                var spot=floor.Spots[i];
                CheckThat(spot.Hit==0 && floor.Chain==0 && !spot.Splash &&
                    p.Joined[spot.Enemy]!=h.At && (p.Down[spot.Enemy]!=h.At || !spot.Down),"no airborne clue");
            }
            floor=SampleFloor(at+1);
            int splash=0;
            bool main=false,closed=false;
            for(int i=0;i<floor.Count;i++) {
                var spot=floor.Spots[i];
                if(spot.Enemy==c.To) {
                    CheckThat(spot.Hit>0 && spot.Healing==(h.Delta>0),"direct floor contact");
                    main=true;
                }
                if(spot.Splash) splash|=1<<spot.Enemy;
                if(p.Down[spot.Enemy]==h.At) {
                    CheckThat(spot.Down && spot.Drop>0,"confirmed takedown");
                    closed=true;
                }
            }
            CheckThat(main && splash==c.Spill && (floor.Chain>0)==(Trip.Goal==StreetGoal.Burst && c.Spill!=0),
                "hit pads "+Trip.Goal+"/"+c.To+" splash "+splash+"/"+c.Spill);
            string key=null;
            if(check.Hits++==0) key="floor-hit";
            if(h.Delta>0 && check.Restores++==0) key="floor-repair";
            if(closed && check.Drops++==0) key="floor-down";
            if(Trip.Goal==StreetGoal.Keys && (Trip.Marks&1<<c.To)!=0 && closed && !check.KeyShot) {
                key="floor-unlock";
                check.KeyShot=true;
            }
            if(floor.Chain>0 && check.Spills++==0) key="floor-chain";
            if(p.LastEntry==h.At) {
                floor=SampleFloor(at+7);
                if(Trip.Goal==StreetGoal.Waves) {
                    CheckThat(floor.Count==4 && floor.Spots[2].Enemy==2 && floor.Spots[3].Open>0,"new wave on other side");
                    if(check.Second++==0) key="floor-wave";
                } else if(Trip.Goal==StreetGoal.Rush) {
                    int id=System.Array.IndexOf(p.Joined,h.At);
                    var belt=floor.Spots[p.Lane[id]];
                    CheckThat(floor.Count==3 && belt.Enemy==id && belt.Open>0,"new toy uses the free socket");
                    for(int i=id;i<p.Count && p.Joined[i]==h.At;i++) CheckFeedStop(check,at,i);
                    floor=SampleFloor(at+7);
                    if(check.Refills++==0) key="floor-belt";
                }
            }
            if(key!=null) TestFloorMesh(floor,at+2,4,2,check);
            return key;
        }
    }
}
#endif
