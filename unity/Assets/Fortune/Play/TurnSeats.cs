using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool revealHands;
        static readonly string[] SeatResultIds={"turnSeatResult0","turnSeatResult1","turnSeatResult2","turnSeatResult3"};
        int resultTurn=-1,seatLinks;

        // A player's strip stays put when the acting order is shuffled.
        // Only the rail above it follows the current chain.
        void TurnFriend(HitBeat beat,TurnReadout readout,int i,bool linked)
        {
            var t=game.Turn;
            int hero=game.Players[i].Hero;
            int ally=readout.Team(i),foe=readout.Foe(i),count=readout.Hits(i);
            float step=1230f/game.Count,x=364+step*i;
            if(t.Picking && turnJournal.Pinned && CanReview) {
                PictureSeat(i,hero,x,step);
                return;
            }
            bool receipt=count>0 && (!t.Picking || showHands && !revealHands);
            // A portrait still opens the pass. Only link a total when the
            // journal can show every hit in that person's own action.
            bool linkResult=t.Picking && receipt && CanReview && count==t.Hits[i+1] &&
                turnJournal.StartOf(game,i,count)>=0;
            bool passHot=OnNight && Area("nightSeat"+i,x,805,linkResult?91:step-6,91);
            if(passHot && t.Picking) hoveredHand=i;
            bool resultHot=false;
            if(linkResult) {
                seatLinks|=1<<i;
                float inset=OnNight?91:0;
                resultHot=Area(SeatResultIds[i],x+inset,805,step-inset-6,91) && focusMouse;
            }
            bool hot=passHot || resultHot;
            bool live=readout.Owner==i;
            bool assist=!live && readout.Position>=0 && beat.Caption && beat.Hit.At>=t.At &&
                readout.Active(i);
            bool hand=t.Picking && OnNight && !receipt;
            int accent=Colors[hero],paper=hot?Milk:live?Indigo:Ink;
            bool teach=i==me && receiptTip && receipt && t.Picking;
            if(teach) {
                ui.Box(x-2,803,step-3,96,Sun,6);
                if(!hot) paper=Indigo;
#if FESTIVAL_PROBE
                lessonFrame=i;
#endif
            }
            ui.Box(x,806,step-7,89,paper,6);
            ui.Box(x+4,810,7,79,accent,2);
            // Keep the surprise on their face while the rest of the team goes.
            float up=feedback==0 || !live || !beat.Receipt?0:4*Hop(Mathf.Clamp01(beat.Age/7));
            if(linked) {
                ui.Oval(x+52,851-up,78,78,Sun);
                ui.Oval(x+52,851-up,70,70,Ink);
#if FESTIVAL_PROBE
                linkedSeats|=1<<i;
#endif
            }
            ui.Oval(x+52,851-up,66,66,live?Sun:assist?Aqua:accent);
            ui.Portrait(!receipt || ally>=0 && foe<=0,hero,x+18,816-up,68,false);
            if(i==me) {
                ui.Box(x+13,867,34,25,Ink,3);
                ui.Box(x+15,869,30,21,Sun,3);
                ui.Words("나",x+17,866,26,26,16,Ink);
            }
            float left=x+94,width=step-113;
            // Before the first draw the only information shared by the crew
            // is who has locked in. Their gestures are still secret.
            bool first=IntroQuickPick(t) && !receipt;
            bool preview=first && i==me && t.Expanded && raisedTurn==t.Id && (uint)raisedCard<4;
            var card=OnNight && !t.Picking && readout.Position>=0 && receipt?LastCard(i,beat):null;
            bool duet=false;
            bool narrow=hand && game.Count==4 && C.Bits(Trip.Kits[i].Cards(Trip.Boss))==1;
            string status=OnNight && !first?SeatStatus(i,hot,live,card,narrow,ref duet):"";
            // Reveal everyone's replies together. Once the action starts,
            // only the visible owner speaks, never the next queued seat.
            bool waiting=!receipt && !live && !assist && (t.Step==TurnStep.Acting || t.Step==TurnStep.Landing);
            string tag=SeatRole(i,assist,beat,receipt);
            if(resultHot) {
                if(tag=="") tag="한 타씩 ›";
                else status="한 타씩 보기 ›";
            }
            string who=turnName[i];
            float tagWidth=tag.Length==0?0:Mathf.Min(width*.51f,Mathf.Max(54,tag.Length*17+8));
            float nameWidth=width-tagWidth-5;
            if(who.Length*18>nameWidth) who=smallName[i];
            bool singleLine=first && !preview || waiting && status=="";
            float row=singleLine?834:807;
            ui.Words(who,left,row,nameWidth,34,first?25:22,hot?Ink:i==me?Sun:White,Left);
            if(tagWidth>0) {
                bool ready=t.Picking && t.Chosen(i);
                int ink=hot?Indigo:ready?Ink:assist?Aqua:Slate;
                if(ready) ui.Box(left+width-tagWidth,row+4,tagWidth,26,hot?Sun:Aqua,5);
                ui.Words(tag,left+width-tagWidth,row+1,tagWidth,32,18,ink,ready?TextAnchor.MiddleCenter:Right);
#if FESTIVAL_PROBE
                seatRoles[i]=ui.LastDropText;
#endif
            }

            if(first) {
                if(preview) {
                    ui.Words("“"+Outtake.Boasts[raisedCard]+"”",left,842,width,42,23,Milk,Left);
#if FESTIVAL_PROBE
                    entryQuote=ui.LastDropText;
#endif
                }
#if FESTIVAL_PROBE
                introSeats|=1<<i;
                if(tag=="확정") readySeats|=1<<i;
#endif
                return;
            }

            if(card!=null) HandPin(card,x,beat,live);
            // An assist belongs to the initiator's total. Point back to that
            // seat instead of printing the same HP change on two portraits.
            string owner=assist?(readout.Owner<0?Street?"적 무리":"상대":smallName[readout.Owner])+" 차례":null;
            if(assist && receipt && !duet) status=owner;
            if(hand) {
                SeatHand(i,left,width,hot,status);
                return;
            }
            if(receipt) SeatTotals(left,width,i,ally,foe,count,hot,status!="");
            else if(!waiting) {
                var boast=assist?null:TurnBanter.Line(t,i);
                string line=assist?owner+"에 합류":t.Picking?Roster.Seals[game.Players[i].LastSeal]:
                    boast!=null?"“"+boast+"”":live?"공개 중":"순서 대기";
                ui.Words(line,left,840,width,status!=""?27:45,21,hot?Indigo:live?Aqua:Slate,Left);
#if FESTIVAL_PROBE
                if(boast!=null) seatBoasts[i]=ui.LastDropText;
#endif
            }
            if(status!="") {
                ui.Words(status,left,867,width+(card==null?0:9),27,18,hot?Indigo:duet?Sun:card!=null?Milk:Slate,Left);
#if FESTIVAL_PROBE
                if(card!=null) seatCardNotes[i]=ui.LastDropText;
#endif
            }
        }

        string SeatRole(int i,bool assist,HitBeat beat,bool receipt)
        {
            var t=game.Turn;
            if(t.Picking) {
                if(t.Chosen(i)) return "확정";
                if(i==me && OnNight && PreviewHandOpen && ShiftFree) return revealHands?"손패":"Shift 손패";
                return "";
            }
            if(assist) return visibleTurn.Partner==i?
                NightTune.Is(beat.Hit.Source-1)?"수리":"합동기":"연쇄";
            if(t.Step!=TurnStep.Showing && t.Star==i) {
                if(t.Stub==ClauseTicket.Captain) return "반장";
                if(SignalTicket.Is(t.Stub)) return "마이크";
            }
            if(t.StandIn==i+1 && !WaitingForFace) return "대역";
            return (t.TimedOut&(1<<i))!=0?"자동":receipt?"":Gestures[t.Picks[i]-5];
        }

        static string DrawNote(int code,int size) =>
            size>0?"뽑음 "+C.Label(code)+" "+DrawRate(size):"뽑음  "+C.Label(code);

        string SeatStatus(int i,bool hot,bool live,Impact card,bool narrow,ref bool duet)
        {
            var t=game.Turn;
            if(Trip.Tandems && !t.Picking && t.Step!=TurnStep.Showing) {
                var a=VisibleAct(Trip.Leg);
                if(a.Seen && a.Key==Trip.Key && a.At>=t.At && (a.Lead==i || a.Mate==i)) {
                    duet=true;
                    return (i==a.Lead?PairLabel(a):"짝꿍 "+smallName[a.Lead])+" · "+NightTandem.Outcomes[a.Result];
                }
            }
            if(!live && !hot && !t.Picking) return "";
            if(card!=null) {
                if(Trip.Transferred(card)) return "환승 · "+NightTransfer.Names[Trip.Transfer(i).Result];
                return DrawNote(card.Drawn-1,TurnJournal.OriginalOffer(game,card));
            }
            var line=StatLine(Trip.On(i));
            if(line.Length<=(narrow?6:game.Count==4?11:game.Count==3?17:28)) return line;
            // The badge stays single-line. The full list remains on the pass.
            int cut=line.IndexOf("  ",System.StringComparison.Ordinal);
            if(cut<0) return line;
            int rest=0;
            for(int j=cut;j<line.Length-1;j++) if(line[j]==' ' && line[j+1]==' ') rest++;
            string first=line.Substring(0,cut);
            return narrow?first.Replace("방어막","방어").Replace(" ","")+" +"+rest:first+" 외 "+rest+"개";
        }

        void SeatHand(int i,float left,float width,bool hot,string status)
        {
            var k=Trip.Kits[i];
            int mask=k.Cards(Trip.Boss),count=C.Bits(mask);
            bool single=count==1;
            float y=status==""?864:853,size=status==""?40:28,gap=status==""?42:35;
            int ink=hot?Indigo:Aqua;
            if(single) {
                int slot=(mask&1024)!=0?10:(mask&8)!=0?3:(mask&4)!=0?2:1;
                int code=k.CardCode(slot,Trip.Recipes);
                ui.Box(left,844,42,42,hot?Ink:Indigo,5);
                ui.Item(code,left+21,865,41);
                string line=C.Label(code);
                ui.Words(line,left+49,838,width-49,28,19,hot?Ink:Milk,Left);
#if FESTIVAL_PROBE
                seatDraws[i,0]=code;
                seatNames[i]=ui.LastDropText;
#endif
                ui.Words("100%",left+49,865,53,29,18,ink,Left);
#if FESTIVAL_PROBE
                seatRates[i]=ui.LastDropText;
#endif
                string hint=(mask&1024)!=0?"궁극기":status;
                if(hint!="") ui.Words(hint,left+105,865,width-105,29,17,hot?Indigo:(mask&1024)!=0?Sun:Slate,Right);
                return;
            }
            int j=0;
            for(int slot=1;slot<=3;slot++) if((mask&(1<<slot))!=0) {
                int code=k.CardCode(slot,Trip.Recipes);
                float x=left+gap*(j+.5f);
                ui.Box(x-size*.5f,y-size*.49f,size-1,size*.98f,hot?Ink:Indigo,4);
                ui.Item(code,x,y,size*.94f);
#if FESTIVAL_PROBE
                seatDraws[i,j]=code;
#endif
                j++;
            }
            float start=left+gap*count+5;
            ui.Words("각 "+DrawRate(count),start,y-16,left+width-start,32,20,ink,Left);
#if FESTIVAL_PROBE
            seatRates[i]=ui.LastDropText;
#endif
            if(status!="") ui.Words(status,left,867,width,27,18,hot?Indigo:Slate,Left);
        }

        void SeatTotals(float left,float width,int i,int team,int enemy,int hits,bool hot,bool hasStatus)
        {
            float y=hasStatus?852:863;
            float room=hits>1?width-43:width;
            if(hits>1) {
                ui.Box(left+width-39,y-13,39,27,hot?Indigo:0x393873,4);
                ui.Words(hits+"타",left+width-39,y-15,39,30,17,Milk);
            }
            if(team==0 && enemy==0) {
                SeatBalance(i,hits,left,y,room,hot);
                return;
            }
            bool split=team!=0 && enemy!=0;
            float unit=split?Mathf.Min(room*.5f,117):room;
            if(enemy!=0) SeatDelta(i,false,enemy,left,y,unit,hot);
            if(team!=0) SeatDelta(i,true,team,left+(split?unit:0),y,unit,hot);
        }

        void SeatBalance(int seat,int hits,float left,float y,float room,bool hot)
        {
            var line=TurnBalance.Read(turnJournal,game,seat,hits);
            int ink=hot?Indigo:Slate;
            float word=line.Paired?(line.Sides==3?47:28):room;
            ui.Words(line.Label,left,y-16,word,32,20,ink,Left);
#if FESTIVAL_PROBE
            seatReason[seat]=ui.LastDropText;
#endif
            if(!line.Paired) return;
            float width=Mathf.Min(63,(room-word)*.5f);
            for(int i=0;i<2;i++) {
                int value=i==0?line.First:line.Second;
                bool bad=(line.Sides==2)==(value>0);
                int color=line.Sides==3?ink:hot?(bad?0xa9163c:0x005972):bad?Coral:Aqua;
                ui.Words(i==0?line.Lead:line.Tail,left+word+i*width,y-16,width-2,32,22,color,Left);
#if FESTIVAL_PROBE
                seatOpposites[seat,i]=ui.LastDropText;
#endif
            }
        }

        void SeatDelta(int i,bool team,int value,float x,float y,float width,bool hot)
        {
            bool bad=team?value<0:value>0;
            int color=hot?(bad?0xa9163c:0x005972):bad?Coral:Aqua;
            ui.Words((team?"팀 ":"적 ")+Plus(value),x,y-16,width-2,32,25,color,Left);
#if FESTIVAL_PROBE
            seatAmounts[i,team?1:0]=ui.LastDropText;
#endif
        }
    }
}
