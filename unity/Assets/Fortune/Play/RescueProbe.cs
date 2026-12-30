#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using R=Sillyeok.NightRescue;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckRescueArt()
        {
            var shapes=new System.Collections.Generic.HashSet<int>();
            var v=default(UIVertex);
            int peak=0,draws=0;
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                foreach(int size in new[]{38,160}) {
                    var draw=new DuoArt(mesh,new Rect(0,0,size,size),255);
                    int total=R.Count+R.Count/4;
                    for(int i=0;i<total;i++) foreach(int pop in new[]{0,50,100}) {
                        mesh.Clear();
                        int id=i<R.Count?i:R.Count+(i-R.Count)*4;
                        draw.RescueRing(id*128+pop);
                        int count=mesh.currentVertCount,key=7;
                        CheckThat(count>200 && count<1500,"rescue patch vertex budget "+count);
                        peak=Mathf.Max(peak,count);
                        for(int j=0;j<count;j++) {
                            mesh.PopulateUIVertex(ref v,j);
                            var p=v.position;
                            if(!(Mathf.Abs(p.x)<=size*.54f && Mathf.Abs(p.y)<=size*.54f))
                                CheckThat(false,"rescue patch outside cell "+id+" "+p);
                            if(size==160 && pop==0) unchecked {
                                key=(key*31+Mathf.RoundToInt(p.x*16))*31+Mathf.RoundToInt(p.y*16);
                                key=key*31+v.color.r*65536+v.color.g*256+v.color.b;
                            }
                        }
                        if(size==160 && pop==0) CheckThat(shapes.Add(key),"indistinguishable outfit "+id);
                        draws++;
                    }
                }
            }
            Debug.Log("FESTIVAL_RESCUE_ART_OK shapes="+shapes.Count+" draws="+draws+" vertices="+peak);
        }

        IEnumerator CheckRescues(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual stepping for rescues");
            CheckRescueArt();
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[R.Weights.Length];
            for(int i=0;i<calls.Length;i++) {
                var pcm=ReadMono(tones[FirstRescueCue+i]);
                float peak=0;
                double mean=0,power=0;
                foreach(float f in pcm) { mean+=f; power+=f*f; peak=Mathf.Max(peak,Mathf.Abs(f)); }
                double rms=System.Math.Sqrt(power/pcm.Length);
                CheckThat(peak>.09f && peak<.95f && rms>.012 && rms<.24 && System.Math.Abs(mean/pcm.Length)<.004 &&
                    pcm[0]==0 && pcm[pcm.Length-1]==0,"rescue whistle "+i+" rms="+rms);
            }
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup4"); yield return end;
            Select("turnFilmRescues"); yield return end;
            CheckThat(rescueList && ReelPages==3 && CurrentReel.Count==24,"three dispatch pages");
            int previews=0,hits=0,receipts=0;
            for(int item=0;item<24;item++) {
                int index=TurnSample.RescueStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    Shot("duck-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"dispatch focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                CheckThat(sample.Rescue && !sample.Bonus && Trip.Rescues && Trip.Valid(game) && Trip.Key==16 &&
                    Trip.RescueLog.Length==0 && !Trip.Scored && R.Id(Trip.Kits[seat])==TurnSample.Uniform(item),
                    "start uniform "+item);
                if(item==0) {
                    Trip.Rescues=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !OpenCall(leg).Seen && !options.Exists(c=>c.Id=="nightCall4"),"old uniform");
                    Select("nightClose"); yield return end;
                    Trip.Rescues=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"rescue sheet key");
                yield return end;
                CheckThat(ReadingNight && nightTab==6 && nightSeat==seat && game.Now==start &&
                    !CallFor(seat).Seen && !options.Exists(c=>c.Id=="nightCall4" && c.Active),"no early rescue receipt");
                if(item==0 || item==13 || item>=22) Shot("duck-plan"+item);
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                dispatchRoll=rescueHeadline=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Responding(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        CheckThat(dispatchRoll==game.Roll && Trip.RescueLog.Length==0 && game.Actor==seat &&
                            game.Latest.From==TurnSample.Caller(item) && game.Latest.Blunder && !game.Healing,"rescue preview "+item);
                        if(item==0 || item>=22) Shot("duck-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.RescueAt(leg);
                    if(!a.Seen || !a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenCall(leg).Seen && BeforeLanding && rescueHeadline!=a.At,"sealed rescue "+item);
                    }
                    if(game.Now==a.At+1 && item>=22) { yield return end; Shot("duck-fly"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(rescueHeadline!=a.At) Shot("duck-hidden"+item);
                    CheckThat(saw && !hit && rescueHeadline==a.At && a.Owner==seat && a.Id==TurnSample.Uniform(item) &&
                        a.Result==TurnSample.Response(item) && a.Left==(a.To<0?Trip.Pack.Life[a.Unit-1]:game.Team) &&
                        a.Delta!=0 && OpenCall(leg).Matches(game.Latest) && Trip.Valid(game),
                        "rescue contact "+item+" screen="+rescueHeadline+" at="+a.At+" stage="+game.Phase);
                    calls[a.Result]++;
                    CheckThat(cueCounts[FirstRescueCue+a.Result]==calls[a.Result],"one whistle "+item);
                    hit=true; hits++;
                    if(item>=16 || item<3) Shot("duck-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.RescueLog.Length==1 && !Trip.Scored,
                    "one call "+item);
                if(item>=16 || item==1) Shot("duck-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(nightSeat==seat && nightTab==6 && CallFor(seat).Seen,"helper by button "+item);
                Select("nightCall4"); yield return end;
                CheckThat(billLeg==leg && nightSeat==seat && CallFor(seat).Result==TurnSample.Response(item),
                    "dispatch opens owner "+item);
                receipts++;
                if(item==0 || item>=21) Shot("duck-read"+item);
                Select("nightClose"); yield return end;
                if(item==22) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.RescueLog.Length==0,"unseen again");
                }
                if(item==23) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.RescueStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Rescue,"rescue wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && rescueList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to rescues "+item);
            }
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==0?16:i==1?2:i==2?4:1) &&
                cueCounts[FirstRescueCue+i]==calls[i],"all calls "+i);
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==24 && hits==24 && receipts==24,"rescues excluded from shifts");
            if(!whole) yield return CheckReadyCrew();
            Debug.Log("FESTIVAL_RESCUES_OK suits=16 weapons=4 previews="+previews+" hits="+hits+
                " receipts="+receipts+" sounds="+calls.Length);
        }

        // The normal practice shortcut must also find a friend's uniform.
        // No selected film, no helper imposed by the scene catalogue.
        IEnumerator CheckReadyCrew()
        {
            var end=new WaitForEndOfFrame();
            selected=0; trialZone=20; nightMode=true; shiftLevel=0;
            Practice(6663900u); yield return end;
            float deadline=Clock+10;
            while(prediction.Battles==0 && Clock<deadline) yield return end;
            CheckThat(sample==null && studyOdds && Trip.IsStreetTrial && Trip.Valid(game) &&
                (Trip.Responders()&2)!=0 && prediction.Battles>0,"preview has a helper");
            Shot("duck-ready");
            int ready=Trip.Responders();
            Select("nightMix"); yield return end;
            CheckThat(nightTab==6 && (ready&(1<<nightSeat))!=0 && CurrentGear==GearPage.Outfit &&
                SheetTitle(6)==R.Title,"inspect a waiting responder, not shoes");
            Shot("duck-ready-seat");
            Select("nightClose"); yield return end;
            CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"F8 from the same prompt");
            yield return end;
            CheckThat(nightTab==6 && (ready&(1<<nightSeat))!=0 && CurrentGear==GearPage.Outfit &&
                SheetTitle(6)==R.Title,"F8 uses the visible responder shortcut");
            Select("nightSeat3"); yield return end;
            Select("nightTab0"); yield return end;
            CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"open own picked seat");
            yield return end;
            CheckThat(nightSeat==3 && nightTab==6,"manual seat kept");
            Select("nightClose"); yield return end;
            Select("skip"); yield return end;
            int guard=1200;
            while(!Trip.Responding(game) && --guard>0) {
                if(game.Picking && !game.Turn.Chosen(me)) local.Stamp(game.Turn.Id,5);
                local.Tick(); displayAt=Clock+100;
            }
            yield return end;
            CheckThat(guard>0 && game.Actor==1 && game.Actor!=me && game.Latest.From==3,"friend is running");
            CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"shortcut during dispatch");
            yield return end;
            CheckThat(nightSeat==1 && nightTab==6 && !OpenCall(Trip.Leg).Seen,"follow helper without spoilers");
            Shot("duck-wait");
            Select("nightClose"); yield return end;
            while(!Trip.RescueAt(Trip.Leg).Seen && --guard>0) { local.Tick(); displayAt=Clock+100; }
            for(int i=0;i<4;i++) local.Tick();
            yield return end;
            CheckThat(guard>0 && ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"shortcut on replay");
            yield return end;
            CheckThat(Replay && nightSeat==1 && nightTab==6 && CallFor(nightSeat).Result==R.Deducted,"helper on replay");
            Select("nightClose"); yield return end;
            Debug.Log("FESTIVAL_RESCUE_ROUTE_OK ready=1 manual=1 follow=1 replay=1");
        }
    }
}
#endif
