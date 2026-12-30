using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Read the hit that just reached the screen. game.Actor / Cause may
        // already refer to the next player when this headline is drawn.
        static int ResultInk(Impact h)
        {
            if(h.Delta==0) return Slate;
            return (h.To<0)==(h.Delta<0)?Aqua:Coral;
        }

        // The double roll precedes the event. A fixed or scripted card can
        // take over that slot (including inherited gold on ordinary turns).
        // The rival keeps its own draw except when signing a clause.
        static int EventOverDouble(int actor,int ticket,int gold)
        {
            if(ticket<=0) return 0;
            if(ClauseTicket.Is(ticket)) return ticket;
            if(actor<0) return 0;
            switch(TurnTable.Kind(ticket)) {
                case Surprise.Normal: return GoldTicket.Is(gold)?gold:0;
                case Surprise.Lucky: case Surprise.Unlucky: case Surprise.Odd:
                    return ticket==3 || ticket==7 || ticket==11?ticket:0;
                case Surprise.Ride: return 0;
                case Surprise.Black: return ticket==203 || ticket==208 || BlackTicket.Ends(ticket)?0:ticket;
                default: return ticket;
            }
        }

        string DoubleLabel(int actor,int ticket)
        {
            int card=EventOverDouble(actor,ticket,game.Turn?.Gilded??0);
            return card>0?TurnTable.Name(game,card):"두 배!";
        }

        string SpotlightMove() => game.Double?DoubleLabel(game.Actor,game.Turn?.Stub??0):Technique.Name(game.Cause);

        string PlayName(Impact h)
        {
            if(ClauseHit(h)) return ClauseTicket.Names[game.Turn.Stub-ClauseTicket.First];
            if(HasRibbon(h)) return RibbonHitName(h);
            if(h.Tape>0 || h.Combo>0 || h.Source>0) return DamageLabel(h);
            if(h.Partner>=0) return DamageLabel(h);
            if(h.Cause==Technique.Coin) return h.To<0?"뒷면!":"앞면!";
            if(h.Cause==Technique.Overtime) return "마지막 한 방";
            if(h.Double) return DoubleLabel(h.From,game.Turn?.Stub??0);
            if(h.Cause!=Technique.Basic) return Technique.Name(h.Cause);
            if(h.Delta==0 && ContactSignal(h)==FloorSignal.Full) return h.To<0?"상대 회복 시도":"팀 회복 시도";
            if(h.Delta>0) return h.To<0?"적 회복!":h.From==h.To?"자가 회복":"회복";
            if(h.From<0 && h.To<0 && h.Delta<0 && h.Order==0) return "자폭";
            if(h.Order==0 && h.Verb>=5 && h.Verb<5+Gestures.Length) return Gestures[h.Verb-5];
            return "일격";
        }

        // Use the unit that made this contact, even if the queue is now
        // aiming another twin. A missing unit stays a group, never the boss.
        // Quick matches and expeditions use different sprite sheets. Keep
        // their IDs disjoint on the live rail, the headline and the photo.
        static int QuickFace(int stage) => 4+NightCatalog.Stage.Length+stage;
        void EnemyFace(int face,float x,float y,float size,bool flip)
        {
            int stage=face-QuickFace(0);
            if(stage<0) {
                ui.Rival(face-4,x,y+size*.45f,size,size*.95f,flip);
                return;
            }
            int cell=stage==2?1:stage*2;
            string sheet=stage==2?"Plush":"Rivals";
            var pose=PoseFrame.At(sheet,cell);
            float unit=size/Mathf.Max(pose.Right-pose.Left,pose.Bottom-pose.Top);
            float foot=y+unit*(pose.Ground-(pose.Bottom+pose.Top)*.5f);
            ui.Actor(sheet,cell,x,foot,unit*PoseFrame.Cell,flip);
#if FESTIVAL_PROBE
            if(watchQuick) {
                CheckThat(ui.LastActorMatches(stage==2?"Plush":"Rivals",new[]{0,2,1}[stage],flip),
                    "quick portrait sheet and region "+stage);
                quickFaces|=1<<stage;
            }
#endif
        }

        int HitPortrait(int seat,int unit)
        {
            if(seat>=0) return game.Players[seat].Hero;
            if(!OnNight) return QuickFace(game.Stage);
            int enemy=Street?((uint)unit<Trip.Units?Trip.UnitArt(unit):-1):Trip.Enemy;
            return enemy<0?-1:enemy+4;
        }

        void HitFace(int face,float cx,float size,bool actor,bool happy,float bounce)
        {
            if(face<0) return;
            float cy=119-bounce,outer=size+2;
            ui.Oval(cx,cy,outer,outer,Ink);
            ui.Oval(cx,cy,size-4,size-4,face>=4?Milk:Colors[face]);
            if(face>=4) EnemyFace(face,cx,cy,size,actor);
            else ui.Portrait(happy,face,cx-size*.5f,cy-size*.5f,size,!actor);
        }

        string HitName(int seat,string name,bool pair)
        {
            if(seat<0) return name;
            // A duet has room for four characters per partner. Drop only
            // the space between the seat number and the crew member.
            if(network && name==fullName[seat] && name!=turnName[seat])
                return pair?(seat+1)+"P"+Roster.Names[nameHero[seat]]:turnName[seat];
            string label=name.Length>(pair?4:6) || network && RoleName(name)?smallName[seat]:name;
            return pair && label.Length>4?(seat+1)+"P "+name[0]:label;
        }

        // Drawn is a card picked *after* the first impact. Only Source can
        // identify the piece responsible for a later hit on the HP bars.
        int HitItem(Impact h)
        {
            if(!OnNight || h==null || h.Source<=0 || h.Tape>0 || h.Combo>0 || HasRibbon(h)) return -1;
            int code=h.Source-1;
            return code<C.MachineBase || NightRecipe.Is(code)?code:-1;
        }

        static string ItemKind(int code)
        {
            if(NightRecipe.Is(code)) return "메뉴";
            if(code>=C.SuitBase) return "세트";
            if(code>=C.FormBase) return "변형";
            int id=code%C.PerFamily;
            return id==0?"기질":id<=2?"무기":id<=5?"스킬":id<=8?"특성":id<=11?"장비":id==12?"궁극기":"유물";
        }

        void ImpactIcon(int code,float cx,float cy,float size,float pop=0)
        {
            float d=size*(1+.1f*pop);
            ui.Oval(cx,cy,d+3,d+3,Milk);
            ItemIcon(code,cx,cy,d,false,-7*pop);
        }

        void StrikeOwner(int from,int partner,string actor,bool happy,float pop)
        {
            bool duo=partner>=0;
            ui.Badge(350,88,834,62,Ink,11);
            ui.Box(358,94,252,50,Sun,8);
            HitFace(from,393,duo?44:49,true,happy,2*pop);
            if(duo) HitFace(partner,427,44,true,happy,2*pop);
            int left=duo?450:from>=0?422:372;
            ui.Words(actor,left,93,599-left,49,24,Ink);
        }

        void StrikeArrow(int tone,float pop)
        {
            for(int i=0;i<2;i++) {
                var p=new Vector2(853+13*i+4*pop,119);
                ui.Line(p+new Vector2(-9,-11),p,6,tone);
                ui.Line(p,p+new Vector2(-9,11),6,tone);
            }
        }

        static bool PinballMove(int cause) => cause==Technique.Basic || cause==Technique.Duet;

        bool WindingSpring => !Replay && game.Turn!=null && game.Spotlight && !game.Between &&
            game.Streak==0 && game.Turn.Step==TurnStep.Acting && PinballMove(game.Cause) &&
            !ClauseTicket.Is(game.Turn.Stub);

        // Keep the issuer in place until contact. The two flight ticks
        // belong to the last committed hit even if the next draw is ready.
        bool ShowPlunger(HitBeat beat,float wind)
        {
            var turn=game.Turn;
            if(turn==null || beat.Recap || ShowingHistory) return false;
            var h=beat.Hit;
            bool flying=h!=null && !beat.Landed;
            if(flying) {
                if(h.Focus!=1 || h.Order!=0 || !PinballMove(h.Cause) || ClauseTicket.Is(turn.Stub)) return false;
            } else if(!WindingSpring) return false;
            int cause=flying?h.Cause:game.Cause;

            int seat=flying?h.From:game.Actor;
            int mate=flying?h.Partner:game.Partner;
            int verb=flying?h.Verb:game.Verb;
            int unit=Street && seat<0?(flying?Trip.Pack.Trail[beat.Index].By:Trip.Pack.Acting):-1;
            int from=HitPortrait(seat,unit),partner=mate<0?-1:HitPortrait(mate,-1);
            string name=Street && seat<0?(unit>=0?StreetTarget(unit):"적 무리"):NameOf(seat);
            string actor=HitName(seat,name,mate>=0);
            if(mate>=0) actor+=" + "+HitName(mate,NameOf(mate),true);
            string move=mate>=0?"합동기!":(flying?h.Double:game.Double)?DoubleLabel(seat,turn.Stub):
                seat>=0 && verb>=5 && verb<5+Gestures.Length?Gestures[verb-5]:Technique.Name(cause);
            float left=flying?-beat.Age:Mathf.Max(0,wind)+HitBeat.Flight;
            float phase=feedback==2?DuoArt.PinballPhase(left,Street):.45f;
            StrikeOwner(from,partner,actor,true,0);
#if FESTIVAL_PROBE
            plungerOwner=ui.LastDropText;
            plungerTime=phase;
            if(network && room!=null && room.Playing && screenView==null) {
                CheckThat(visibleTurn.Receiver< -1 && visibleTurn.Actor==seat,"room pinball stays hidden");
                roomPlungers++;
            }
#endif
            ui.Words(move,613,89,228,30,22,Milk);
#if FESTIVAL_PROBE
            plungerAction=ui.LastDropText;
#endif
            ui.Words(MaskTicket.Is(turn.Stub)?"동작 준비 중":"대상 추첨 중",613,117,228,28,20,Aqua);
            StrikeArrow(Slate,0);
            ui.Plunger(phase);
            ui.Words("?",1121,92,34,51,33,Ink);
            return true;
        }

        void HitHeadline(HitBeat beat)
        {
            var h=beat.Hit;
            var trail=Street?Trip.Pack.Trail[beat.Index]:default;
            int mate=HitBeat.PartnerOf(game,h);
            bool final=h.Cause==Technique.Overtime,duo=!final && mate>=0;
            int from=final?-1:HitPortrait(h.From,trail.By);
            int partner=duo?HitPortrait(mate,-1):-1;
            int target=HitPortrait(h.To,trail.To);
            string actor=final?(BlackTicket.Ends(game.Turn?.Stub??0)?
                TurnTable.Name(game,game.Turn.Stub):"무작위 판정"):HitName(h.From,SideName(h,true),duo);
            if(duo) actor+=" + "+HitName(mate,NameOf(mate),true);
            string action=PlayName(h);
            bool multi=Street && trail.Spill!=0;
            // On the street only the struck unit's meter describes a single
            // self-hit. A spread still needs its target count and total.
            bool enemy=h.To<0;
            bool unit=enemy && Street && !multi && trail.To>=0 && trail.By==trail.To;
            // Non-basic hits can also strike their sender. When a single HP
            // pool really lost exactly this amount, show its change in place
            // of repeating the name (including during the last replay).
            bool self=h.From==h.To && !duo && !final && h.Delta<0 && h.Aid==0 &&
                (enemy?(!Street || unit):HitBeat.TeamDelta(game,h)==h.Delta);
            int after=unit?Trip.Pack.Life[trail.To]:enemy?beat.Enemy:beat.Team;
            string to=self?(unit?"체력 ":enemy?"적 ":"팀 ")+(after-h.Delta)+" → "+after:
                HitName(h.To,StrikeTarget(h),false);
            bool full=h.Delta==0 && ContactSignal(h)==FloorSignal.Full;
            string value=full?"체력 가득":Cancelled(h) && h.Delta==0?"0":OnNight?StrikeValue(h):Roster.Change(h);
            if(multi) value="총 "+value;
            string warning=h.To<0 && h.Delta>0?"적 회복":h.Blunder?h.From==h.To && h.Partner<0?"자폭":"오발":null;
            int item=HitItem(h);
            string note=h.Order>0?(h.Order+1)+"연쇄":"";
            if(item>=0 && h.Order>0 && warning==null) note+="  ·  "+ItemKind(item);
            if(warning!=null && action!="적 회복!" && !action.EndsWith(warning,System.StringComparison.Ordinal))
                note+=(note==""?"":"   ")+warning+"!";
            if(h.Aid>0) note=(warning!=null?warning+"  ":h.Order>0?(h.Order+1)+"연쇄  ":"")+"선회복 +"+h.Aid;
            int tone=ResultInk(h);
            float pop=feedback==2?Hop((beat.Age-HitBeat.Flight)/6f):0;
            StrikeOwner(from,partner,actor,!h.Blunder,pop);
#if FESTIVAL_PROBE
            WatchHit(0,actor);
#endif
            int text=warning!=null?Coral:h.Order>0?Sun:White;
            bool split=note!="";
            int move=MoveArt(h);
            bool seal=SealHit(h);
            int pad=move>=0 || item>=0 || seal?52:0;
            if(move>=0) RivalSeal(move,642,119,44+6*pop,-9*pop);
            else if(item>=0) ImpactIcon(item,642,119,40,pop);
            else if(seal) {
                ui.Seal(h.Cause,new Vector2(642,119),42+4*pop,-8*pop);
#if FESTIVAL_PROBE
                headlineSeal=h.Cause;
#endif
            }
            ui.Words(action,613+pad,split?90:93,228-pad,split?29:49,split?22:24,split?White:text);
#if FESTIVAL_PROBE
            WatchHit(1,action);
#endif
            if(split) {
                bool alarm=warning!=null && h.Order==0 && h.Aid==0;
                if(alarm) ui.Box(639+pad,117,176-pad,28,Coral,6);
                ui.Words(note,613+pad,alarm?115:117,228-pad,alarm?31:27,alarm?23:20,alarm?Ink:text);
#if FESTIVAL_PROBE
                WatchHit(2,note);
#endif
            }
            StrikeArrow(tone,pop);
            ui.Box(881,94,295,50,tone,9);
            HitFace(target,915,49,false,h.Delta>=0,4*pop);
            int digits=full?108:value.Length>=4?81:62;
            int right=target<0?895:942;
            ui.Words(to,right,93,1162-right-digits,49,23,Ink);
#if FESTIVAL_PROBE
            WatchHit(3,to);
#endif
            ui.Words(value,1165-digits,92,digits,51,full?23:29,Ink);
#if FESTIVAL_PROBE
            WatchHit(4,value);
            watchedFrom=from; watchedPartner=partner; watchedTarget=target; watchedItem=item;
            if(!split) hitText[2]=null;
#endif
            if(h.Tape>0) TapeHeadline(beat);
            else if(HasRibbon(h)) RibbonHeadline(h);
            else if(HasTram(h)) TransferHeadline(h);
            else if(HasPair(h)) PairHeadline(beat);
#if FESTIVAL_PROBE
            headlineShown=h;
#endif
        }
    }
}
