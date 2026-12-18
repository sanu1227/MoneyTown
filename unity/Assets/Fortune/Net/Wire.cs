using System;
using System.Text;

namespace Sillyeok
{
    [Serializable]
    public sealed class Request
    {
        public string Op, Code, Ticket, Name;
        public int Hero, Value, Protocol;
    }

    [Serializable]
    public sealed class Seat
    {
        public string Name;
        public int Hero;
        // Zero = no request. Otherwise a 1-based hero number requested for a trade.
        public int Want;
        public bool Online, Ready;
    }

    [Serializable]
    public sealed class Report
    {
        public string Code, Ticket, Error;
        public int Self, Run, Protocol;
        public bool Playing, Retry;
        public Seat[] Seats;
        public Frame State;

        static bool ValidHit(Impact h,Frame s)
        {
            return h!=null && h.From>=-1 && h.From<s.Count && h.To>=-1 && h.To<s.Count &&
                h.Order>=0 && h.Order<=3 && (h.Order==0 || (h.Cause>=0 && h.Cause<Roster.Seals.Length)) &&
                h.At>=0 && h.At<=s.Now && h.Cause>=-1 && h.Cause<=6 && h.Delta>=-80 && h.Delta<=80 &&
                h.Verb>=0 && h.Verb<=8 && (!h.Double || h.Cause==-1);
        }

        static bool ValidMoment(Moment m,int stage,Frame s)
        {
            if(m==null || m.Stage!=stage || m.Rule<0 || m.Rule>4 || m.MaxEnemy!=(stage==0?6:stage==1?8:12)*s.Count ||
                m.Hits==null || m.Hits.Count<1 || m.Hits.Count>4 || m.Feet==null || m.Feet.Count!=s.Count*2*m.Hits.Count ||
                m.Team<0 || m.Team>s.MaxTeam || m.Enemy<0 || m.Enemy>m.MaxEnemy) return false;
            int hp=m.Team,boss=m.Enemy;
            for(int i=m.Hits.Count-1;i>=0;i--) {
                var h=m.Hits[i];
                if(!ValidHit(h,s) || h.Order!=i) return false;
                if(i+1<m.Hits.Count && (h.Root!=m.Hits[i+1].Root || h.At>=m.Hits[i+1].At)) return false;
                if(h.To<0) boss-=h.Delta;
                else hp-=h.Delta;
                if(hp<=0 || hp>s.MaxTeam || boss<=0 || boss>m.MaxEnemy) return false;
            }
            for(int i=0;i<m.Feet.Count;i+=2)
                if(!Ring.Contains(m.Feet[i],m.Feet[i+1],m.Stage)) return false;
            return true;
        }

        public bool IsValid()
        {
            if(Protocol!=Wire.Protocol || !string.IsNullOrEmpty(Error)) return false;
            if((!Wire.IsCode(Code) && !Wire.IsInvite(Code)) || string.IsNullOrEmpty(Ticket) || Ticket.Length!=32 ||
                Seats==null || Seats.Length<1 || Seats.Length>4 ||
                Self<0 || Self>=Seats.Length) return false;
            int occupied=0;
            for(int i=0;i<Seats.Length;i++) {
                var p=Seats[i];
                if(p==null || p.Hero<0 || p.Hero>3 || p.Want<0 || p.Want>4 || p.Want==p.Hero+1 ||
                   !Wire.IsName(p.Name) || (occupied&(1<<p.Hero))!=0) return false;
                occupied|=1<<p.Hero;
            }
            if(!Playing) return true;
            var s=State;
            if(s==null || s.Players==null || s.Count!=Seats.Length || s.Count<2 || s.Stage<0 || s.Stage>2 ||
               s.Rule<0 || s.Rule>4 || s.Actor< -1 || s.Actor>=s.Count || s.Cause< -1 || s.Cause>6 ||
               s.Hits==null || s.Hits.Count>12 || s.MaxTeam!=20*s.Count || s.MaxEnemy<=0 || s.MaxEnemy>48 || (uint)s.Phase>3 ||
               s.Team<0 || s.Team>s.MaxTeam || s.Enemy<0 || s.Enemy>s.MaxEnemy || s.Since<0 || s.Since>s.Now ||
               ((s.Phase==Phase.Replay || s.Phase==Phase.Result) && s.Hits.Count==0) ||
               s.Favorite< -1 || s.Favorite>=s.Count || s.Verb<0 || s.Verb>8) return false;
            for(int i=0;i<s.Count;i++) {
                var p=s.Players[i];
                if(p==null || p.Hero!=Seats[i].Hero || p.LastSeal<0 || p.LastSeal>5 ||
                   p.Cheer<0 || p.Cheer>Roster.Cheers.Length || p.CheerAt<0 || p.CheerAt>s.Now ||
                   p.Verb<0 || p.Verb>8 || p.X<0 || p.X>1600 || p.Y<0 || p.Y>900 ||
                   p.StartX<0 || p.StartX>1600 || p.StartY<0 || p.StartY>900) return false;
            }
            foreach(var h in s.Hits) if(!ValidHit(h,s)) return false;
            if(s.Phase==Phase.Result) {
                if(s.Star<0 || s.Star>=s.Count || s.Prize< -1 || s.Prize>=Roster.Awards.Length ||
                    s.Moments==null || s.Moments.Count!=s.Stage+1) return false;
                for(int i=0;i<s.Moments.Count;i++) if(!ValidMoment(s.Moments[i],i,s)) return false;
            }
            return true;
        }
    }

