#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using F=Sillyeok.NightFizz;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckCupArt()
        {
            var shapes=new System.Collections.Generic.HashSet<int>();
            var v=default(UIVertex);
            int peak=0,draws=0;
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                foreach(int size in new[]{38,160}) {
                    var draw=new DuoArt(mesh,new Rect(0,0,size,size),255);
                    int total=F.Count;
                    for(int i=0;i<total;i++) foreach(int pop in new[]{0,50,100}) {
                        mesh.Clear();
                        int id=i;
                        draw.SodaCup(id*128+pop);
                        int count=mesh.currentVertCount,key=7;
                        CheckThat(count<1500,"drink label vertex budget "+count);
                        int label=0,body=0;
                        bool crown=false,basePlate=false;
                        float scale=size/160f;
                        peak=Mathf.Max(peak,count);
                        for(int j=0;j<count;j++) {
                            mesh.PopulateUIVertex(ref v,j);
                            var p=v.position;
                            float x=p.x/scale,y=-p.y/scale;
                            float d=y-(14-pop*.04f);
                            if(x*x+d*d<29*29) label++;
                            if(Mathf.Abs(x)>=29 && y> -33 && y<56) body++;
                            if(y< -43) crown=true;
                            if(y>52 && Mathf.Abs(x)>22) basePlate=true;
                            if(!(Mathf.Abs(p.x)<=size*.54f && Mathf.Abs(p.y)<=size*.54f))
                                CheckThat(false,"drink label outside cell "+id+" "+p);
                            if(size==160 && pop==0) unchecked {
                                key=(key*31+Mathf.RoundToInt(p.x*16))*31+Mathf.RoundToInt(p.y*16);
                                key=key*31+v.color.r*65536+v.color.g*256+v.color.b;
                            }
                        }
                        CheckThat(label>=10 && body>=8 && crown && basePlate,
                            "cup label, walls, lid and base "+id+" detail="+label+" body="+body);
                        if(size==160 && pop==0) CheckThat(shapes.Add(key),"indistinguishable cup "+id);
                        draws++;
                    }
                }
            }
            Debug.Log("FESTIVAL_CUP_ART_OK shapes="+shapes.Count+" draws="+draws+" vertices="+peak);
        }

        IEnumerator CheckDrinks(bool whole=false)
        {
            var end=new WaitForEndOfFrame();
            CheckThat(PracticeRate==0,"manual stepping for refills");
            CheckCupArt();
            bool muted=silent;
            int saved=feedback,volume=effectsLevel,visits=Notes.Shifts;
            var oldCounts=cueCounts;
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            int[] calls=new int[F.Weights.Length];
            for(int i=0;i<calls.Length;i++) {
                var pcm=ReadMono(tones[FirstCupCue+i]);
                float peak=0;
                double mean=0,power=0;
                foreach(float f in pcm) { mean+=f; power+=f*f; peak=Mathf.Max(peak,Mathf.Abs(f)); }
                double rms=System.Math.Sqrt(power/pcm.Length);
                CheckThat(peak>.09f && peak<.95f && rms>.012 && rms<.24 && System.Math.Abs(mean/pcm.Length)<.004 &&
                    pcm[0]==0 && pcm[pcm.Length-1]==0,"bubble sound "+i+" rms="+rms);
            }
            if(!whole) { Select("turnFilm"); yield return end; }
            Select("turnFilmGroup3"); yield return end;
            Select("turnFilmDrinks"); yield return end;
            CheckThat(drinkList && ReelPages==3 && CurrentReel.Count==24,"three refill pages");
            int previews=0,hits=0,receipts=0;
            for(int item=0;item<24;item++) {
                int index=TurnSample.DrinkStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    Shot("drink-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,"refill focus "+item);
                Select("turnFilmPick"+index); yield return end;
                int seat=sample.Employee,start=game.Now,leg=Trip.Leg;
                CheckThat(sample.Drink && !sample.Rescue && Trip.Drinks && Trip.Valid(game) && Trip.Key==0 &&
                    Trip.FizzLog.Length==0 && !Trip.Scored && F.Id(Trip.Kits[seat])==TurnSample.OrderId(item),
                    "start drink "+item);
                if(item==0) {
                    Trip.Drinks=false;
                    Activate("nightMix"); yield return end;
                    CheckThat(Trip.Valid(game) && !drinkPanel && !OpenDrink(leg).Seen &&
                        !options.Exists(c=>c.Id=="nightDrinkSwitch"),"older cup rules");
                    Select("nightClose"); yield return end;
                    Trip.Drinks=true;
                }
                CheckThat(ReadSheetKeys(k=>k==KeyCode.F8,k=>false),"drink sheet key");
                yield return end;
                CheckThat(ReadingNight && drinkPanel && nightTab==6 && nightSeat==seat && game.Now==start &&
                    !DrinkFor(seat).Seen && !options.Exists(c=>c.Id=="nightCup0" && c.Active),"no early drink");
                if(item==0 || item==10 || item==16 || item>=22) Shot("drink-plan"+item);
                if(item==0) {
                    Select("nightDrinkSwitch"); yield return end;
                    CheckThat(!drinkPanel && nightTab==6 && ReadSheetKeys(k=>k==KeyCode.G,k=>false),"switch to clothes");
                    yield return end;
                    CheckThat(drinkPanel && nightSeat==seat,"back to refills");
                }
                Select("nightClose"); yield return end;
                feedback=item<3?item:2;
                if(game.Picking) Select(TurnButtons[index%4]);
                int guard=900;
                bool saw=false,hit=false;
                fillingAt=pouredAt=-1;
                while(!SampleFinished && --guard>0) {
                    local.Tick(); displayAt=Clock+115;
                    turnJournal.Observe(game);
                    if(!saw && Trip.Pouring(game) && game.TargetAt-game.PhaseTicks==8) {
                        yield return end;
                        CheckThat(fillingAt==game.Latest.At && Trip.FizzLog.Length==0 && game.Actor==seat &&
                            FizzNote.Empty(game.Latest) && !game.Healing,"cup preview "+item);
                        if(item==0 || item>=22) Shot("drink-call"+item);
                        previews++; saw=true;
                    }
                    var a=Trip.DrinkAt(leg);
                    if(!a.Seen || !a.Matches(game.Latest)) continue;
                    if(game.Now==a.At) {
                        yield return end;
                        CheckThat(!OpenDrink(leg).Seen && !DrinkFor(seat).Seen && BeforeLanding &&
                            pouredAt!=a.At && cueCounts[FirstCupCue+a.Result]==calls[a.Result],"sealed drink "+item);
                    }
                    if(game.Now==a.At+1 && item>=22) { yield return end; Shot("drink-fly"+item); }
                    if(game.Now!=a.At+4) continue;
                    yield return end;
                    if(pouredAt!=a.At) Shot("drink-hidden"+item);
                    CheckThat(saw && !hit && pouredAt==a.At && a.Owner==seat && a.Id==TurnSample.OrderId(item) &&
                        a.Result==TurnSample.FlavorRoll(item) && a.Left==(a.To<0?Trip.Pack.Life[a.Unit-1]:game.Team) &&
                        OpenDrink(leg).Matches(game.Latest) && Trip.Valid(game),
                        "drink contact "+item+" screen="+pouredAt+" at="+a.At+" stage="+game.Phase);
                    calls[a.Result]++;
                    yield return end;
                    CheckThat(cueCounts[FirstCupCue+a.Result]==calls[a.Result],"one pop "+item);
                    hit=true; hits++;
                    if(item>=16 || item<3) Shot("drink-hit"+item);
                }
                yield return end;
                CheckThat(guard>0 && hit && Trip.Valid(game) && Trip.FizzLog.Length==1 && !Trip.Scored,"one cup "+item);
                if(item>=16 || item==1) Shot("drink-result"+item);
                Select("nightMix"); yield return end;
                CheckThat(drinkPanel && nightSeat==seat && nightTab==6 && DrinkFor(seat).Seen,"refill from result "+item);
                Select("nightSeat"+(seat+1)%4); yield return end;
                CheckThat(nightSeat!=seat && !DrinkFor(nightSeat).Seen && cupLeg<0,"other seat "+item);
                Select("nightCup0"); yield return end;
                CheckThat(cupLeg==leg && nightSeat==seat && DrinkFor(seat).Result==TurnSample.FlavorRoll(item),
                    "refill opens owner "+item);
                receipts++;
                if(item==0 || item>=20) Shot("drink-read"+item);
                Select("nightClose"); yield return end;
                if(item==22) {
                    Select("turnFilmAgain"); yield return end;
                    CheckThat(sample.Index==index && game.Picking && Trip.FizzLog.Length==0,"unseen again");
                }
                if(item==23) {
                    Select("turnFilmNext"); yield return end;
                    index=TurnSample.DrinkStart;
                    CheckThat(sample.Index==index && game.Picking && district==0 && sample.Drink,"refill wrap");
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && drinkList && options[CurrentReel.Focus(index)].Id=="turnFilmPick"+index,
                    "back to refills "+item);
            }
            for(int i=0;i<calls.Length;i++) CheckThat(calls[i]==(i==0?16:i==1?4:i==2?2:1) &&
                cueCounts[FirstCupCue+i]==calls[i],"all calls "+i);
            Select("turnFilmCups"); yield return end;
            CheckThat(cupList && CurrentReel.Count==64 && ReelPages==8,"cup shelf");
            for(int item=0;item<64;item++) {
                int scene=TurnSample.CupStart+item;
                if(item%8==0) {
                    Select("turnFilmArea"+item/8); yield return end;
                    if(item==8 || item==56) Shot("cups-list"+district);
                }
                CheckThat(options[CurrentReel.Focus(scene)].Id=="turnFilmPick"+scene,"cup focus "+item);
                Select("turnFilmPick"+scene); yield return end;
                CheckThat(sample.Cup && sample.Drink && !sample.Dodge && Trip.Valid(game) &&
                    F.Id(Trip.Kits[sample.Employee])==item && !Trip.Scored,"cup employee "+item);
                Select("turnHop");
                int guard=900;
                while(!SampleFinished && --guard>0) local.Tick();
                yield return end;
                var a=Trip.DrinkAt(0);
                CheckThat(guard>0 && a.Seen && a.Id==item && a.Result==F.Lid && a.Owner==sample.Employee &&
                    Notes.Shifts==visits,"specific recipe "+item);
                if(item==12 || item==14) Shot("cups-act"+item);
                if(item==63) {
                    Select("turnFilmNext"); yield return end;
                    CheckThat(sample.Index==TurnSample.CupStart,"cup wrap");
                    scene=sample.Index;
                }
                Select("turnFilmList"); yield return end;
                CheckThat(page==Page.Cinema && cupList && options[CurrentReel.Focus(scene)].Id=="turnFilmPick"+scene,
                    "return to recipe "+item);
            }
            Debug.Log("FESTIVAL_CUPS_OK exact=64 pages=8 loop=1");
            yield return LeaveScreening(whole);
            feedback=saved; silent=muted; effectsLevel=volume; cueCounts=oldCounts;
            CheckThat(Notes.Shifts==visits && previews==24 && hits==24 && receipts==24,"refills excluded from shifts");
            Debug.Log("FESTIVAL_DRINKS_OK recipes=64 previews="+previews+" hits="+hits+
                " receipts="+receipts+" sounds="+calls.Length);
        }
    }
}
#endif
