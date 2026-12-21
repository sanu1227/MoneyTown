using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Swap the already revealed ordinary ticket for the landed actors.
        // Keep a pair inside one step, even when it includes the owner.
        void ChainRail(TurnChain trail,HitBeat beat)
        {
            var last=game.Hits[trail.First+trail.Count-1];
            bool solo=trail.RunLength(game,0)==trail.Count;
            bool combo=HitBeat.PartnerOf(game,last)>=0;
            string label=solo?(combo?"합동":trail.Count>1?"연속":"대신"):trail.Count+"연쇄";
            ui.Words(label,133,739,69,51,22,trail.HandedOff?Aqua:Sun,Left);
#if FESTIVAL_PROBE
            chainLabel=ui.LastDropText;
            chainLength=trail.Count;
            chainStart=trail.First;
            chainIcons=0;
            chainRight=0;
#endif
            float x=226;
            for(int i=0;i<trail.Count;) {
                int run=trail.RunLength(game,i),index=trail.First+i;
                var h=game.Hits[index];
                bool live=i+run==trail.Count;
                int ring=live?Sun:Slate;
                if(i>0) {
                    float at=x-31;
                    int ink=live?Aqua:Slate;
                    ui.Line(new Vector2(at-3,757),new Vector2(at+3,764),4,ink);
                    ui.Line(new Vector2(at+3,764),new Vector2(at-3,771),4,ink);
                }
                float pop=feedback==2 && live && beat.Landed && beat.Hit==last && beat.Age<6?
                    Hop(beat.Age/6f)*3:0;
                int mate=HitBeat.PartnerOf(game,h);
                bool together=mate>=0;
                int unit=Street?Trip.Pack.Trail[index].By:-1;
                int face=HitPortrait(h.From,unit);
                int partner=together?HitPortrait(mate,-1):-1;
                if(together && solo) {
                    ChainHead(face,x,764-pop,43,ring);
                    ui.Words("+",x+21,742,29,44,24,Aqua);
                    x+=70;
                    ChainHead(partner,x,764-pop,43,ring);
                } else if(together) {
                    ChainHead(face,x-8,757-pop,30,ring);
                    ChainHead(partner,x+8,771-pop,30,ring);
                } else ChainHead(face,x,764-pop,live?44:39,ring);
                if(solo && !together) {
                    string name=h.From>=0?smallName[h.From]:SideName(h,true);
                    ui.Words(name,x+27,741,128,45,21,Milk,Left);
                    x+=126;
                }
                if(run>1) {
                    ui.Box(x+25,748,43,32,live?Sun:Indigo,6);
                    ui.Words("×"+run,x+26,746,41,34,21,live?Ink:Milk);
                    x+=46;
                }
#if FESTIVAL_PROBE
                chainIcons++;
                chainRight=x+23;
                for(int step=i;step<i+run;step++) {
                    chainActors[step]=face;
                    chainPartners[step]=partner;
                }
#endif
                x+=61;
                i+=run;
            }
        }

        void ChainHead(int face,float x,float y,float diameter,int ring)
        {
            ui.Oval(x,y,diameter+4,diameter+4,Ink);
            ui.Oval(x,y,diameter+1,diameter+1,ring);
            ui.Oval(x,y,diameter-5,diameter-5,face<0?Indigo:face>=4?Milk:Colors[face]);
            float size=diameter-4;
            if(face<0) ui.Words("적",x-15,y-16,30,32,19,Milk);
            else if(face>=4) EnemyFace(face,x,y,size,true);
            else ui.Portrait(true,face,x-size*.5f,y-size*.5f,size,false);
        }
    }
}
