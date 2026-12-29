using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int lastHorn=-1,lastCase=-1,lastBoarding=-1,lastBoot=-1,lastSwing=-1,lastCall=-1,lastFall=-1;
        int armedSkid=-1,lastSpring=-1,returnedContact=-1;

        void SyncReturnContact()
        {
            returnedContact=RoomContact.AlreadyLanded(game);
            if(returnedContact<0) return;
            // The replay's odd stamp and the next live strike are independent.
            lastShot=lastBreak=2*returnedContact;
            armedSkid=-1;
        }

        static float PanAt(float x) => Mathf.Clamp((x-800)/1350f,-.48f,.48f);
        float StagePan(int seat) => PanAt(Body(seat).Chest.x);
        void SwingSound(int style,int verb=5,float pan=0) => Tone(Rush+style,.47f,verb==7?1.24f:verb==8?.79f:1f,pan);
        static int GestureIndex(int hero,int verb) => verb==5?Rush+hero:FirstGestureCue+4*(verb-6)+hero;
        // The pose starts 4.5 ticks before release. Use the extra room at
        // 1.5x / 2x and shorten the breath if a report arrived mid-gesture.
        const float AirTicks=3.9f;
        static float AirLead(float speed) => Mathf.Min(4.5f,AirTicks*speed-HitBeat.Flight);
        static float AirPitch(float ticks) => Mathf.Clamp(3.6f/ticks,1,1.5f);
        static float AirPitch(float wind,float speed) =>
            AirPitch((HitBeat.Flight+Mathf.Max(0,wind))/speed);
        float ReplayLength => screenView==null ? Frame.ReplayTicks-HitBeat.LiveFinish :
            Watching ? Show.Duration : FilmLength*Frame.Rate;
        static bool TicketGesture(int actor,int order,int verb) =>
            actor>=0 && order==0 && verb>=5 && verb<=8;

        // The snap replaces the second weapon layer. Only the two
        // one-in-ten-thousand results have a tail longer than a beat.
        static AudioClip ClapperCue(int outcome)
        {
            bool rare=outcome>=NightTandem.Payday;
            var pcm=new float[rare?Hz/2:Hz/4];
            Note(pcm,0,1520,.034f,.5f,3);
            Note(pcm,.003f,690,.072f,.34f,1);
            Note(pcm,.009f,2023,.046f,.27f,3);
            switch(outcome) {
                case NightTandem.Script:
                    Note(pcm,.049f,928,.117f,.21f);
                    break;
                case NightTandem.Reverse:
                    Note(pcm,.037f,702,.113f,.24f);
                    Note(pcm,.095f,398,.142f,.25f);
                    break;
                case NightTandem.Twice:
                    Note(pcm,.076f,1780,.038f,.43f,3);
                    Note(pcm,.079f,820,.108f,.31f,1);
                    break;
                case NightTandem.Swap:
                    Note(pcm,.038f,494,.125f,.26f,2);
                    Note(pcm,.11f,740,.127f,.23f,2);
                    break;
                case NightTandem.Payday:
                    Note(pcm,.043f,988,.19f,.19f,2);
                    Note(pcm,.112f,1175,.23f,.23f,2);
                    Note(pcm,.182f,1480,.29f,.26f,2);
                    Note(pcm,.182f,740,.28f,.17f);
                    break;
                case NightTandem.Prop:
                    Note(pcm,.047f,118,.35f,.47f,1);
                    Note(pcm,.067f,178,.21f,.19f,3);
                    Note(pcm,.195f,79,.27f,.18f,1);
                    break;
            }
            return Clip("슬레이트 "+NightTandem.Outcomes[outcome],pcm);
        }

        // A till latch, followed by a short scan. Only the two exceptional
        // receipts add a third note so the usual impact still comes through.
        static AudioClip BagCue(int result)
        {
            var pcm=new float[result>=NightBonus.Sellout?Hz/2:Hz*3/10];
            Note(pcm,0,310,.045f,.32f,1);
            Note(pcm,.003f,2120,.026f,.28f,3);
            Note(pcm,.042f,1320,.079f,.25f);
            float high=result==NightBonus.Sellout?1760:result==NightBonus.Refund?880:
                result==NightBonus.Exchange?988:result==NightBonus.Wholesale?1568:1320;
            if(result!=NightBonus.Plain) Note(pcm,.122f,high,.147f,.21f,2);
            if(result>=NightBonus.Sellout) {
                Note(pcm,.213f,high*.5f,.234f,.28f);
                Note(pcm,.269f,result==NightBonus.Refund?329.6f:1318.5f,.218f,.20f,2);
            }
            return Clip("사은품 "+(result==NightBonus.Exchange?"교환":NightBonus.Outcomes[result]),pcm);
        }

        // Short two-note whistle on contact. Only the two extreme results
        // continue into a high or low glissando after the impact sound.
        static AudioClip RescueCue(int result)
        {
            bool good=result==NightRescue.Approved;
            bool rare=result>=NightRescue.Approved;
            var pcm=new float[rare?Hz/2:Hz*3/10];
            Note(pcm,0,380,.058f,.25f,1);
            Note(pcm,.007f,1175,.085f,.28f,2);
            float pitch=result==NightRescue.Again?660:result==NightRescue.Weapon?1760:
                result==NightRescue.Deducted?523:1568;
            Note(pcm,.087f,pitch,.13f,.31f);
            if(rare) for(int i=0;i<4;i++)
                Note(pcm,.18f+i*.052f,good?880+220*i:660-155*i,.102f,.22f,2);
            return Clip("출동 "+NightRescue.Results[result],pcm);
        }

        // Compressing air inside a cup makes each bubble rise in pitch.
        // Two small pops for the ordinary refill. The last note is carried
        // by glass, ice, a rising spray or the bass of a broken pipe.
        static AudioClip PourCue(int result)
        {
            bool rare=result>=NightFizz.Fountain,broken=result==NightFizz.Rupture;
            var pcm=new float[rare?Hz*3/5:Hz*3/10];
            for(int i=0;i<(rare?5:2);i++) {
                int start=i*Hz*67/1000;
                float pitch=broken?375-60*i:result==NightFizz.Ice?920+390*i:460+i*201;
                int length=Hz/13;
                for(int j=0;j<length;j++) {
                    float t=(float)j/length,phase=pitch*(1+.44f*t)*j/Hz;
                    float envelope=Mathf.Min(t*18,1)*(1-t)*(1-t);
                    pcm[start+j]+=.46f*envelope*Mathf.Sin(6.283185f*phase);
                }
            }
            if(result==NightFizz.Lid) Note(pcm,.108f,1174.7f,.15f,.25f,2);
            if(result==NightFizz.Ice) Note(pcm,.134f,2310,.102f,.24f,2);
            if(rare) {
                Note(pcm,.15f,broken?116.5f:1174.7f,.28f,.24f,1);
                Note(pcm,.30f,broken?73.4f:1760,.25f,.23f);
            }
            return Clip("리필 "+NightFizz.Names[result],pcm);
        }

        void ExchangeSound(HitBeat beat,float wind)
        {
            if((menu && !network) || (Watching && !Show.Started)) return;
            var h=beat.Hit;
            // Deduplicate by event, not by object identity. Online frames are freshly deserialized.
            if(!Replay && !ShowingHistory && Street && Trip.Approaching && lastHorn!=game.Roll &&
                wind<=NightRoad.Lead-2 && wind>=NightRoad.Lead-10) {
                lastHorn=game.Roll;
                var p=Trip.Crossing;
                float side=RoadFeet(p.Aim,p.Unit).x<800?1:-1;
                Tone(FirstRoadCue+(int)StreetMap.Floor(Trip.Zone),.65f,.96f+.02f*(Trip.Zone%5),side*.41f);
            }
            if(!Replay && HasCarry && Trip.InFlight(game) && lastCase!=game.Roll && Present-Trip.CaseAt>=7) {
                lastCase=game.Roll;
                Tone(FirstCaseCue+Trip.Leg-1,.77f,1,StagePan(Trip.CaseBy));
            }
            if(!Replay && HasMix && Trip.Mixing(game) && lastBoot!=game.Roll &&
                wind<=NightMix.Windup-5 && wind>=NightMix.Windup-11) {
                lastBoot=game.Roll;
                int shoe=NightMix.Shoe(NightMix.Code(Trip.Kits[Trip.MixBy]));
                Tone(FirstBootCue+shoe,.78f,1,StagePan(Trip.MixBy));
            }
            if(!Replay && Street && Trip.Mounted(game) && lastBoarding!=game.Roll &&
                wind<=NightStunt.Windup-4 && wind>=NightStunt.Windup-11) {
                lastBoarding=game.Roll;
                Tone(FirstRideCue+Trip.Leg,.81f,1,StagePan(Trip.StuntBy));
            }
            if(lastSpring!=game.Roll && feedback==2 && !ShowingHistory && WindingSpring &&
                game.Cause==Technique.Basic && visibleTurn.Preparing &&
                (!Street || !Trip.Mounted(game) && !Trip.Approaching)) {
                float rate=network?DisplayRate:TurnPace.Rate(game,sample==null?soloSpeed:0);
                float coilPitch=SpringPitch(wind,rate);
                if(coilPitch>0) {
                    lastSpring=game.Roll;
                    Tone(SpringCue,.56f,coilPitch,PanAt(WindingUp(game.Actor).Ground.x));
                }
            }
            if(!Replay && game.Spotlight && lastCall!=game.Roll && wind>=12 &&
                (game.Cause!=Technique.Overtime || new TurnLimit(game,beat).Drawing) &&
                wind<=Technique.Windup(game.Cause,true)-8) {
                lastCall=game.Roll;
                switch(game.Cause) {
                    case Technique.Overtime:
                        if(game.Turn!=null && !BlackTicket.Ends(game.Turn.Stub)) Tone(CoinCall,.71f,.86f);
                        break;
                    case Technique.Coin: Tone(CoinCall); break;
                    case Technique.Drum: Tone(DrumCall); break;
                    case Technique.Bite: Tone(TigerCall); break;
                    case Technique.Duet:
                        int id=DuoId(game.Actor,game.Partner);
                        if(id>=0) Tone(DuetCall+id,1,1,(StagePan(game.Actor)+StagePan(game.Partner))*.5f);
                        break;
                }
            }
            bool gesture=game.Turn!=null && TicketGesture(game.Actor,game.Streak,game.Verb);
            float speed=gesture?(network?DisplayRate:TurnPace.Rate(game,sample==null?soloSpeed:0)):1;
            bool upcoming=!Replay && wind<=AirLead(speed) && game.Cause!=Technique.Overtime;
            float remaining=beat.Recap && !beat.Landed?beat.UntilRecapHit(game.Hits.Count,ReplayLength):0;
            if(upcoming || remaining>0 && remaining<=AirTicks && h.Cause!=Technique.Overtime) {
                int actor=upcoming?game.Actor:h.From;
                int id=upcoming?(game.Roll*8+game.Streak)*2:(h.Root*8+h.Order)*2+1;
                if(lastSwing!=id) {
                    lastSwing=id;
                    if((upcoming?game.Cause:h.Cause)==Technique.Payback)
                        Tone(BrakeCue,.66f,1,StagePan(actor));
                    else if((upcoming || !OnNight || !IsFareOrScratch(h)) &&
                        (actor!=me || !IsSwing(localVerb) || Clock-lastInput>.25f)) {
                        int style=SwingStyle(actor,beat,upcoming);
                        int verb=upcoming?game.Verb:h.Verb;
                        bool useTicket=upcoming?gesture:TicketGesture(actor,h.Order,verb);
                        if(useTicket) {
                            float breathPitch=upcoming?AirPitch(wind,speed):AirPitch(remaining);
                            // When a long chain leaves less than 120 ms, keep
                            // the impact in front of the remaining air.
                            float gain=upcoming?.47f:.47f*Mathf.Min(1,remaining/2.4f);
                            Tone(GestureIndex(style,verb),gain,breathPitch,StagePan(actor));
                        } else SwingSound(style,verb,StagePan(actor));
                    }
                }
            }
            if(!beat.Landed) return;
            int stamp=h.At*2+(beat.Recap?1:0);
            if(beat.Thrown && beat.FloorAge>=0 && lastFall!=stamp) {
                lastFall=stamp;
                if(beat.FloorAge<2 && (film==null || pausedAt<0)) {
                    if(h.To>=0) Tone(FirstShoe+game.Players[h.To].Hero,.71f,1,StagePan(h.To));
                    else Tone(FirstRivalFloor+LandingStyle(beat),.71f,
                        (beat.Recap?.91f:1)*(OnNight?1:1.06f-game.Stage*.05f),StagePan(h.To));
                }
            }
            BreakSound(beat,stamp);
            if(lastShot==stamp) {
                if(armedSkid==stamp && beat.Braking) {
                    armedSkid=-1;
                    if(!upcoming && !ShowingHistory && (film==null || pausedAt<0) &&
                        beat.Motion-beat.Footfall<1.45f && feedback>0)
                        Tone(SkidCue,.32f,beat.Recap?.92f:1,StagePan(h.To));
                }
                return;
            }
            lastShot=stamp;
            armedSkid=-1;
            // A known flight and its first visible landing share a cue.
            // Old hits received on return still stay silent.
            if(beat.Age>5 && !beat.LateContact) return;
            // Only a heavy blow the listener actually heard can arm a squeak.
            if(beat.Heavy && h.To>=0 && !beat.Finisher && !beat.QuickReturn &&
                feedback>0 && !silent && effectsLevel>0 && !ShowingHistory && (film==null || pausedAt<0))
                armedSkid=stamp;
            float pan=StagePan(h.To);
            if(OnNight && NightTune.Is(h.Source-1)) {
                int result=Trip.TuneAt(Trip.Leg).Result;
                Tone(FirstTuneCue+result,result>=NightTune.Warranty?.68f:.52f,1,pan);
            }
            if(Street && NightKick.Is(h.Source-1)) {
                int result=Trip.KickAt(Trip.Leg).Result;
                Tone(FirstKickCue+result,result>=NightKick.Orbit?.69f:.51f,1,pan);
            }
            if(Street && NightDodge.Is(h.Source-1)) {
                int result=Trip.DodgeAt(Trip.Leg).Result;
                Tone(FirstCourtCue+result,result>=NightDodge.Moon?.71f:.54f,1,pan);
            }
            if(OnNight && NightCharm.Is(h.Source-1)) {
                int result=Trip.CharmAt(Trip.Leg).Result;
                Tone(FirstCharmCue+result,result>=NightCharm.Giant?.67f:.49f,1,pan);
            }
            if(Street && NightFizz.Is(h.Source-1)) {
                int result=Trip.DrinkAt(Trip.Leg).Result;
                Tone(FirstCupCue+result,result>=NightFizz.Fountain?.72f:.55f,1,pan);
            }
            if(Street && NightRescue.Is(h.Source-1)) {
                int call=Trip.RescueAt(Trip.Leg).Result;
                Tone(FirstRescueCue+call,call>=NightRescue.Approved?.71f:.53f,1,pan);
            }
            if(OnNight && NightBonus.Is(h.Source-1)) {
                int coupon=Trip.BonusAt(Trip.Leg).Result;
                Tone(FirstBagCue+coupon,coupon>=NightBonus.Sellout?.72f:.53f,1,pan);
            }
            if(HasPair(h)) {
                int outcome=Trip.TandemAt(Trip.Leg).Result;
                Tone(FirstClapCue+outcome,outcome>=NightTandem.Payday?.78f:.57f,1,pan);
            }
            if(Street && Trip.OnDuty && Trip.Band.Matches(h))
                Tone(FirstBandCue+BandSound(game.Turn.Level,Trip.Band.Face),.82f,1,pan);
            if(ClauseHit(h))
                Tone(FirstStampCue+game.Turn.Stub-ClauseTicket.First,Mathf.Abs(h.Raw)>=30?.89f:.61f,
                    h.From<0?.94f:1+.031f*h.From,pan);
            if(BroadcastHit(h)) {
                int index=game.Turn.Stub-SignalTicket.First;
                float gain=h.From==game.Turn.Star?.83f:.51f;
                Tone(FirstSignalCue+index,gain,1+Mathf.Min(.18f,Mathf.Abs(h.Delta)*.003f),pan);
            }
            if(Street && h.To<0 && beat.Damaging) {
                var contact=Trip.Pack.Trail[beat.Index];
                int extra=NightCatalog.Bits(contact.Spill);
                if(extra>0 && extra<=3 && !beat.Finisher && FallenUnit(beat)<0 && h.Cause!=Technique.Pouch)
                    Tone(FirstStubCue+extra-1,.49f,1,pan);
            }
            if(h.Cause==Technique.Pouch) Tone(CapsuleCue,.8f,beat.Damaging?.86f:1.08f,pan);
            if(h.Cause==Technique.Payback) Tone(Smack+5,.52f,beat.Damaging?1.14f:1.28f,pan);
            if(h.Delta==0) {
                Tone(FirstNeutralCue+NeutralIndex(ContactSignal(h)),.68f,1,pan);
                return;
            }
            if(h.Delta>0) {
                int cue=h.To<0?WrongMedicine:SealHit(h)?FirstSealCue+h.Cause:CareCue;
                Tone(cue,1,1,pan);
                return;
            }
            // A heavier object sounds lower. The next chain link is a little
            // higher, so successive contacts read as one phrase.
            float pitch=(beat.Recap?.90f:1)*(beat.Finisher?.89f:beat.Heavy?.945f:1.01f)*
                (1+.042f*Mathf.Min(h.Order,3));
            if(h.Cause==Technique.Drum) pitch*=1.24f;
            if(h.Cause==Technique.Echo) pitch*=.79f;
            float attack=h.Partner>=0?.65f:beat.Heavy?.82f:.70f+.037f*Mathf.Min(3,-h.Delta);
            Tone(ImpactCue(beat),attack,h.Cause==Technique.Overtime?1:pitch,pan);
            if(h.Partner>=0 && !HasPair(h)) {
                Tone(Smack+Weapon(h.Partner),.51f,pitch*(h.PartnerVerb==8?.84f:1.12f),pan);
                if(feedback==2 && !ShowingHistory && h.Cause==Technique.Duet && h.From>=0) {
                    int pair=DuoId(h.From,h.Partner);
                    if(pair>=0) Tone(FirstDuetAnswer+pair,beat.Thrown || h.Blunder?.37f:.57f,
                        beat.Recap?.85f:1,pan*.64f);
                }
            }
            // A broken guard retains the weapon's crack. Substitute the
            // rubber ping for the secondary thump, leaving finishers alone.
            if(h.Blocked>0 && !beat.Finisher) Tone(FirstNeutralCue,beat.Heavy?.50f:.38f,1.15f,pan);
            else if(beat.Heavy) Tone(BodyCue(beat),beat.Finisher?.78f:.63f,pitch,pan*.47f);
            if(beat.Thrown && feedback==2 && !Street && !ShowingHistory)
                Tone(h.To<0?FireworkCue:BlackoutCue,beat.Recap?.52f:.66f,beat.Recap?.82f:1,-pan*.65f);
            if(Splitting(beat)) Tone(SplitCue,h.Blunder?.34f:.47f,beat.Recap?.94f:1,pan);
            // The same elastic return as a player, shorter and higher. The
            // first 50 ms still belong to the rival's own material and body.
            if(beat.RivalBackfire) Tone(LoopCue,beat.Heavy?.48f:.55f,beat.Recap?1.14f:1.24f,pan);
            else if(h.Blunder && h.Cause!=Technique.Overtime) {
                if(h.Cause==Technique.Duet && h.Partner>=0 && h.From>=0 && h.To>=0)
                    DuetMistake(h,pitch);
                else if(h.From==h.To && PlainGesture(h)) Tone(LoopCue,.73f,pitch,pan);
                else Tone(Mistake,.79f,pitch,pan);
            }
        }

        // The coin rebounds with smaller and closer taps. A black ticket
        // snaps shut once, then the clock answers up or down. A saved ruling
        // without a reason has only the short, unpitched punch.
        static int VerdictCue(int verdict) => verdict==BlackTicket.Finish?ClockOutCue:
            verdict==BlackTicket.Fired?DismissalCue:verdict==Moment.Timeout?CoinDropCue:VerdictPunchCue;

        // A single spring punch for the whole spread. Give the initial
        // impact the first 45 ms, then count the extra stubs on one voice.
        static AudioClip StubSound(int count)
        {
            var pcm=new float[Hz*23/100];
            for(int i=0;i<count;i++) {
                float pitch=i==0?762:i==1?958:1143;
                float at=.045f+i*.052f;
                Note(pcm,at,pitch,.022f,.59f,3);
                Note(pcm,at+.002f,pitch*.52f,.039f,.37f,1);
                Note(pcm,at+.004f,pitch*1.84f,.041f,.27f,2);
            }
            return Clip("추가 피해 "+count,pcm);
        }

        static AudioClip VerdictSound(int cue)
        {
            var pcm=new float[Hz/2];
            if(cue==CoinDropCue) {
                for(int i=0;i<3;i++) {
                    float at=i==0?0:i==1?.119f:.196f;
                    float gain=i==0?1:i==1?.67f:.41f;
                    Note(pcm,at,680,.048f,.33f*gain,3);
                    Note(pcm,at,1490+38*i,.243f,.42f*gain,2);
                    Note(pcm,at+.003f,2287,.144f,.22f*gain,2);
                }
                return Clip("무작위 판정 · 동전",pcm);
            }
            Note(pcm,0,363,.066f,.54f,3);
            Note(pcm,.004f,159,.116f,.35f,1);
            Note(pcm,.039f,683,.041f,.32f,3);
            if(cue==VerdictPunchCue) return Clip("최종 판정",pcm);
            bool approved=cue==ClockOutCue;
            Note(pcm,.080f,approved?659:523,.172f,.33f,2);
            Note(pcm,.168f,approved?988:262,.313f,.39f,approved?0:1);
            if(approved) Note(pcm,.177f,1480,.228f,.18f,2);
            else Note(pcm,.173f,131,.251f,.21f);
            return Clip(approved?"칼퇴 승인":"단체 해고",pcm);
        }

        // Keep the attack transient. The band first tightens and then
        // unwinds with a short falling pitch instead of the two wood knocks.
        static AudioClip LoopSound()
        {
            var pcm=new float[Hz*37/100];
            int first=Hz*66/1000;
            double phase=0;
            for(int i=first;i<pcm.Length;i++) {
                double t=(i-first)/(double)Hz;
                double wave=Math.Sin(2*Math.PI*9.25*t)*Math.Exp(-13*t);
                double pitch=196+15170*t*Math.Exp(-19*t)+173*wave;
                phase+=2*Math.PI*pitch/Hz;
                double tail=Math.Min(1,(pcm.Length-1-i)/(Hz*.027));
                double env=Math.Min(1,199*t)*Math.Exp(-9*t)*tail;
                double reed=.43*Math.Sin(phase)+.24*Math.Sin(2.02*phase)+.10*Math.Sin(3.07*phase);
                pcm[i]=(float)(env*reed);
            }
            return Clip("되돌아온 한 방",pcm);
        }

        // Two teeth engage, then the spring sings briefly. Leave the final
        // swing and contact to the character's own prop.
        const int SpringMs=220;
        static AudioClip SpringSound()
        {
            var pcm=new float[Hz*SpringMs/1000];
            for(int i=0;i<3;i++) {
                float start=i==0?0:i==1?.084f:.144f;
                float pitch=i==0?558:i==1?716:964;
                Note(pcm,start,pitch,.034f,.48f,3);
                Note(pcm,start+.003f,pitch*.46f,.055f,.29f,1);
                Note(pcm,start+.005f,pitch*1.61f,.060f,.21f,2);
            }
            return Clip("핀볼 용수철",pcm);
        }

        // Leave the swing clear at every speed. If the first packet we
        // can draw arrives too late, skip the click instead of stacking it.
        static float SpringPitch(float wind,float speed)
        {
            if(wind>11+3.5f*(speed-1) || wind<7) return 0;
            float pitch=1+.28f*(speed-1);
            float seconds=(wind-AirLead(speed))/(Frame.Rate*speed);
            return seconds>=SpringMs*.001f/pitch ? pitch : 0;
        }

        // Two tears of a perforated stub. Leave the weapon crack and the first
        // low pulse alone, then raise the pitch as the second corner gives way.
        static AudioClip TearSound()
        {
            var pcm=new float[Hz*18/100];
            uint seed=83077;
            for(int part=0;part<2;part++) {
                int first=Hz*(part==0?35:97)/1000;
                int width=Hz*(part==0?47:66)/1000;
                double edge=0,low=0,phase=0;
                for(int i=0;i<width;i++) {
                    seed=unchecked(1664525u*seed+1013904223u);
                    double noise=2.0*seed/uint.MaxValue-1;
                    double t=i/(double)width;
                    edge+=(noise-edge)*.63;
                    low+=(edge-low)*(.11+.12*t);
                    // A row of tiny paper fibres breaks faster near the edge.
                    double tooth=.5+.5*Math.Cos(2*Math.PI*(t*3+t*t*3.5));
                    double snap=Math.Min(1,t*31)*Math.Pow(1-t,1.65);
                    double grain=(edge-low)*(.68+.64*tooth*tooth);
                    phase+=2*Math.PI*(part==0?870:1320)*(1+.49*t)/Hz;
                    double paper=.28*Math.Sin(phase)+.12*Math.Sin(phase*2.41);
                    pcm[first+i]=(float)((grain+paper)*snap);
                }
            }
            return Clip("두 배 입장권",pcm);
        }

        int BodyCue(HitBeat beat)
        {
            if(beat.Finisher) return FinishSound;
            int style=LandingStyle(beat);
            return style<0?2:FirstBodyCue+style;
        }

        // Preserve the first 18 ms of the heel. The short answer belongs
        // to the person who landed, even when the shot came from a friend.
        static string CrewFoley(float[] pcm,int hero,float bounce)
        {
            switch(hero) {
                case 0:
                    Note(pcm,.018f,174,.18f,.25f,1);
                    Note(pcm,.049f,698,.23f,.21f,2);
                    Note(pcm,bounce,932,.21f,.12f,2);
                    return "힘자랑 종";
                case 1:
                    Tambourine(pcm,.018f,1008,.26f);
                    Note(pcm,bounce,1568,.18f,.15f,2);
                    return "탬버린";
                case 2:
                    // Leave the heel's second peak intact before the first pop.
                    Pop(pcm,.024f,352,.32f);
                    Pop(pcm,.062f,428,.31f);
                    Pop(pcm,bounce+.012f,271,.28f);
                    return "팝콘";
                default:
                    Note(pcm,.018f,285,.08f,.17f,3);
                    Whistle(pcm,.032f,1138,.079f,.12f);
                    Note(pcm,bounce,151,.11f,.13f,1);
                    return "안전 호각";
            }
        }

        static AudioClip LandingSound(int style,int hero=-1)
        {
            // One voice per fall, with the rebound after 5.6 * .36 ticks.
            // Leave the very first transient to the collision with the floor.
            float bounce=HitBeat.ToFloor*HitBeat.Restitution/Frame.Rate;
            var samples=new float[Hz*3/5];
            Note(samples,0,style<0?76:65,.42f,.59f,1);
            Note(samples,.006f,169,.14f,.26f,3);
            Note(samples,bounce,105,.28f,.23f,1);
            string label="운동화";
            switch(style) {
                case -1:
                    if(hero>=0) label=CrewFoley(samples,hero,bounce);
                    else {
                        Note(samples,.014f,218,.19f,.23f,3);
                        Note(samples,.048f,432,.17f,.12f,3);
                    }
                    break;
                case 0:
                    // Glazed shell, then the rim and three falling coins.
                    label="잔돈";
                    Note(samples,.018f,548,.12f,.27f,3);
                    Note(samples,.026f,1914,.18f,.18f,2);
                    Note(samples,.054f,1273,.24f,.35f,2);
                    Note(samples,bounce,1834,.23f,.30f,2);
                    Note(samples,.164f,1558,.21f,.22f,2);
                    Note(samples,.217f,2061,.16f,.15f,2);
                    break;
                case 1:
                    label="바늘 튕김";
                    Note(samples,.025f,263,.16f,.23f,3);
                    VinylBrake(samples,.012f,.134f,.41f);
                    VinylBrake(samples,.114f,.205f,.31f);
                    Note(samples,.167f,132,.29f,.24f,1);
                    break;
                case 2:
                    label="풀린 실밥";
                    for(int i=0;i<6;i++) {
                        float at=.013f+i*(.024f-.0014f*i);
                        Note(samples,at,460+91*i,.032f,.28f-i*.016f,3);
                    }
                    Pop(samples,bounce,146,.48f);
                    Note(samples,.129f,117,.33f,.23f,3);
                    Pop(samples,.194f,246,.34f);
                    break;
                default:
                    var kind=(MaterialHit)(style-3);
                    label=kind.ToString();
                    float[] texture=MaterialSamples(kind);
                    int start=Hz*23/1000;
                    for(int i=0;i<texture.Length;i++) samples[start+i]+=.52f*texture[i];
                    break;
            }
            return Clip("착지 "+label,samples);
        }

        // A rubber sole grips twice. Keep this short and dry enough
        // to leave room for the next weapon, even at double speed.
        static AudioClip ShoeBrake()
        {
            var pcm=new float[Hz*14/100];
            double phase=0,previous=0;
            uint seed=31007;
            for(int i=0;i<pcm.Length;i++) {
                double t=(double)i/Hz;
                seed=unchecked(seed*1664525u+1013904223u);
                double noise=seed/(double)uint.MaxValue-.5;
                double drag=Math.Exp(-24*t)*Math.Min(1,t*1300);
                double rubber=920+440*Math.Sin(Math.Min(1,t/.045)*Math.PI)-270*t/.14;
                phase+=2*Math.PI*(rubber+noise*62)/Hz;
                double u=(t-.009)/.09;
                double squeak=u<=0 || u>=1?0:Math.Sin(Math.PI*u)*(.66+.34*Math.Cos(3*Math.PI*u));
                double heel=.45*Math.Sin(2*Math.PI*(154*t-286*t*t))+.24*(noise-previous);
                double taper=Math.Min(1,(pcm.Length-1-i)/245.0);
                pcm[i]=(float)(taper*(heel*drag+squeak*(.28*Math.Sin(phase)+.11*Math.Sin(phase*2.03))));
                previous=noise;
            }
            return Clip("고무 밑창",pcm);
        }

        // Keep the weapon on the victim. The two taps after it belong
        // to the hands that missed, with one pitch draw for the pair.
        void DuetMistake(Impact h,float pitch)
        {
            if(silent || effectsLevel==0) return;
            if(h.To==h.From || h.To==h.Partner) {
                Tone(Mistake,.79f,pitch,StagePan(h.To==h.From?h.Partner:h.From));
                return;
            }
            float together=VaryPitch(pitch);
            Tone(MissLeadCue,.79f,together,StagePan(h.From));
            Tone(MissReplyCue,.79f,together,StagePan(h.Partner));
        }

        static AudioClip ReactionSound(int k)
        {
            var samples=new float[Hz*2/3];
            if(k==Mistake || k==MissLeadCue || k==MissReplyCue) {
                // Split the original notes between speakers, never double them.
                if(k!=MissReplyCue) Note(samples,.077f,817,.15f,.52f,1);
                if(k!=MissLeadCue) Note(samples,.179f,432,.28f,.47f,1);
                return Clip(k==MissLeadCue?"아차 첫손":k==MissReplyCue?"아차 뒷손":"아차",samples);
            }
            // A folded wrapper snaps twice, then the chime names the outcome.
            // Keep menu saves on cue 5, without this transient.
            Pop(samples,0,430,.28f);
            Note(samples,.018f,2360,.043f,.14f,3);
            Pop(samples,.033f,782,.16f);
            if(k==CareCue) {
                Note(samples,.008f,587,.27f,.37f);
                Note(samples,.077f,880,.31f,.32f);
                Note(samples,.145f,1175,.48f,.33f);
                return Clip("별사탕 회복",samples);
            }
            // The rival getting healthier always sounds like a letdown.
            Note(samples,0,880,.25f,.38f);
            Note(samples,.093f,587,.34f,.42f);
            Note(samples,.193f,294,.44f,.48f,2);
            return Clip("상대가 받은 별사탕",samples);
        }

        // A record decelerating. The pitch ramps live in the clip, independent of the room clock.
        static void VinylBrake(float[] samples,float at,float length,float gain)
        {
            int first=Mathf.RoundToInt(at*Hz),count=Mathf.RoundToInt(length*Hz);
            double phase=0;
            for(int i=0;i<count;i++) {
                double x=i/(double)count;
                phase+=2*Math.PI*(83+483*(1-x)*(1-x))/Hz;
                double edge=Math.Sin(Math.PI*x);
                double tone=Math.Sin(phase+.39*Math.Sin(phase*2))+.17*Math.Sin(5.1*phase);
                samples[(first+i)%samples.Length]+=(float)(edge*edge*tone*gain);
            }
        }

        static void Pop(float[] samples,float at,float pitch,float gain)
        {
            // Tiny hollow pitch drop and a papery click for one kernel.
            int first=Mathf.RoundToInt(at*Hz),count=Hz/11;
            for(int i=0;i<count;i++) {
                double t=i/(double)Hz;
                double phase=2*Math.PI*pitch*(t+.043*(1-Math.Exp(-92*t)));
                double snap=Math.Min(1,i/26.0)*Math.Exp(-t*71)*Math.Min(1,(count-i)/92.0);
                samples[(first+i)%samples.Length]+=(float)(gain*snap*(.87*Math.Sin(phase)+.23*Math.Sin(2.73*phase)));
            }
            Note(samples,at+.001f,1133,.046f,gain*.39f,3);
        }

        static void Whistle(float[] samples,float at,float pitch,float duration,float gain)
        {
            // A soft pitch scoop and the flutter of a pea, with quiet edges at both ends.
            int start=Mathf.RoundToInt(at*Hz);
            int length=Mathf.Min(Mathf.RoundToInt(duration*Hz),samples.Length-start);
            double phase=0;
            for(int i=0;i<length;i++) {
                double t=i/(double)Hz,x=i/(double)length;
                double trill=Math.Sin(2*Math.PI*37*t);
                double hz=pitch*(1-.24*Math.Exp(-115*t)+.018*trill-.09*x*x);
                phase+=2*Math.PI*hz/Hz;
                double envelope=Math.Min(1,t*115)*Math.Min(1,(1-x)*3)*(.81+.19*trill);
                samples[start+i]+=(float)(gain*envelope*(Math.Sin(phase)+.14*Math.Sin(phase*2)));
            }
        }

        static void Tambourine(float[] samples,float at,float pitch,float gain)
        {
            // Steel jingles and a soft tap, with two slightly late discs.
            Note(samples,at,pitch*.42f,.19f,gain*.54f,1);
            Note(samples,at,pitch*1.37f,.36f,gain*.77f,2);
            Note(samples,at+.019f,pitch*1.54f,.29f,gain*.48f,2);
            Note(samples,at+.054f,pitch*1.09f,.33f,gain*.46f,2);
            Note(samples,at+.066f,1560,.10f,gain*.32f,3);
        }

        static AudioClip CapsuleCall()
        {
            var s=new float[Hz/2];
            Note(s,0,288,.13f,.31f,3);
            Note(s,.012f,182,.17f,.55f,1);
            Pop(s,.036f,396,.44f);
            Note(s,.097f,988,.27f,.29f,2);
            Note(s,.15f,1319,.31f,.25f,2);
            return Clip("캡슐이 열렸다",s);
        }

        static AudioClip RecordCall()
        {
            var s=new float[Hz/3];
            VinylBrake(s,0,.205f,.45f);
            Note(s,.161f,470,.15f,.2f,3);
            return Clip("한 번 더",s);
        }

        static AudioClip TechniqueCall(int k)
        {
            var s=new float[Hz*3/4];
            switch(k) {
                case CoinCall:
                    for(int i=0;i<5;i++) Note(s,i*.086f,1337-i*95,.22f,.33f-i*.034f,2);
                    break;
                case DrumCall:
                    Note(s,0,101,.24f,.56f,1);
                    Backbeat(s,.25f);
                    VinylBrake(s,.28f,.32f,.33f);
                    break;
                case TigerCall:
                    Note(s,0,85,.59f,.45f,1);
                    Note(s,.05f,64,.64f,.52f,3);
                    Note(s,.21f,49,.5f,.34f,1);
                    break;
            }
            return Clip("파도랜드 예고 "+k,s);
        }

        // Each pair trades a short call on the same 120 BPM grid. One clip
        // per pair keeps the attack synchronized and uses just one voice.
        // A short answer to the dry contact. The first 50 ms belong to
        // the props. Leave a pocket for the fall, wrong-target cry or cheer.
        static AudioClip DuetAnswer(int id)
        {
            var s=new float[Hz*3/5];
            switch(id) {
                case Duo.MalletBeat:
                    // A loose bass cone, then the ringing edge of the speaker.
                    for(int i=Hz/20;i<s.Length;i++) {
                        double t=i/(double)Hz-.05;
                        double phase=2*Math.PI*(73.42*t+2.4*(1-Math.Exp(-54*t)));
                        double note=Math.Sin(phase+.4*Math.Sin(3*phase))+.29*Math.Sin(phase*2);
                        double env=Math.Min(1,t*160)*Math.Exp(-10*t)*Math.Min(1,(s.Length-i)/800.0);
                        s[i]=(float)(note*env*.58);
                    }
                    Note(s,.098f,1175,.27f,.29f,2);
                    Note(s,.177f,147,.18f,.38f,1);
                    break;
                case Duo.PopSmash:
                    // Hot kernels burst in two uneven bunches.
                    Pop(s,.054f,186,.68f);
                    Pop(s,.093f,346,.59f);
                    Pop(s,.117f,258,.62f);
                    Pop(s,.203f,372,.49f);
                    Pop(s,.256f,524,.36f);
                    Pop(s,.298f,247,.41f);
                    break;
                case Duo.WhistleHammer:
                    // Stop the watch, leave a gap, then break the glass.
                    Note(s,.05f,1154,.053f,.53f,3);
                    Note(s,.117f,761,.051f,.49f,3);
                    Note(s,.226f,220,.19f,.37f,1);
                    Note(s,.231f,1568,.31f,.4f,2);
                    Note(s,.254f,1047,.28f,.26f,2);
                    Note(s,.293f,1319,.21f,.22f,2);
                    break;
                case Duo.PopBeat:
                    // The wheel turns through a tiny calliope arpeggio.
                    Pop(s,.054f,330,.53f);
                    Note(s,.076f,523,.24f,.39f);
                    Note(s,.139f,659,.27f,.34f);
                    Pop(s,.196f,440,.48f);
                    Note(s,.201f,784,.23f,.33f);
                    Note(s,.264f,1047,.29f,.28f,2);
                    break;
                case Duo.WhistleBeat:
                    Tambourine(s,.053f,493,.48f);
                    Whistle(s,.086f,587,.105f,.23f);
                    Whistle(s,.174f,880,.162f,.21f);
                    Note(s,.218f,1175,.23f,.21f,2);
                    break;
                case Duo.PopWhistle:
                    Whistle(s,.05f,1047,.069f,.24f);
                    Pop(s,.125f,196,.61f);
                    Whistle(s,.162f,784,.097f,.27f);
                    Pop(s,.241f,247,.52f);
                    Note(s,.259f,165,.134f,.24f,3);
                    break;
            }
            return Clip(Duo.Name(id)+" · 적중",s);
        }

        static AudioClip PairCall(int pair)
        {
            var s=new float[Hz*7/8];
            void Pound(float at,float note)
            {
                Note(s,at,note,.29f,.39f,1);
                Note(s,at+.005f,note*3,.077f,.16f,1);
            }
            void Shake(float at,float note) => Tambourine(s,at,note,.47f);
            void Kernels(float at,float note)
            {
                Pop(s,at,note,.43f);
                Pop(s,at+.052f,note*.75f,.39f);
                Pop(s,at+.129f,note*1.5f,.46f);
            }
            void Signal(float at,float note)
            {
                Whistle(s,at,note,.068f,.19f);
                Whistle(s,at+.09375f,note*1.125f,.102f,.17f);
            }
            switch(pair) {
                case Duo.MalletBeat:
                    Pound(0,147); Pound(.125f,196); Shake(.25f,784); break;
                case Duo.PopSmash:
                    Pound(0,196); Kernels(.125f,392); Pound(.375f,147); break;
                case Duo.WhistleHammer:
                    Signal(0,1047); Pound(.25f,196); Pound(.375f,147); break;
                case Duo.PopBeat:
                    Kernels(0,392); Shake(.1875f,784); Kernels(.3125f,587); break;
                case Duo.WhistleBeat:
                    Shake(0,587); Signal(.1875f,1175); Shake(.375f,880); break;
                case Duo.PopWhistle:
                    Kernels(0,587); Signal(.125f,988); Signal(.3125f,1319); break;
            }
            return Clip(Duo.Name(pair),s);
        }

        // Space springs up, Q cuts the air twice, E drops in pitch and
        // closes the filter. Keep the prop's register on every ticket.
        static AudioClip GestureAir(int hero,int verb)
        {
            var pcm=new float[Hz*18/100];
            double pitch=hero==1?186:hero==2?245:hero==3?126:103;
            uint seed=(uint)(4421+hero*211+verb*33);
            double lp=0,low=0,phase=0;
            for(int i=0;i<pcm.Length;i++) {
                double t=i/(double)Hz,x=i/(double)(pcm.Length-1);
                double env=Math.Sin(Math.PI*x*x);
                env*=env;
                double cutoff,register,amount;
                if(verb==6) {
                    cutoff=.08+.47*x;
                    register=1+1.95*x*x;
                    amount=.24;
                } else if(verb==7) {
                    double step=x<.47?x/.47:(x-.47)/.53;
                    double pulse=Math.Sin(Math.PI*step);
                    env=pulse*pulse*(x<.47?.50:1);
                    cutoff=.28+.4*env;
                    register=2.35-1.3*step;
                    amount=.09;
                } else {
                    cutoff=.55-.46*x;
                    register=2.7-2.1*x;
                    amount=.30;
                }
                seed=unchecked(seed*1664525u+1013904223u);
                lp+=(2.0*seed/uint.MaxValue-1-lp)*cutoff;
                low+=(lp-low)*.082;
                phase+=2*Math.PI*pitch*register/Hz;
                double air=hero==0?low*2.1:lp-low;
                double rasp=hero==2?1+.45*Math.Sin(137*t):1;
                pcm[i]=(float)((.64*air*rasp+.15*lp+amount*Math.Sin(phase))*env);
            }
            return Clip((verb==6?"도약 ":verb==7?"돌진 ":"내려찍기 ")+hero,pcm);
        }

        // Synthesize once at startup. Separate the rush of air, the material of the hit and its weight.
        // Add the resonating casing to the low hit itself. Keep the very
        // first transient for the attacker's tool, even in a four-way chain.
        static void TargetRing(float[] samples,int style)
        {
            switch(style) {
                case 0:
                    Note(samples,.018f,566,.13f,.32f,2);
                    Note(samples,.037f,1475,.18f,.41f,2);
                    Note(samples,.073f,1923,.13f,.31f,2);
                    break;
                case 1:
                    Note(samples,.023f,116,.255f,.39f,1);
                    VinylBrake(samples,.041f,.129f,.32f);
                    break;
                case 2:
                    Pop(samples,.047f,260,.37f);
                    Note(samples,.020f,148,.135f,.44f,3);
                    Note(samples,.095f,385,.109f,.24f);
                    break;
                default:
                    // Let just the decay through. A second attack would
                    // sound like a second hit and fight the first weapon.
                    var kind=(MaterialHit)(style-3);
                    var texture=MaterialSamples(kind);
                    int first=Hz*16/1000;
                    for(int i=first;i<texture.Length;i++) {
                        float fade=Mathf.Clamp01((i-first)/(Hz*.012f))*Mathf.Clamp01((Hz*.28f-i)/(Hz*.11f));
                        samples[i]+=texture[i]*.67f*fade;
                    }
                    break;
            }
        }

        // The contact and 8 ms sub hit already live in CombatClip. Leave
        // both transients clear, then play a spray of star shells or a fuse
        // sagging under load. The decay ends before the next bet.
        static AudioClip LightTail(bool win)
        {
            var pcm=new float[Hz*63/100];
            uint seed=win?91731u:4281u;
            double phase=0,air=0,low=0,spark=0;
            for(int i=0;i<pcm.Length;i++) {
                double t=i/(double)Hz-.056;
                if(t<=0) continue;
                seed=unchecked(seed*1664525u+1013904223u);
                double noise=seed/(double)uint.MaxValue*2-1;
                air+=(noise-air)*.62;
                low+=(air-low)*.061;
                double env=Math.Min(1,t*63)*Math.Exp(-t*5.2);
                double tone;
                if(win) {
                    // Hot debris burns in small clusters. Independent of the
                    // match seed, so auditioning it cannot change a roll.
                    if((seed&1023)<6) spark=.22+.52*((seed>>10)&63)/63.0;
                    spark*=.984;
                    phase+=(2*Math.PI/Hz)*(640+498*(1-Math.Exp(-t*9)));
                    tone=(.32+spark)*air+.12*Math.Sin(phase)+1.32*low;
                } else {
                    phase+=(2*Math.PI/Hz)*(66+392*Math.Exp(-t*10));
                    double coil=Math.Sin(phase)+.3*Math.Sin(phase*2.04);
                    tone=.51*coil+.37*(noise-air)*(.56+.41*Math.Cos(phase*.47))+.55*low;
                }
                pcm[i]=(float)(tone*env*Math.Min(1,(pcm.Length-1-i)/1220.0));
            }
            if(win) {
                Note(pcm,.086f,784,.2f,.18f,2);
                Note(pcm,.151f,1175,.25f,.16f,2);
                Note(pcm,.24f,1568,.3f,.12f,2);
            } else {
                Note(pcm,.192f,148,.105f,.28f,3);
                Note(pcm,.261f,91,.227f,.34f,1);
            }
            return Clip(win?"마지막 불꽃":"합선",pcm);
        }

        // Printed into the same voice as the body hit. A hard attack is
        // followed by air moving, then a slower resonant deck. No delayed
        // audio jobs to duplicate on seek, reconnect or fast-forward.
        static double BodyImpulse(double age,double phase,double low,double wood,double air,bool final)
        {
            const double turn=Math.PI*2;
            double tap=Math.Min(1,age/.0028);
            double attack=tap*Math.Exp(-age*(final?10:14.3));
            double body=Math.Sin(phase)+.39*Math.Sin(phase*2.01)+.18*Math.Sin(phase*3.03);
            double sound=(.73*body+.83*wood)*attack;

            // A short woody snap and a low ring. Integrate the pitch drop
            // analytically so the fundamental and harmonics stay locked.
            double t=age-.017;
            if(t>0) {
                double floor=final?46:Math.Min(62,49+low*.107);
                double bass=turn*(floor*t+1.02*(1-Math.Exp(-t*45)));
                double rise=Math.Min(1,t*72);
                double swell=rise*rise*Math.Exp(-t*(final?6.9:10.5));
                double pulse=Math.Sin(bass)+.53*Math.Sin(2*bass+.31)+.18*Math.Sin(3*bass-.12);
                sound+=(final?.59:.47)*swell*pulse;
                sound+=(air-wood)*.78*Math.Min(1,t*1100)*Math.Exp(-t*116);
            }
            // The displaced air peaks near the release, well below the
            // initial crack. Compact speakers still carry the 150–230 Hz band.
            double release=age-(final?.074:.053);
            if(release>0) {
                double x=Math.Min(1,release/.022);
                double tail=x*(2-x)*Math.Exp(-release*(final?11:17));
                double roll=Math.Sin(turn*((final?142:171)*release+.4*(1-Math.Exp(-release*47))));
                sound+=(.49*wood+.14*air+.18*roll)*tail;
            }
            return sound;
        }

        static AudioClip CombatClip(int k,int surface=-1)
        {
            bool air=k>=Rush && k<Smack;
            bool body=k==2 || k==FinishSound;
            int style=air?k-Rush:body?0:k-Smack;
            float length=air?.21f:k==FinishSound?.72f:.48f;
            float[] s=new float[(int)(Hz*length)];
            double lp=0,bass=0,phase=0;
            double low=k==FinishSound?51:surface>=0?RivalResponse.Profiles[surface].Pitch:69;
            uint seed=(uint)(7833+k*33);
            double tone=style==1?186:style==2?245:style==3?126:style==4?119:style==5?90:style==6?87:103;
            for(int i=0;i<s.Length;i++) {
                double t=i/(double)Hz;
                seed=unchecked(seed*1664525u+1013904223u);
                double raw=2.0*seed/uint.MaxValue-1;
                lp+=(raw-lp)*(air?.065+.4*Math.Exp(-250*Math.Pow(t-.105,2)):.54);
                bass+=.086*(lp-bass);
                double sample;
                if(air) {
                    double x=t/length;
                    // Peak late in the windup and leave a small gap for the crack.
                    double sweep=Math.Sin(Math.PI*Math.Min(1,x*x*1.12));
                    double wave=(style==2 || style==6)?1+.52*Math.Sin(137*t):1;
                    double band=style==0 || style==5?bass*2.4:lp-bass;
                    phase+=Math.PI*2*(tone*(2.25-1.36*x))/Hz;
                    sample=(band*.64+lp*.15+.12*Math.Sin(phase))*sweep*sweep*wave;
                } else if(body) {
                    // Leave the first 8 ms to the weapon. The second and
                    // third partials still read through small laptop speakers.
                    double age=t-.008;
                    if(age<=0) sample=0;
                    else {
                        phase+=Math.PI*2*(low+157*Math.Exp(-age*54))/Hz;
                        sample=BodyImpulse(age,phase,low,bass,lp,k==FinishSound);
                    }
                } else {
                    // A dry high transient, followed by the material's short
                    // resonance. Keep the hit distinct from a full-health cue.
                    phase+=Math.PI*2*(tone+280*Math.Exp(-t*104))/Hz;
                    double skin=Math.Sin(phase)*Math.Exp(-t*(style==0?22:28));
                    double snap=(raw-.52*bass+.28*lp)*Math.Exp(-t*168);
                    double wood=(.41*Math.Sin(phase*2.68)+.32*Math.Sin(phase*5.12))*Math.Exp(-t*73);
                    double grit=lp*Math.Exp(-t*(style==6?31:63));
                    sample=skin*.78+wood+snap+.57*grit;
                    if(style==2 || style==3 || style==6) sample+=.29*(raw-lp)*Math.Exp(-t*36);
                    // Even an ordinary tap has a short return through the
                    // handle. Leave the deeper, longer ring to BodyImpulse.
                    double a=t-.012;
                    if(a>0 && a<.19) {
                        double hz=74+.085*tone;
                        double note=2*Math.PI*(hz*a+1.04*(1-Math.Exp(-a*68)));
                        double envelope=Math.Min(1,a*120)*Math.Exp(-a*24)*Math.Min(1,(.19-a)*70);
                        sample+=envelope*(.29*Math.Sin(note)+.14*Math.Sin(2*note+.23));
                    }
                }
                s[i]=(float)(sample*Math.Min(1,t*2600)*Math.Min(1,(s.Length-i)/125.0));
            }
            if(surface>=0) TargetRing(s,surface);
            if(!air && !body) switch(style) {
                case 0: Note(s,.012f,287,.17f,.65f,3); Note(s,.033f,155,.24f,.49f,1); break;
                case 1: Tambourine(s,.006f,650,.81f); break;
                case 2: Pop(s,.013f,441,.66f); Pop(s,.061f,694,.57f); Pop(s,.117f,368,.44f); break;
                case 3: Note(s,.01f,122,.24f,.48f,1); Whistle(s,.035f,1047,.081f,.112f); break;
                case 4: Note(s,.025f,973,.31f,.35f,2); Note(s,.072f,1537,.25f,.28f,2); break;
                case 5: Note(s,.021f,82,.45f,.64f,1); break;
                case 6: Note(s,.031f,182,.16f,.35f,3); Note(s,.064f,126,.21f,.41f,3); break;
            }
            for(int i=0;i<s.Length;i++) s[i]=(float)(.92*Math.Tanh(s[i]*1.42));
            return Clip(surface<0?"타격 "+k:"강타 울림 "+surface,s);
        }
    }
}
