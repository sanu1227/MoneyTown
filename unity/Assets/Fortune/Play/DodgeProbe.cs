#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using D=Sillyeok.NightDodge;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckArcArt(bool shoe)
        {
            var shapes=new System.Collections.Generic.HashSet<int>();
            var vertex=default(UIVertex);
            int peak=0,count=0;
            string kind=shoe?"KICK":"COURT";
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                foreach(int size in new[]{38,90,160,225}) {
                    var pen=new DuoArt(mesh,new Rect(0,0,size,size),255);
                    for(int id=0;id<(shoe?NightKick.Count:D.Count);id++) {
                        mesh.Clear();
                        if(shoe) pen.KickBoot(id);
                        else pen.CourtBall(id);
                        int verts=mesh.currentVertCount,key=47;
                        peak=Mathf.Max(peak,verts);
                        CheckThat(verts>=90 && verts<1200 && mesh.currentIndexCount%3==0,kind+" mesh "+id+" vertices="+verts);
                        for(int j=0;j<verts;j++) {
                            mesh.PopulateUIVertex(ref vertex,j);
                            var v=vertex.position;
                            if(!(Mathf.Abs(v.x)<size*.54f && Mathf.Abs(v.y)<size*.54f))
                                CheckThat(false,kind+" art outside "+id+" "+v);
                            if(size==160) unchecked {
                                key=(key*31+Mathf.RoundToInt(v.x*16))*31+Mathf.RoundToInt(v.y*16);
                                key=key*31+vertex.color.r*65536+vertex.color.g*256+vertex.color.b;
                            }
                        }
                        if(size==160) CheckThat(shapes.Add(key),kind+" distinct variants "+id);
                        count++;
                    }
                }
            }
            Debug.Log("FESTIVAL_"+kind+"_ART_OK shapes="+shapes.Count+" draws="+count+" vertices="+peak);
        }

        void CheckArcSounds(string name,int first,int count)
        {
            for(int i=0;i<count;i++) {
                var pcm=ReadMono(tones[first+i]);
                float peak=0;
                double mean=0,power=0;
                foreach(float f in pcm) { mean+=f; power+=f*f; peak=Mathf.Max(peak,Mathf.Abs(f)); }
                double rms=System.Math.Sqrt(power/pcm.Length);
                CheckThat(peak>.09f && peak<.95f && rms>.012 && rms<.24 && System.Math.Abs(mean/pcm.Length)<.004 &&
                    pcm[0]==0 && pcm[pcm.Length-1]==0,name+" sound "+i+" peak="+peak+" rms="+rms);
            }
        }

        IEnumerator CheckDodges(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual stepping for dodges");
            CheckArcArt(false);
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[D.Loose.Length];
            CheckArcSounds("dodge",FirstCourtCue,calls.Length);
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup4"); yield return end;
            Select("turnFilmDodges"); yield return end;
            CheckThat(dodgeList && ReelPages==9 && CurrentReel.Count==72,"nine court pages");
            int previews=0,hits=0,receipts=0;
            for(int item=0;item<72;item++) {
                int index=TurnSample.DodgeStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    Shot("court-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"dodge focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                int pitcher=TurnSample.Thrower(item);
                CheckThat(sample.Dodge && !sample.Drink && !sample.Charm && Trip.HasBall && Trip.Valid(game) && !Trip.Boss &&
                    Trip.DodgeLog.Length==0 && !Trip.Scored &&
                    D.Id(Trip.Kits[pitcher],Trip.Kits[seat])==TurnSample.CourtId(item),"start catch "+item);
                if(item==0) {
                    Trip.Dodges=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !dodgePanel && !OpenDodgeNote(leg).Seen &&
                        !options.Exists(c=>c.Id=="nightCourt"),"older dodge rules");
                    Select("nightClose"); yield return end;
                    Trip.Dodges=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"dodge key");
                yield return end;
                CheckThat(ReadingNight && dodgePanel && !drinkPanel && nightTab==6 && nightSeat==seat &&
                    game.Now==start && !OpenDodgeNote(leg).Seen && courtLeg==-1,"no early dodge "+item);
                Select("nightPitcher"+pitcher); yield return end;
                CheckThat(CurrentPitcher==pitcher && !OpenDodgeNote(leg).Seen && game.Now==start,"pitcher preview "+item);
                if(item==0 || item==6 || item>=70) Shot("court-plan"+item);
                if(item==0) {
                    CheckThat(ReadSheetKeys(k=>k==KeyCode.RightBracket,k=>false),"pitcher key"); yield return end;
                    CheckThat(CurrentPitcher!=pitcher && CurrentPitcher!=nightSeat,"skip oneself");
                    Select("nightCourt"); yield return end;
                    CheckThat(!dodgePanel && !drinkPanel && !charmPanel && nightTab==6,"court to clothes");
                    Select("nightDrinkSwitch"); yield return end;
                    CheckThat(drinkPanel && !dodgePanel && ReadSheetKeys(k=>k==KeyCode.Q,k=>false),"cup to keyring");
                    yield return end;
                    CheckThat(charmPanel && !drinkPanel && !dodgePanel,"keyring in staff zone");
                    CheckThat(ReadSheetKeys(k=>k==KeyCode.Z,k=>false),"back to court");
                    yield return end;
                    CheckThat(dodgePanel && !charmPanel && !drinkPanel && nightSeat==seat,"court restored");
                }
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                catchSeen=throwSeen=planetSeen=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Returning(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        if(catchSeen!=game.Latest.At) Shot("court-missed"+item);
                        CheckThat(catchSeen==game.Latest.At && Trip.DodgeLog.Length==0 && game.Actor==seat &&
                            DodgeNote.Catch(game.Latest) && game.Latest.From==pitcher && !game.Healing,"catch preview "+item);
                        if(item==0 || item>=68) Shot("court-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.DodgeAt(leg);
                    if(!a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenDodgeNote(leg).Seen && BeforeLanding && DamageLabel(game.Latest)==D.Title &&
                            throwSeen!=a.At && cueCounts[FirstCourtCue+a.Result]==calls[a.Result],"sealed dodge "+item);
                    }
                    if(game.Now==a.At+1 && (item==10 || item==71)) { yield return end; Shot("court-fly"+item); }
                    if(game.Now==a.At+2 && item>=70) { yield return end; Shot("court-giant"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(throwSeen!=a.At) Shot("court-hidden"+item);
                    CheckThat(saw && !hit && throwSeen==a.At && a.Owner==seat && a.Pitcher==pitcher && a.Id==TurnSample.CourtId(item) &&
                        a.Result==TurnSample.CourtFace(item) && a.Left==(a.To<0?Trip.Pack.Life[a.Unit-1]:game.Team) &&
                        OpenDodgeNote(leg).Matches(game.Latest) && DamageLabel(game.Latest)==DodgeName(a) && Trip.Valid(game),
                        "catch contact "+item+" screen="+throwSeen+" at="+a.At+" phase="+game.Phase);
                    CheckThat((planetSeen==a.At)==(a.Result>=D.Moon),"planet at contact "+item);
                    if(a.Result>=D.Moon) {
                        CheckThat(skyBounds.width>=118 && !skyBounds.Overlaps(numberRect),"clear space for planet "+item);
                        for(int i=0;i<game.Count;i++) CheckThat(!skyBounds.Overlaps(GaugeBody(i)),"planet covers employee "+i);
                        for(int i=0;i<Trip.Units;i++) if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f)
                            CheckThat(!skyBounds.Overlaps(GaugeBody(BossSlot+i)),"planet covers unit "+i);
                    }
                    calls[a.Result]++;
                    yield return end;
                    CheckThat(cueCounts[FirstCourtCue+a.Result]==calls[a.Result],"one bounce "+item);
                    hit=true; hits++;
                    if(item>=64 || item<3) Shot("court-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.DodgeLog.Length==1 && !Trip.Scored,"one catch "+item);
                if(item>=64 || item==3) Shot("court-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(dodgePanel && nightSeat==seat && nightTab==6 && OpenDodgeNote(leg).Seen,"from result "+item);
                Select("nightSeat"+(seat+1)%4); yield return end;
                CheckThat(nightSeat!=seat && dodgePanel,"other dodge "+item);
                Select("nightCatch"+leg); yield return end;
                CheckThat(courtLeg==leg && CurrentPitcher==pitcher && nightSeat==seat &&
                    OpenDodgeNote(leg).Result==TurnSample.CourtFace(item),"receipt jumps to pair "+item);
                receipts++;
                if(item==0 || item==23 || item>=68) Shot("court-read"+item);
                Select("nightClose"); yield return end;
                if(item==70) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.DodgeLog.Length==0,"unseen again");
                }
                if(item==71) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.DodgeStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Dodge,"dodge wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && dodgeList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to catchs "+item);
            }
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==0?64:i==1?4:1) &&
                cueCounts[FirstCourtCue+i]==calls[i],"all bounces "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==72 && hits==72 && receipts==72,"dodges excluded from shifts");
            Debug.Log("FESTIVAL_DODGE_OK balls=16 jerseys=4 previews="+previews+" hits="+hits+
                " receipts="+receipts+" sounds="+calls.Length);
        }
    }
}
#endif
