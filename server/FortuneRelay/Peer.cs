using Sillyeok;

namespace FestivalRelay;

// A separate stream per connection. The exact serialized report contains
// private seat and session data, so it cannot be shared even within a room.
internal sealed class Peer(Rooms.Client player,long id,bool patches=false)
{
    public readonly Rooms.Client Player=player;
    public readonly long Id=id;
    string last;
    long heartbeat;

    // null closes a superseded connection. The empty string keeps an unchanged
    // one open. A heartbeat covers long lobbies and finished matches.
    public string Snapshot(Rooms rooms)
    {
        string next=rooms.Snapshot(Player,Id);
        if(next==null) return null;
        long now=Environment.TickCount64;
        if(next==last && now<heartbeat) return "";
        heartbeat=now+1500;
        string message=patches?ReportStream.Pack(last,next):next;
        last=next;
        return message;
    }
}