    public static class Wire
    {
        public const int Port=17627;
        // Missing on pre-highlight clients. Never default a deserialized request to this value.
        public const int Protocol=2;
        public const string Health="silryeok-room-v2";
        public const string VersionError="게임과 중계소 버전이 달라. 모두 같은 압축본을 풀고 새 중계소로 접속해 줘.";
        public const string Path="/festival";
        public const string Local="127.0.0.1:17627";
        public const string Alphabet="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public const int InviteLength=12;
        public static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        public static bool IsInvite(string key)
        {
            if(key==null || key.Length!=InviteLength) return false;
            foreach(char ch in key) if(Alphabet.IndexOf(ch)<0) return false;
            return true;
        }

        public static bool ReadInvite(string input,out string code)
        {
            code="";
            if(string.IsNullOrEmpty(input) || input.Length>48) return false;
            var result=new StringBuilder(InviteLength);
            foreach(char c in input) {
                if(c=='-' || char.IsWhiteSpace(c)) continue;
                if(c>127 || result.Length>=InviteLength) return false;
                result.Append(char.ToUpperInvariant(c));
            }
            if(!IsInvite(result.ToString())) return false;
            code=result.ToString();
            return true;
        }

        public static string ShowInvite(string code)
        {
            if(string.IsNullOrEmpty(code)) return "";
            if(code.Length>8) code=code.Insert(8,"-");
            return code.Length>4 ? code.Insert(4,"-") : code;
        }

        public static bool IsCode(string key)
        {
            if(key==null || key.Length!=6) return false;
            foreach(char ch in key) if(Alphabet.IndexOf(char.ToUpperInvariant(ch))<0) return false;
            return true;
        }
        public static bool IsName(string name)
        {
            if(string.IsNullOrEmpty(name) || name.Length>10) return false;
            foreach(char ch in name) if(!char.IsLetterOrDigit(ch) && ch!='_' && ch!='-') return false;
            return true;
        }

        public static bool TryAddress(string text,out Uri endpoint)
        {
            endpoint=null;
            if(string.IsNullOrWhiteSpace(text) || text.Length>164) return false;
            text=text.Trim();
            if(text.IndexOf("://",StringComparison.Ordinal)<0) text="ws://"+text;
            if(!Uri.TryCreate(text,UriKind.Absolute,out var uri) || (uri.Scheme!="ws" && uri.Scheme!="wss") ||
                uri.UserInfo!="" || uri.Fragment!="" || uri.Query!="" ||
                (uri.AbsolutePath!="/" && uri.AbsolutePath!=Path) || uri.Port==0) return false;
            var address=new UriBuilder(uri) {Path=Path};
            if(uri.IsDefaultPort && uri.Scheme=="ws" && !uri.Authority.Contains(":")) address.Port=Port;
            endpoint=address.Uri;
            return true;
        }

        public static string Encode<T>(T packet)
        {
#if UNITY_5_3_OR_NEWER
            return UnityEngine.JsonUtility.ToJson(packet);
#else
            return System.Text.Json.JsonSerializer.Serialize(packet,Options);
#endif
        }
        public static T Decode<T>(string data)
        {
#if UNITY_5_3_OR_NEWER
            return UnityEngine.JsonUtility.FromJson<T>(data);
#else
            return System.Text.Json.JsonSerializer.Deserialize<T>(data,Options);
#endif
        }
#if !UNITY_5_3_OR_NEWER
        static readonly System.Text.Json.JsonSerializerOptions Options=new System.Text.Json.JsonSerializerOptions {
            IncludeFields=true,IgnoreReadOnlyProperties=true
        };
#endif
    }
}
