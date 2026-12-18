using Sillyeok;

namespace FestivalRelay;

public sealed partial class Rooms
{
    static void ReadOdds(Room r,Client sender,Request request)
    {
        var s=r.Session?.State;
        if(s==null || s.Phase!=Phase.Draw || request.Run!=r.Run || request.Value!=s.Stage) return;
        int seat=r.Clients.IndexOf(sender);
        if(seat<0) return;
        int bit=1<<seat;
        if(request.Op==Reading.Done) r.Readers.Confirmed|=bit;
        else if(request.Op==Reading.Undo) r.Readers.Confirmed&=~bit;
        else if(request.Op==Reading.Extend && !r.Readers.Used) {
            r.Readers.Reader=seat+1;
            r.Readers.Remaining=Reading.Extra;
            r.Readers.Confirmed&=~bit;
        }
    }

    static void AdvanceMatch(Room r)
    {
        if(r.Session==null) return;
        var s=r.Session.State;
        if(s.Phase==Phase.Draw) {
            // Don't extrapolate a vote from a lost connection. An idle player
            // still gets the usual timed start. Repeated requests cannot add time.
            if(r.Readers.Confirmed==(1<<s.Count)-1) {
                for(int t=Frame.IntroTicks-s.Age;t>0;t--) r.Session.Tick();
                r.Readers=default;
                return;
            }
            if(r.Readers.Remaining>0 && s.Age>=Reading.Settled) {
                r.Readers.Remaining--;
                return;
            }
        }
        r.Session.Tick();
        if(s.Phase!=Phase.Draw) r.Readers=default;
    }
}
