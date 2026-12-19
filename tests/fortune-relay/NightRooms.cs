using FestivalRelay;
using Sillyeok;

internal static class NightRooms
{
    static void Check(bool valid,string why)
    {
        if(!valid) throw new Exception("night room: "+why);
    }

    public static void Run()
    {
        int peak=0, snapshots=0;
        foreach(int size in new[]{2,3,4}) {
            uint state=837142u;
            var rooms=new Rooms(()=>unchecked(++state*2654435761u),size==3?"ABCDEF234567":null);
            var clients=new Rooms.Client[size];
            var ids=new long[size];
            var invite="";
            int run=0;
            Report View(int who=0) {
                string data=rooms.Snapshot(clients[who],ids[who]);
                peak=Math.Max(peak,Wire.Utf8.GetByteCount(data));
                var report=Wire.Decode<Report>(data);
                Check(report.IsValid() && report.Expedition && report.Self==who,"snapshot "+run+" "+report.State?.Phase);
                snapshots++;
                return report;
            }
            void Post(int who,string op,int value=0,int when=-1) {
                var cmd=new Request { Op=op,Value=value,Run=when<0?run:when,Ticket="stripped",Name="stripped" };
                var forward=cmd.GuestCommand();
                Check(forward!=null && forward.Ticket==null && forward.Name==null,"routing "+op);
                Check(rooms.Receive(clients[who],ids[who],forward),op);
            }
            for(int i=0;i<size;i++) {
                var entered=rooms.Enter(new Request { Op=i==0?"create":"join",Code=invite,Protocol=Wire.Protocol,
                    Name="직원"+i,Hero=i,SupportsLobby=true,SupportsStreets=true, Expedition=i==0,Shelf=1|(1<<i),Pin=i });
                Check(entered.error==null,"enter");
                clients[i]=entered.player; ids[i]=entered.id; invite=entered.player.Code;
                if(i==0) Check(rooms.Enter(new Request {Op="join",Protocol=Wire.Protocol,Code=invite}).error!=null,"old guest");
                Check(View(i).Seats[i].Pin==i,"badge");
            }
            Check(View().Shelf==(1<<size)-1,"shared shelf");
            for(int i=0;i<size;i++) Post(i,"ready",1);
            int zones=0;
            for(run=1;run<=5;run++) {
                var view=View(); var n=view.State.Night;
                Check(view.Playing && view.Run==run && n.Key==0,"start");
                if(run>1) Check((view.Shelf&16)!=0,"new unlock");
                foreach(int id in n.Zones) {
                    Check((zones&(1<<id))==0,"route repeat"); zones|=1<<id;
                }
                int ticks=0,lastKey=-1;
                bool opened=false,requested=false,resumed=false;
                while(true) {
                    Check(++ticks<80000,"clock");
                    view=View(); var s=view.State; n=s.Night;
                    if(s.Phase==Phase.Result) break;
                    if(s.Phase==Phase.Draw && lastKey!=n.Key) {
                        Post(0,Reading.Done,n.Key+1); Post(1,Reading.Done,n.Key,run-1);
                        Check(View().Readers.Count==0,"stale reader");
                        Post(0,Reading.Extend,n.Key);
                        Check(View().Readers.Used,"extra");
                        if(n.GiftRound) {
                            Post(0,"wish",2,run-1); Post(1,"wish",4);
                            Check(View().State.Night.Kits.All(k=>k.Wish==0),"invalid wishes");
                            Post(0,"wish",3);
                            Check(View(1).State.Night.Kits[0].Wish==3,"gift shown");
                            requested=true;
                        }
                        for(int i=0;i<size;i++) Post(i,Reading.Done,n.Key);
                        rooms.Tick();
                        Check(View().State.Phase==Phase.Fight,"ready skip");
                        lastKey=n.Key;
                    }
                    if(!resumed && n.Leg==2 && s.Phase==Phase.Fight) {
                        var saved=View(1);
                        rooms.Exit(clients[1],ids[1]);
                        for(int j=0;j<31;j++) rooms.Tick();
                        var request=new Request {Op="resume",Protocol=Wire.Protocol,Code=invite,Ticket=saved.Ticket};
                        Check(rooms.Enter(request).error!=null,"legacy resume");
                        request.SupportsStreets=true; request.SupportsLobby=true;
                        var back=rooms.Enter(request);
                        Check(back.error==null && back.player==clients[1] && back.id!=ids[1],"resume seat");
                        ids[1]=back.id;
                        Check(View(1).State.Night.Id==n.Id && View(1).State.Night.Zones.SequenceEqual(n.Zones),"resume route");
                        resumed=true;
                    }
                    if(n.GiftRound && s.Phase==Phase.Replay && !opened) {
                        int giver=n.Kits[0].Giver;
                        Post(giver,"unwrap",0,run-1);
                        Check(View().State.Night.Kits[0].Unwrapped==-1,"late unwrap");
                        Post(giver,"unwrap"); Post(giver,"unwrap");
                        int reward=View().State.Night.Kits[0].Unwrapped;
                        Check(n.Kits[0].Gifts.Contains(reward),"unwrap");
                        opened=true;
                    }
                    if(s.Phase==Phase.Fight) Post(0,"press",1+ticks%8);
                    for(int t=0;t<13;t++) rooms.Tick();
                }
                Check(requested && opened && resumed && n.Settled==6 && view.CanRegroup,"complete");
                var broken=View();
                broken.State.Night.Kits[0].Gifts[0]=-1;
                Check(!broken.IsValid(),"bad reply");
                Post(0,"inviteFilm",0);
                Check(View().Show==null,"quick film not allowed");
                for(int i=0;i<size;i++) {
                    var end=View(i);
                    Check(end.State.Night.Id==n.Id && end.State.Night.Victories==n.Victories,"result");
                    Post(i,"restock",17); Post(i,"next",run==5?2:1);
                }
            }
            Check(zones==(1<<30)-1 && !View().Playing && View().Code==invite,"regroup");
        }
        Check(peak<32768,"payload");
        Console.WriteLine($"NIGHT ROOMS PASS | 2-4 players × 5 runs, gift, rejoin, 30 zones, shared shelf, {snapshots} snapshots, peak {peak} B");
    }
}
