using System;

namespace Sillyeok
{
    // Local practice only. The three friends use the same inputs as any other players.
    // Their timing has its own random stream and cannot peek at an unresolved target.
    public sealed class PracticeRound
    {
        readonly Match match;
        readonly int human;
        readonly DrawBag timing,echo,banter,stamps;
        int gatherTicks,turnId;
        int echoCue,echoAt;
        readonly int[] nextMove=new int[4];
        int nextChat,replyAt,replyFrom=-1;
        public Frame State => match.State;

        public PracticeRound(uint seed,int seat,int[] route=null,int shelf=1,bool turns=false,int level=0,bool party=false,bool carry=true,bool traffic=true,bool waiver=false,bool tape=true,bool visitors=true,bool habits=true,bool detours=true,bool recipes=true,bool masks=true,bool ribbons=true,bool booths=true,bool transfers=true,bool tandems=true,bool bonuses=true,bool parades=true,bool rescues=true,bool drinks=true,bool charms=true,bool dodges=true,bool kicks=true,bool tunes=true,bool scratches=true,bool spread=true)
        {
            if((party || waiver) && !turns) throw new ArgumentException("turns required for special broadcast");
            if(seat<0 || seat>=4) throw new ArgumentOutOfRangeException(nameof(seat));
            human=seat;
            timing=new DrawBag(seed^0xbb67ae85u);
            echo=new DrawBag(seed^0x3c6ef372u);
            banter=new DrawBag(seed^0xa54ff53au);
            stamps=new DrawBag(seed^0xab1f978cu);
            var heroes=new[]{0,1,2,3};
            match=route==null?Match.ForRoom(seed,heroes,true,spread:spread && turns):
                Match.ForNight(seed,heroes,route,shelf,spread:spread && turns);
            if(turns) match.WithTurns(false,level,party:party,carry:carry,traffic:traffic,waiver:waiver,tape:tape,visitors:visitors,habits:habits,detours:detours,recipes:recipes,masks:masks,ribbons:ribbons,booths:booths,transfers:transfers,tandems:tandems,bonuses:bonuses,parades:parades,rescues:rescues,drinks:drinks,charms:charms,dodges:dodges,kicks:kicks,tunes:tunes,scratches:scratches);
        }

        // Run the very same deal, fights and automatic parcels up to the final
        // draw. No choices, saved rewards or extra random calls are involved.
        public static PracticeRound BossTrial(uint seed,int seat,int[] route,int shelf=1,bool turns=false,int level=0,bool carry=true,bool traffic=true,bool tape=true,bool visitors=true,bool habits=true,bool recipes=true,bool masks=true,bool ribbons=true,bool transfers=true,bool tandems=true,bool bonuses=true,bool fullRules=false)
        {
            return Rehearse(seed,seat,route,23,shelf,turns,level,carry,traffic,tape,visitors,habits,recipes:recipes,masks:masks,ribbons:ribbons,transfers:transfers,tandems:tandems,bonuses:bonuses,fullRules:fullRules,keyrings:fullRules && turns);
        }

        public static PracticeRound ScratchTrial(uint seed,int seat,int zone)
        {
            if((uint)zone>=5) throw new ArgumentOutOfRangeException(nameof(zone));
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[0]=zone;
            return Rehearse(seed,seat,route,ScratchNote.Key,31,true,0,true,true,true,true,true,
                fullRules:true,keyrings:true,tunes:true,scratches:true);
        }

        public static PracticeRound TuneTrial(uint seed,int seat,int zone)
        {
            if((uint)zone>=30 || !NightTune.Available(zone/5)) throw new ArgumentOutOfRangeException(nameof(zone));
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[zone/5]=zone;
            return Rehearse(seed,seat,route,zone/5*4+3,31,true,0,true,true,true,true,true,
                fullRules:true,keyrings:true,tunes:true);
        }

        public static PracticeRound CharmTrial(uint seed,int seat,int previous)
        {
            if((uint)previous>=NightCharm.Count) throw new ArgumentOutOfRangeException(nameof(previous));
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[previous/5]=previous;
            return Rehearse(seed,seat,route,(previous/5+1)*4+3,1,true,0,true,true,true,true,true,fullRules:true,keyrings:true);
        }

        public static PracticeRound StreetTrial(uint seed,int seat,int zone,int shelf=1,bool turns=false,int level=0,bool carry=true,bool traffic=true,bool tape=true,bool visitors=true,bool habits=true,bool recipes=true,bool masks=true,bool ribbons=true,bool transfers=true,bool tandems=true,bool bonuses=true,bool fullRules=false,bool kicks=true)
        {
            if((uint)zone>=NightCatalog.Zone.Length) throw new ArgumentOutOfRangeException(nameof(zone));
            var route=new NightRoutes(seed^0x1a67e6d3u).Next();
            route[zone/5]=zone;
            return Rehearse(seed,seat,route,4*(zone/5),shelf,turns,level,carry,traffic,tape,visitors,habits,recipes:recipes,masks:masks,ribbons:ribbons,transfers:transfers,tandems:tandems,bonuses:bonuses,fullRules:fullRules,kicks:kicks);
        }

