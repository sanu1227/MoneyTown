using System.IO.Compression;
using System.Text.Json;
using FestivalRelay;
using Sillyeok;

internal static class StreamChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException("room stream: "+reason);
    }

    static int Size(string data)
    {
        using var buffer=new MemoryStream();
        using(var compressor=new DeflateStream(buffer,CompressionLevel.Fastest,true))
            compressor.Write(Wire.Utf8.GetBytes(data));
        return (int)buffer.Length;
    }

    static void CheckOpeningSize()
    {
        var full=new JsonSerializerOptions { IncludeFields=true,IgnoreReadOnlyProperties=true };
        int peak=0,prior=0,count=0;
        foreach(string op in new[]{"create","join","resume"})
        foreach(bool internet in new[]{false,true})
        foreach(int hero in new[]{0,3}) {
            string code=op=="create"?null:internet?"ABCD2345WXYZ":"ABCD23";
            string ticket=op=="resume"?new string('a',32):null;
            var input=Request.Opening(op,code,ticket,"가나다라마바사아자차",hero);
            input.SupportsPatches=internet && op!="create";
            input.Shelf=31;
            input.Pin=16;
            input.Veteran=true;
            if(op=="create") {
                input.Expedition=true;
                input.Value=Request.RandomDifficulty;
                input.Waiver=true;
            }
            string legacy=JsonSerializer.Serialize(input,full);
            string data=Wire.Encode(input);
            int size=Wire.Utf8.GetByteCount(data);
            Check(size<=1024,"opening budget "+op+" "+size);
            Check(JsonSerializer.Serialize(Wire.Decode<Request>(data),full)==legacy,"opening fields "+op);
            Check(Wire.Encode(Wire.Decode<Request>(legacy))==data,"old opening accepted "+op);
            prior=Math.Max(prior,Wire.Utf8.GetByteCount(legacy));
            peak=Math.Max(peak,size);
            count++;
        }
        var cancel=Wire.Encode(new Request {Op="ready",Value=0,Run=1});
        Check(cancel.Contains("\"Value\":0"),"zero-valued vote still explicit");
        Console.WriteLine($"ROOM OPENING PASS | {count} requests, 10 Hangul, peak {prior} -> {peak} B, limit 1024");
    }

    public static void Bounds()
    {
        CheckOpeningSize();
        foreach(string action in new[]{"choose","ready","stamp","press","wish","unwrap","restock","react",
            "inviteFilm","joinFilm","exitFilm","cheerFilm",Reading.Done,Reading.Extend,Reading.Undo,"leave","next"})
        foreach(int option in new[]{0,1,7}) {
            var input=new Request { Op=action,Value=option,Run=41,Screen=28,SupportsPatches=true,Name="전송 제외" };
            string json=InternetGame.GuestInput(input);
            Check(json!=null && json.Length<100 && !json.Contains("Name") && !json.Contains("Ticket") &&
                Wire.Encode(input.GuestCommand())==Wire.Encode(Wire.Decode<Request>(json)),"compact command "+action);
        }
        Check(InternetGame.GuestInput(new Request { Op="create" })==null,"guest command filter");
        const string start="{\"hello\":1}";
        void Reject(string before,string data) {
            try { ReportStream.Read(before,data); }
            catch(JsonException) { return; }
            throw new InvalidOperationException("invalid patch accepted");
        }
        string body=new string('x',ReportStream.Max);
        Reject(null,"{\"delta\":0,\"text\":\"\"}");
        Reject(start,"{\"delta\":-1,\"text\":\"\"}");
        Reject(start,"{\"delta\":6,\"tail\":9,\"text\":\"\"}");
        Reject(start,"{\"delta\":1,\"tail\":-1,\"text\":\"\"}");
        Reject(start,"{\"delta\":1}");
        Reject(body,"{\"delta\":32768,\"text\":\"x\"}");
        Reject(body,"{\"delta\":32767,\"text\":\"한\"}");
        Reject(start,body+"x");
        string value="{\"stage\":1,\"name\":\"\\uD30C\\uB3C4\",\"kit\":\""+body[..1024]+"\"}";
        string patch=ReportStream.Pack(value,value);
        Check(patch.Length<80 && ReportStream.Read(value,patch)==value,"pulse");
        Check(ReportStream.Pack(null,value)==value && ReportStream.Read(null,value)==value,"fresh stream");
        foreach(string next in new[]{value.Replace("1,","200,"),value.Replace("\\uD30C","\\uD30C\\uD30C"),
                value.Replace("kit","kit2"),value[..700]+"\"}",start}) {
            Check(ReportStream.Read(value,ReportStream.Pack(value,next))==next,"splice");
        }
        Console.WriteLine("ROOM STREAM BOUNDS PASS | complete opening, unchanged pulse, alternate lengths, missing base and invalid ranges");
    }

    public static void Run()
    {
        const string invite="ABCD2345WXYZ";
        var rooms=new Rooms(()=>8555371u,invite);
        var clients=new Rooms.Client[4];
        var ids=new long[4];
        for(int i=0;i<4;i++) {
            var hello=Request.Opening(i==0?"create":"join",i==0?null:invite,null,"폐장조알바"+i,i);
            hello.Expedition=i==0;
            hello.Shelf=31;
            hello.Pin=i;
            hello.SupportsPatches=true;
            var entry=rooms.Enter(hello);
            Check(entry.error==null,"join");
            clients[i]=entry.player; ids[i]=entry.id;
            hello.Op="resume";
            hello.Ticket=Wire.Decode<Report>(rooms.Snapshot(clients[i],ids[i])).Ticket;
            hello.Name="가나다라마바사아자차";
            int size=Wire.Utf8.GetByteCount(Wire.Encode(hello));
            Check(size<=1024,"resume fits transport "+size);
        }
        for(int i=0;i<4;i++) Check(rooms.Receive(clients[i],ids[i],new Request {
            Op="ready", Value=1, Screen=Shift.Confirmation(0,false) }),"ready");
        var peer=new Peer(clients[1],ids[1],true);
        var older=new Peer(clients[2],ids[2]);
        string received=null;
        int count=0,peak=0,patches=0;
        long full=0,packed=0,last=0,lastFull=0;
        bool complete=false;
        for(int tick=0;tick<60000;tick+=2) {
            if(tick>0) { rooms.Tick(); rooms.Tick(); }
            string current=rooms.Snapshot(clients[1],ids[1]);
            var message=peer.Snapshot(rooms);
            var classic=older.Snapshot(rooms);
            if(message=="") { Check(received==current && classic=="","no missing change"); continue; }
            Check(message.Length>0 && classic==rooms.Snapshot(clients[2],ids[2]),"prior guest still receives full report");
            if(message!=current) patches++;
            Check(message.Length<=current.Length,"no expansion");
            received=ReportStream.Read(received,message);
            Check(received==current,"lossless on tick "+tick);
            count++;
            var report=Wire.Decode<Report>(received);
            Check(report.IsValid() && report.Playing && report.State.Night!=null,"frame "+tick);
            int raw=Size(current),sent=Size(message);
            full+=raw;
            packed+=sent;
            peak=Math.Max(peak,sent);
            if(report.State.Night.Key==23) { last+=sent; lastFull+=raw; }
            var state=report.State;
            if(state.Phase==Phase.Result) { complete=true; break; }
            bool draw=state.Phase==Phase.Draw && state.Age>=Reading.Settled;
            if(draw || state.Phase==Phase.Fight && state.Turn.Picking) {
                for(int i=0;i<4;i++) {
                    var command=draw?new Request {Op=Reading.Done,Value=state.RoundKey,Run=1}:
                        new Request {Op="stamp",Value=5+i,Screen=state.Turn.Id,Run=1};
                    Check(rooms.Receive(clients[i],ids[i],command),"vote or stamp");
                }
            }
        }
        Check(complete && lastFull>0,"complete expedition");
        Check(packed<full/3 && last<lastFull/3,"excess traffic");
        Console.WriteLine($"ROOM STREAM PASS | reports {count}, patches {patches}, deflate {full} -> {packed} B ({100.0*packed/full:F1}%), last {lastFull} -> {last} B ({100.0*last/lastFull:F1}%), peak {peak}");
    }
}
