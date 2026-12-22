using System.Diagnostics;
using Sillyeok;

// A real local WebSocket room. Each client must see the same public
// gestures after the reveal, including the player who resumed mid-pick.
static class StampRooms
{
    public static async Task Run(Uri endpoint,int count)
    {
        // A legitimate instant finish can leave no third hand. Only that
        // case gets another room. A mismatch always fails immediately.
        for(int attempt=0;attempt<3;attempt++)
            if(await Play(endpoint,count)) return;
        throw new Exception($"Stamps {count}P: no full match with at least three hands");
    }

    static async Task<bool> Play(Uri endpoint,int count)
    {
        var seats=Enumerable.Range(0,count).ToArray();
        var sockets=new RoomLink[count];
        int turns=0,resumes=0,simultaneous=0,seen=0;
        string code=null;
        void Check(bool ok,string message) {
            if(!ok) throw new Exception($"Stamps {count}P hand {turns+1}: {message}");
        }
        RoomLink Open(int seat,string op,string ticket=null) =>
            new RoomLink(endpoint,Request.Opening(op,code,ticket,"매표소"+(seat+1),seat));

        async Task<Report> Read(int seat,Func<Report,bool> ready,string step)
        {
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<45000) {
                var link=sockets[seat];
                Check(!link.Closed,"unexpected disconnect on "+step);
                var raw=link.Take();
                if(raw!=null) {
                    var view=Wire.Decode<Report>(raw);
                    Check(view!=null && view.IsValid() && view.Self==seat &&
                        string.IsNullOrEmpty(view.Error),"invalid report on "+step);
                    if(ready(view)) return view;
                    Check(view.State?.Phase!=Phase.Result,"missed "+step);
                }
                await Task.Delay(15);
            }
            throw new TimeoutException($"Stamps {count}P, seat {seat}, hand {turns+1}: {step}");
        }
        Task<Report[]> All(Func<Report,bool> ready,string step) =>
            Task.WhenAll(seats.Select(i=>Read(i,ready,step)));

        try {
            foreach(int i in seats) {
                sockets[i]=Open(i,i==0?"create":"join");
                var arrived=await Read(i,v=>v.Seats.Length==i+1,"join");
                code??=arrived.Code;
                Check(arrived.Code==code,"one room");
            }
            await sockets[0].Command("pace",2);
            await All(v=>v.Seats.Length==count && v.Pace==2,"lobby");
            int approval=Shift.Confirmation(0,false,false,2);
            await Task.WhenAll(sockets.Select(link=>link.Command("ready",1,0,approval)));
            while(true) {
                var views=await All(v=>v.State?.Picking==true || v.State?.Phase==Phase.Result,"next hand");
                if(views[0].State.Phase==Phase.Result) {
                    string final=Wire.Encode(views[0].State);
                    Check(views.All(v=>Wire.Encode(v.State)==final),"different results");
                    break;
                }
                int run=views[0].Run,id=views[0].State.Turn.Id;
                Check(id==turns+1 && views.All(v=>v.Run==run && v.State.Picking &&
                    v.State.Turn.Id==id && v.State.Turn.Ready==0),"skipped or pre-filled hand");
                var before=views[0].State.Players.Select(p=>p.Inputs).ToArray();
                // Alternate distinct gestures with one unanimous selection.
                int[] picks=seats.Select(i=>turns%4==2?8:5+(i+turns)%4).ToArray();
                int first=turns==0?count-1:turns==1?0:-1;
                if(first>=0) {
                    await sockets[first].Command("stamp",picks[first],run,id);
                    bool Locked(Report v) => v.Run==run && v.State?.Picking==true &&
                        v.State.Turn.Id==id && v.State.Turn.Ready==1 && v.State.Turn.Chosen(first);
                    var locked=await All(Locked,"one locked");
                    sockets[first].Dispose();
                    sockets[first]=null;
                    await Read((first+1)%count,v=>!v.Seats[first].Online && Locked(v),"offline");
                    sockets[first]=Open(first,"resume",locked[first].Ticket);
                    await All(v=>v.Seats[first].Online && Locked(v),"same choice on return");
                    resumes++;
                    // A second click after rejoining must not overwrite the first.
                    await sockets[first].Command("stamp",5+(picks[first]-4)%4,run,id);
                } else simultaneous++;
                await Task.WhenAll(seats.Where(i=>i!=first).Select(i=>sockets[i].Command("stamp",picks[i],run,id)));
                var reveal=await All(v=>v.Run==run && v.State?.Turn?.Id==id && !v.State.Picking &&
                    v.State.Turn.Ready==count,"reveal");
                foreach(var view in reveal) {
                    var s=view.State;
                    Check(s.Turn.TimedOut==0 && s.Turn.Picks.SequenceEqual(picks),"wrong or automatic choice");
                    foreach(int i in seats) Check(s.Players[i].Inputs==before[i]+1,"not exactly one input");
                    seen+=count;
                }
                turns++;
            }
            if(turns<3) {
                Console.WriteLine($"Short match | {count}P hands={turns}");
                return false;
            }
            Check(simultaneous>0 && resumes==2,"exercise host, guest and simultaneous selection");
            Console.WriteLine($"STAMPS PASS | {count}P turns={turns} choices={count*turns} " +
                $"viewed={seen} simultaneous={simultaneous} resumes={resumes} ignoredRepeats={resumes}");
            return true;
        } finally {
            foreach(var socket in sockets) socket?.Dispose();
        }
    }
}