        // The public three-street practice and the probes seeking a
        // particular opening must use exactly the same warm-up rules.
        public static PracticeRound RegularStreet(uint seed,int seat,int zone,int shelf=1,int level=0) =>
            StreetTrial(seed,seat,zone,shelf,true,level,fullRules:true);

        // Enter the third street directly with a build and HP that actually
        // survived both earlier battles. Never rewrite a lost fight as a win.
        public static PracticeRound DetourTrial(uint seed,int seat,int zone,int sign,int shelf=1,int level=0)
        {
            if((uint)zone>=NightCatalog.Zone.Length || (uint)(sign-1)>=NightDetour.Count)
                throw new ArgumentOutOfRangeException();
            return AttractionTrial(seed,seat,zone,sign,0,shelf,level);
        }

        public static PracticeRound BoothTrial(uint seed,int seat,int zone,int booth,int shelf=1,int level=0)
        {
            if((uint)zone>=NightCatalog.Zone.Length || (uint)(booth-1)>=NightBooth.Count)
                throw new ArgumentOutOfRangeException();
            return AttractionTrial(seed,seat,zone,0,booth,shelf,level);
        }

        public static PracticeRound ParadeTrial(uint seed,int seat,int zone,int parade,int shelf=1,int level=0)
        {
            if((uint)zone>=NightCatalog.Zone.Length || (uint)(parade-1)>=NightParade.Count)
                throw new ArgumentOutOfRangeException();
            return AttractionTrial(seed,seat,zone,0,0,shelf,level,parade);
        }

        static PracticeRound AttractionTrial(uint seed,int seat,int zone,int sign,int booth,int shelf,int level,int parade=0)
        {
            int key=4*(zone/5)+(parade>0?0:booth>0?1:2);
            for(uint i=0;i<64;i++) {
                uint roll=unchecked(seed+i*2654435761u);
                var route=new NightRoutes(roll^0x1a67e6d3u).Next();
                route[zone/5]=zone;
                var game=Rehearse(roll,seat,route,key,shelf,true,level,true,true,true,true,true,sign,booth:booth,parade:parade);
                if(game!=null) return game;
            }
            // A particularly unlucky run must leave the current practice intact.
            return null;
        }

        static PracticeRound Rehearse(uint seed,int seat,int[] route,int key,int shelf,bool turns,int level,bool carry,bool traffic,bool tape,bool visitors,bool habits,int sign=0,bool recipes=true,bool masks=true,bool ribbons=true,int booth=0,bool transfers=true,bool tandems=true,bool bonuses=true,int parade=0,bool fullRules=false,bool keyrings=false,bool kicks=true,bool tunes=false,bool scratches=false)
        {
            if(route==null) throw new ArgumentNullException(nameof(route));
            // Keep earlier episodes on their original warm-up rules.
            bool pitch=tunes || kicks && key%4!=3 && NightKick.Available(key/4) &&
                (fullRules || sign>0 || booth>0 || parade>0);
            bool court=pitch || key%4!=3 && key/4>=NightDodge.FirstLeg && key/4<NightDodge.FirstLeg+NightDodge.Legs &&
                (fullRules || sign>0 || booth>0 || parade>0);
            bool drinks=court || keyrings || key<4*NightFizz.Legs && (fullRules || sign>0 || booth>0 || parade>0);
            // Keep the published rehearsal seeds on their recorded opening deals.
            var game=new PracticeRound(seed,seat,route,shelf,turns,level,spread:false,carry:carry,traffic:traffic,tape:tape,visitors:visitors,habits:habits,detours:fullRules || parade>0 || sign>0 || booth>0,recipes:recipes,masks:masks,ribbons:ribbons,booths:fullRules || drinks || parade>0 || booth>0,transfers:transfers,tandems:tandems,bonuses:bonuses,parades:fullRules || drinks || parade>0,drinks:drinks,charms:keyrings || court,dodges:court,kicks:pitch,tunes:tunes,scratches:scratches);
            if(fullRules && key%4!=3 || sign>0 || booth>0 || parade>0) {
                game.match.TrialStreet=key;
                game.match.TrialSign=sign;
                game.match.TrialBooth=booth;
                game.match.TrialParade=parade;
                if(key==0) game.match.OpeningParade(parade);
            }
            var s=game.State;
            var n=s.Night;
            // Fast-forward real fights before enabling the local stop rule.
            // The practice flag must never travel in a network snapshot.
            while(n.Key<key) game.match.NextNightBeat();
            if(n.Key!=key) return null;
            s.Turn?.Reset(s.Count,true);
            n.ClearReceipts();
            // Previous districts ran only to build the practice deal.
            // Only show the actors and turns played during this rehearsal.
            n.PairLog=Array.Empty<TandemNote>();
            n.BonusLog=Array.Empty<BonusNote>();
            n.RescueLog=Array.Empty<RescueNote>();
            n.FizzLog=Array.Empty<FizzNote>();
            n.CharmLog=Array.Empty<CharmNote>();
            n.DodgeLog=Array.Empty<DodgeNote>();
            n.KickLog=Array.Empty<KickNote>();
            n.TuneLog=Array.Empty<TuneNote>();
            n.ScratchLog=Array.Empty<ScratchNote>();
            n.Rehearsal=true;
            n.TriggerCount=0;
            for(int i=0;i<s.Count;i++) {
                var player=s.Players[i];
                player.Dealt=player.Friendly=player.Saved=player.EnemyHeal=0;
                player.DoubleBlunder=false;
                var kit=n.Kits[i];
                kit.Fired=kit.Used;
                kit.MixCount=0;
                kit.BadgeAt=kit.BadgeStage=kit.GiftAt=kit.GiftStage=-1;
                kit.GiftTarget=-2;
                kit.GiftDelta=0;
                player.Triggers=NightCatalog.Bits(kit.Used);
                n.TriggerCount+=player.Triggers;
            }
            return game;
        }

