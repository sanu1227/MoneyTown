using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int litSeats,litReceiver;
#endif
        void TheatreShade(float tick)
        {
#if FESTIVAL_PROBE
            litSeats=0; litReceiver=-1;
#endif
            if(!TurnFight || ShowingHistory) return;
            var t=game.Turn;
            if(t.Step==TurnStep.None || t.Picking) return;
            float age=tick-t.At;
            // Hold the backdrop at a single level through a whole volley.
            // No flash between hits or changes to the speed of the round.
            float blend=t.Step==TurnStep.Spinning?Smooth(age/TurnTable.Spin):
                t.Step==TurnStep.Landing?1-Smooth(age/TurnTable.Landing):1;
            if(blend>0) ui.Box(-24,-20,1648,940,Ink,0,(feedback==0?.16f:.26f)*blend);
        }

        void LightParticipants(int source,int partner,int receiver)
        {
#if FESTIVAL_PROBE
            litReceiver=receiver;
#endif
            for(int i=0;i<game.Count+(Street?Trip.Units:1);i++) {
                int slot=i<game.Count?i:BossSlot+i-game.Count;
                ref var f=ref cast[slot];
                if(slot!=source && slot!=partner && slot!=receiver) {
                    if(f.Tint==White) f.Tint=feedback==0?0xe2e2ed:0xc3c2db;
                    continue;
                }
#if FESTIVAL_PROBE
                litSeats|=1<<slot;
#endif
                if(slot==receiver && slot!=source && slot!=partner || feedback==0) continue;
                float width=Mathf.Clamp(f.Size*1.83f,202,495);
                float height=Mathf.Clamp(f.Ground.y-90,195,536);
                float intensity=partner<0?.25f:.18f;
                ui.FootLight(f.Ground.x,f.Ground.y,width,height,intensity*(feedback==1?.6f:1));
                ui.Oval(f.Ground.x,f.Ground.y,width*.83f,width*.15f,Sun,0,.19f);
            }
        }
    }
}
