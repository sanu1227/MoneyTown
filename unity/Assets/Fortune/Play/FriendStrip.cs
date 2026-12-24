using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool showHands=true;
        int handCount;
        string HandsKey => ProfileKey("latest");
        readonly string[] smallName=new string[4];
        readonly string[] fullName=new string[4];
        readonly string[] turnName=new string[4];
        readonly int[] nameHero=new int[4];
        readonly string[] handChange=new string[4];
        readonly int[] handDelta=new int[4];

        void ShowResults(bool show)
        {
            if(showHands==show) return;
            showHands=show;
            if(!showHands) turnJournal.Pinned=false;
            PlayerPrefs.SetInt(HandsKey,showHands?1:0);
        }

        // Use the same slots and colours as the ring. Keep the two ends of a
        // long nickname. If they collide, attach the seat number to both.
        void ShortNames()
        {
            bool changed=handCount!=game.Count;
            for(int i=0;i<game.Count;i++)
                if(fullName[i]!=NameOf(i) || nameHero[i]!=game.Players[i].Hero) changed=true;
            if(!changed) return;
            handCount=game.Count;
            for(int i=0;i<game.Count;i++) fullName[i]=NameOf(i);
            CompactNames(fullName,smallName,handCount);
            // A room reserves the costume, not the nickname. Keep identity
            // tied to the seat even when the order changes or a duet misfires.
            for(int i=0;i<handCount;i++) {
                nameHero[i]=game.Players[i].Hero;
                string name=turnName[i]=fullName[i];
                for(int j=0;j<handCount;j++) {
                    if(i==j || fullName[j]!=name) continue;
                    turnName[i]=smallName[i]=(i+1)+"P "+Roster.Names[nameHero[i]];
                    break;
                }
            }
        }

        static bool RoleName(string name) =>
            name=="나" || name=="자기" || name=="상대" || System.Array.IndexOf(Roster.Beasts,name)>=0;

        // A player called "나" or "상대" is a person in the room, not a
        // pronoun in the recap. Exported comics keep the cast names instead.
        string SeatCaption(int seat,string rival)
        {
            string name=NameOf(seat);
            return network && seat>=0 && (RoleName(name) || name==rival)?(seat+1)+"P "+name:name;
        }

        static void CompactNames(string[] names,string[] labels,int count)
        {
            for(int i=0;i<count;i++) {
                var name=names[i];
                if(RoleName(name))
                    labels[i]=(i+1)+"P "+name[0];
                else if(count==2)
                    labels[i]=name.Length<=6?name:name.Substring(0,3)+"…"+name.Substring(name.Length-2);
                else labels[i]=name.Length<=4?name:name.Substring(0,2)+"…"+name[name.Length-1];
            }
            for(int i=0;i<count;i++) {
                string same=labels[i];
                for(int j=i+1;j<count;j++) {
                    if(same!=labels[j]) continue;
                    labels[i]=(i+1)+"P "+names[i][0];
                    labels[j]=(j+1)+"P "+names[j][0];
                }
            }
        }

        string HandName(int seat) => seat<0?NameOf(seat):seat==me?"나":smallName[seat];

        bool HandsVisible(HitBeat beat)
        {
            if(!showHands || coaching || ShowingHistory || !InFight) return false;
            for(int i=0;i<game.Count;i++)
                if(beat.LatestBy(game,i)!=null) return true;
            return false;
        }

        // A duet has one damage number. The supporting slot identifies the
        // other player until that player makes a newer move.
        void RecentHands(HitBeat beat,float tick)
        {
            ShortNames();
            bool pair=game.Count==2;
            for(int i=0;i<game.Count;i++) {
                var hit=beat.LatestBy(game,i);
                float x=25+(pair?0:(i%2)*235),y=817+(pair?i:i/2)*33;
                float w=pair?462:227;
                float label=pair?126:75;
                float resultWidth=pair?322:w;
                int color=Colors[game.Players[i].Hero];
                float age=hit==null?99:tick-hit.At-HitBeat.Flight;
                bool recent=age<18;
                ui.Box(x,y,w,30,recent?Indigo:Ink,4,.96f);
                ui.Box(x,y,6,30,color,2);
                if(recent) ui.Box(x+6,y,w-6,30,color,4,feedback==0?.17f:.32f-.2f*Smooth(age/16));
                ui.Words(HandName(i),x+9,y-1,label-9,32,19,i==me?Sun:White);
                if(hit==null) {
                    ui.Words("· · ·",x+label,y,w-label,30,19,Slate);
                    continue;
                }
                bool support=hit.Partner==i && beat.LatestBy(game,hit.From)==hit;
                bool duet=hit.Partner>=0;
                int tint=hit.Delta==0?Slate:hit.Blunder?0xff9b7b:hit.Delta>0?0xbaff60:Aqua;
                ui.Words(support?"+":"→",x+label,y-1,29,32,19,duet?Sun:Slate);
                float target=x+label+29;
                if(pair) {
                    string technique=support?"짝꿍":hit.Double?"더블":Technique.Name(hit.Cause);
                    ui.Words(technique,x+resultWidth+3,y-1,w-resultWidth-4,32,19,duet?Sun:Slate);
                }
                if(support) {
                    ui.Words(HandName(hit.From),target,y-1,resultWidth-label-79,32,19,Milk);
                    ui.Words("합!",x+resultWidth-48,y-1,44,32,18,Sun);
                    continue;
                }
                if(handChange[i]==null || handDelta[i]!=hit.Delta) {
                    handChange[i]=Roster.Change(hit);
                    handDelta[i]=hit.Delta;
                }
                ui.Words(hit.To==hit.From?"자기":HandName(hit.To),target,y-1,resultWidth-label-79,32,19,Milk);
                ui.Words(handChange[i],x+resultWidth-49,y-1,46,32,21,tint);
            }
            if(game.Count==3)
                ui.Words(historyHint,260,848,227,32,18,Slate);
        }
    }
}