        public bool Wish(int pick) => match.Wish(human,pick);
        public bool OpenGift() => match.OpenGift(human);
        public bool Stamp(int turn,int verb) => match.Stamp(human,turn,verb);
        public bool Press(int value) => match.Press(human,value);
        public bool React(int cue)
        {
            if(!match.React(human,cue)) return false;
            // Only laugh and praise freely. Apologies and protests still belong
            // to the actual culprit and victim of a resolved hit.
            if(cue==1 || cue==3) {
                echoCue=cue;
                echoAt=State.Now+6+echo.Pick(5);
            }
            return true;
        }

        void Answer(Frame s)
        {
            if(echoCue==0 || s.Now<echoAt) return;
            int cue=echoCue;
            echoCue=0;
            if(Chorus.Read(s,cue,s.Now).Count>1) return;
            int first=echo.Pick(3);
            for(int j=0;j<3;j++) {
                int actor=(human+1+(first+j)%3)%4;
                if(actor!=replyFrom && match.React(actor,cue)) return;
            }
        }

        public void Tick()
        {
            var s=State;
            if(s.Picking) {
                var t=s.Turn;
                if(turnId!=t.Id) { turnId=t.Id; gatherTicks=0; }
                if(gatherTicks<10) gatherTicks++;
                for(int i=1;i<4;i++) {
                    int actor=(human+i)%4;
                    if(gatherTicks==3*i) match.Stamp(actor,t.Id,5+stamps.Pick(4));
                }
            }
            match.Tick();
            if(s.Night!=null && s.Night.GiftRound && s.Phase!=Phase.Fight)
                for(int i=0;i<4;i++) if(i!=human) {
                    if(s.Phase==Phase.Draw && s.Age==24+i*12) match.Wish(i,1+banter.Pick(3));
                    if(s.Phase==Phase.Replay && s.Age==32+i*17) match.OpenGift(i);
                }
            if(s.Phase!=Phase.Fight || s.Between) return;
            if(s.Age==0 || (s.Turn!=null && s.Turn.Number==1 && s.Turn.At==s.Now)) {
                for(int i=0;i<4;i++) nextMove[i]=s.Age+14+i*9+timing.Pick(9);
                nextChat=echoCue=0;
                replyFrom=-1;
                return;
            }
            var hit=s.Latest;
            for(int i=0;i<4;i++) {
                if(i==human || s.Age<nextMove[i] || s.Actor==i || s.Partner==i) continue;
                // Let the last attack land and the characters recoil before moving away.
                if(hit!=null && s.Now-hit.At<12 && (hit.From==i || hit.To==i || hit.Partner==i)) continue;
                if(!match.Press(i,1+timing.Pick(4))) continue;
                nextMove[i]=s.Age+49+timing.Pick(42);
            }
            if(replyFrom>=0 && s.Now>=replyAt) {
                match.React(replyFrom,2);
                replyFrom=-1;
            }
            if(echoCue!=0) {
                // Give spontaneous remarks priority at the contact beat.
                if(hit==null || s.Now-hit.At!=5) Answer(s);
            }
            // Contact is at tick 2. Speak at ticks 5 and 9, before any follow-up at tick 10.
            if(hit==null || s.Now-hit.At!=5 || s.Now<nextChat || hit.Delta==0) return;
            int from=hit.From,to=hit.To;
            int friend=(human+1+banter.Pick(3))%4;
            bool sent=false;
            if(from>=0 && to>=0 && hit.Delta<0 && from!=to) {
                if(to!=human) sent=match.React(to,4);
                if(from!=human) {
                    if(sent) { replyFrom=from; replyAt=s.Now+4; }
                    else sent=match.React(from,2);
                }
            } else if(from>=0 && to<0 && hit.Delta>0) {
                sent=from==human?match.React(friend,1):match.React(from,2);
            } else if(from==to && hit.Delta<0) {
                sent=match.React(from<0 || from==human?friend:from,1);
            } else if(from>=0 && to>=0 && from!=to && to!=human && hit.Delta>0) {
                sent=match.React(to,3);
            }
            if(sent) nextChat=s.Now+4*Frame.Rate;
        }
    }
}
