using Sillyeok;

namespace FestivalRelay;

// Commands operate inside Rooms' gate. Only room time and an opt-in mask
// change. Nothing on the shared gameplay frame is used for playback state.
public sealed partial class Rooms
{
    static void TickScreen(Room room)
    {
        var show=room.Show;
        if(show==null) return;
        show.Age++;
        if(show.Start<0?show.Age>=Screening.Wait:show.Age>=show.Start+show.Duration+Screening.Tail) {
            room.Show=null;
            return;
        }
        for(int i=0;i<show.Cheers.Length;i++)
            if(show.Cheers[i]!=0 && show.Age-show.Sent[i]>=Screening.CheerHold)
                show.Cheers[i]=show.Sent[i]=0;
    }

    static void LeaveScreen(Room room,int seat)
    {
        var show=room.Show;
        if(show==null || !show.Contains(seat)) return;
        show.Viewers&=~(1<<seat);
        show.Cheers[seat]=show.Sent[seat]=0;
        if(show.Viewers==0 || (!show.Started && (!show.Contains(show.Owner) ||
           (!show.Multiple && show.Age>=Screening.Wait)))) room.Show=null;
        else if(!show.Started && !show.Multiple) show.Start=-1;
    }

    void ScreenCommand(Room room,Client player,Request cmd)
    {
        if(!room.Finished || cmd.Run!=room.Run) return;
        int seat=room.Clients.IndexOf(player);
        var show=room.Show;
        if(cmd.Op=="inviteFilm") {
            if(show!=null || cmd.Screen!=0 || clock<player.NextInvite ||
                room.Clients.Count(c=>c.Public.Online)<2) return;
            if(Screening.IsFinish(cmd.Value) && !room.CanShareFinish) return;
            var clip=Screening.Resolve(room.Session.State,cmd.Value,out _,out _);
            if(clip==null) return;
            player.NextInvite=clock+Screening.OfferGap;
            player.Public.Ready=player.Public.Lobby=false;
            room.Show=new Screening {
                Id=++room.ScreenId,Owner=seat,Pick=cmd.Value,Viewers=1<<seat,
                Duration=Screening.Length(clip)
            };
            return;
        }
        if(show==null || cmd.Screen!=show.Id) return;
        if(cmd.Op=="joinFilm" && !show.Started) {
            show.Viewers|=1<<seat;
            player.Public.Ready=player.Public.Lobby=false;
            if(show.Start<0 && show.Multiple) show.Start=show.Age+Screening.CountIn;
        } else if(cmd.Op=="exitFilm") LeaveScreen(room,seat);
        else if(cmd.Op=="cheerFilm" && show.Started && show.Contains(seat) &&
            cmd.Value>=1 && cmd.Value<=Roster.Cheers.Length &&
            (show.Cheers[seat]==0 || show.Age-show.Sent[seat]>=Screening.CheerGap)) {
            show.Cheers[seat]=cmd.Value;
            show.Sent[seat]=show.Age;
        }
    }
}
