using System.Net.WebSockets;
using FestivalRelay;
using Sillyeok;

if(args.Contains("--friends")) {
    await InternetGame.Run();
    return;
}

var builder=WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
if(string.IsNullOrEmpty(builder.Configuration["urls"])) builder.WebHost.UseUrls("http://"+Wire.Local);
builder.WebHost.ConfigureKestrel(options=>{
    options.Limits.MaxConcurrentConnections=320;
    options.Limits.MaxConcurrentUpgradedConnections=256;
});
var app=builder.Build();
var rooms=new Rooms();
bool temporary=args.Contains("--temporary");
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval=TimeSpan.FromSeconds(10) });
app.MapGet("/health",()=>Wire.Health);
app.Map(Wire.Path,async ctx=>{
    if(!ctx.WebSockets.IsWebSocketRequest || ctx.Request.Headers.ContainsKey("Origin")) {
        ctx.Response.StatusCode=400;
        return;
    }
    using var socket=await ctx.WebSockets.AcceptWebSocketAsync();
    using var life=CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted,app.Lifetime.ApplicationStopping);
    // This signal belongs to this connection, not the seat after a resume.
    using var launch=new SemaphoreSlim(0,1);
    Rooms.Client client=null;
    long session=0;
    try {
        life.CancelAfter(TimeSpan.FromSeconds(8));
        var hello=await Read(socket,life.Token);
        var info=rooms.Enter(hello,launch);
        if(info.error!=null) {
            await Send(socket,Wire.Encode(new Report { Protocol=Wire.Protocol,Error=info.error }),life.Token);
            return;
        }
        client=info.player;
        session=info.id;
        life.CancelAfter(Timeout.Infinite);
        async Task Transmit() {
            var peer=new Peer(client,session);
            while(!life.IsCancellationRequested) {
                string snapshot=peer.Snapshot(rooms);
                if(snapshot==null) return;
                if(snapshot.Length>0) await Send(socket,snapshot,life.Token);
                await launch.WaitAsync(75,life.Token);
            }
        }
        async Task Listen() {
            while(!life.IsCancellationRequested) {
                var cmd=await Read(socket,life.Token);
                if(cmd==null || !rooms.Receive(client,session,cmd)) return;
            }
        }
        Task send=Transmit(),receive=Listen();
        await Task.WhenAny(send,receive);
        life.Cancel();
        await Task.WhenAll(send,receive);
    } catch(Exception ex) when(ex is OperationCanceledException or WebSocketException or IOException or
        System.Text.Json.JsonException or ArgumentException or ObjectDisposedException) {
        // One peer can close a connection at any point in a draw.
    } finally {
        rooms.Exit(client,session);
        life.Cancel();
    }
});
var loop=RunClock();
Console.WriteLine("실력겜 중계소 · 방 코드로 2~4명 · "+builder.Configuration["urls"]);
await app.RunAsync();
await loop;

async Task RunClock()
{
    using var clock=new PeriodicTimer(TimeSpan.FromMilliseconds(1000/Frame.Rate));
    int empty=0;
    try {
        while(await clock.WaitForNextTickAsync(app.Lifetime.ApplicationStopping)) {
            rooms.Tick();
            if(!temporary) continue;
            empty=rooms.Count==0?empty+1:0;
            if(empty>Frame.Rate*90) app.Lifetime.StopApplication();
        }
    } catch(OperationCanceledException) { }
}

static Task Send(WebSocket socket,string message,CancellationToken ct) =>
    socket.SendAsync(new ArraySegment<byte>(Wire.Utf8.GetBytes(message)),WebSocketMessageType.Text,true,ct);

static async Task<Request> Read(WebSocket socket,CancellationToken ct)
{
    byte[] bytes=new byte[1024];
    int offset=0;
    while(offset<bytes.Length) {
        var part=await socket.ReceiveAsync(new ArraySegment<byte>(bytes,offset,bytes.Length-offset),ct);
        if(part.MessageType!=WebSocketMessageType.Text) return null;
        offset+=part.Count;
        if(part.EndOfMessage) return Wire.Decode<Request>(Wire.Utf8.GetString(bytes,0,offset));
    }
    return null;
}
