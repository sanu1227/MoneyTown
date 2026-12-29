using System;
using System.Collections.Generic;
using System.Text;

namespace Sillyeok
{
    [Serializable]
    public sealed class Request
    {
        // Value is operation-specific. On create request a draw, on join or
        // resume signal that Ready can echo the policy. Reuse it to keep the 1 KiB
        // hello budget, including on Unity where false fields are serialized.
        public const int RandomDifficulty=1;
        public string Op, Code, Ticket, Name;
        public int Hero, Value, Protocol, Run, Screen;
        // Optional protocol-6 capability advertised with the first hello.
        // Current clients also send SupportsBlack. Older expedition relays require
        // SupportsStreets, so mixed versions decline in either direction.
        public bool SupportsLobby, SupportsPayback, SupportsStreets, SupportsTurns, SupportsBlack, SupportsGold, SupportsStunts, SupportsMix, SupportsSignals, SupportsCarry, SupportsTraffic, SupportsClauses, SupportsBands, SupportsTape, SupportsVisitors, SupportsHabits, SupportsPace, SupportsDetours, SupportsRecipes, SupportsMasks, SupportsRibbons, SupportsBooths, SupportsTransfers, SupportsTandems, SupportsBonuses, SupportsParades, SupportsRescues, SupportsDrinks, SupportsCharms, SupportsDodges, SupportsKicks, SupportsTunes, SupportsScratches, Party, Waiver, Expedition;
        public int Level;
        public int Shelf, Pin;
        public bool Veteran, SupportsFinish;
#if !UNITY_5_3_OR_NEWER
        // Only a relay that knows how to reconstruct reports can opt in.
        [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool SupportsPatches;
#endif

        // The game and transport budget checks must send the same capabilities.
        // SupportsPatches belongs to the relay, not the Unity player.
        public static Request Opening(string operation,string code,string ticket,string name,int hero) => new Request {
            Protocol=Wire.Protocol,Op=operation,Code=code,Ticket=ticket,Name=name,Hero=hero,
            SupportsLobby=true,SupportsPayback=true,SupportsTurns=true,SupportsBlack=true,SupportsFinish=true,
            SupportsGold=true,SupportsStunts=true,SupportsMix=true,SupportsSignals=true,
            SupportsCarry=true,SupportsTraffic=true,SupportsClauses=true,SupportsBands=true,
            SupportsTape=true,SupportsVisitors=true,SupportsHabits=true,SupportsPace=true,
            SupportsDetours=true,SupportsRecipes=true,SupportsMasks=true,SupportsRibbons=true,
            SupportsBooths=true,SupportsTransfers=true,SupportsTandems=true,SupportsBonuses=true,
            SupportsParades=true,SupportsRescues=true,SupportsDrinks=true,SupportsCharms=true,
            SupportsDodges=true,SupportsKicks=true,SupportsTunes=true,SupportsScratches=true
        };

        public static bool NightCommand(string op) => op=="wish" || op=="unwrap" || op=="restock";

        public static bool FilmCommand(string op) =>
            op=="inviteFilm" || op=="joinFilm" || op=="exitFilm" || op=="cheerFilm";

        // Once admitted, a remote guest only needs the command arguments.
        // Never forward a second hello, ticket or code as a gameplay action.
        public Request GuestCommand()
        {
            if(Op=="stamp" || Op=="ready" || FilmCommand(Op)) return new Request { Op=Op, Value=Value, Run=Run, Screen=Screen };
            if(Reading.IsCommand(Op) || NightCommand(Op) || Op=="next") return new Request { Op=Op, Value=Value, Run=Run };
            if(Op=="leave" || Op=="choose" || Op=="react" || Op=="press")
                return new Request { Op=Op, Value=Value };
            return null;
        }
    }

    [Serializable]
    public sealed class Seat
    {
        public string Name;
        public int Hero;
        // Zero = no request. Otherwise a 1-based hero number requested for a trade.
        public int Want;
        public bool Online, Ready, Lobby, Veteran;
        public int Pin;
    }

    [Serializable]
    public sealed class Report
    {
        public string Code, Ticket, Error;
        public int Self, Run, Protocol, ReturnSeconds;
        public bool Playing, Retry, CanRegroup, Expedition, CanShareFinish;
        public int Shelf, Level, Pace;
        public bool PaceRules, RandomLevel;
        public bool NewRules, GoldRules, StuntRules, MixRules, SignalRules, CarryRules, TrafficRules, ClauseRules, BandRules, TapeRules, VisitorRules, HabitRules, DetourRules, RecipeRules, MaskRules, RibbonRules, BoothRules, TransferRules, TandemRules, BonusRules, ParadeRules, RescueRules, DrinkRules, CharmRules, DodgeRules, KickRules, TuneRules, ScratchRules, Party, Waiver;
        public Seat[] Seats;
        public Frame State;
        public Reading Readers;
        // Unity JsonUtility can materialize a null inline class as an empty
        // object. Encode the optional screening as zero or one actual items.
        public Screening[] Screenings=Array.Empty<Screening>();
        public Screening Show => Screenings?.Length==1?Screenings[0]:null;

        static bool ValidAction(int stage,int count,int actor,int partner,int partnerVerb,int cause,int order,bool ticket)
        {
            if(actor< -1 || actor>=count || order<0 || order>3 || (ticket && cause!=Technique.Basic)) return false;
            if(cause==Technique.Duet) return order==0 && actor>=0 && partner>=0 && partner<count && actor!=partner &&
                (partnerVerb==0 || (partnerVerb>=5 && partnerVerb<=8));
            if(partner!=-1 || partnerVerb!=0) return false;
            if(Technique.IsSeal(cause)) return order>0 && actor>=0;
            if(cause==Technique.Pouch) return stage==2 && order==1 && actor>=0;
            if(cause==Technique.Payback) return stage==1 && order==1;
            if(cause==Technique.Basic) return order==0;
            if(actor!=-1) return false;
            switch(cause) {
                case Technique.Coin: return stage==0 && order==0;
                case Technique.Drum: return stage==1 && order==0;
                case Technique.Echo: return stage==1 && order==1;
                case Technique.Opener: case Technique.Bite: return stage==2 && order==0;
                case Technique.Bloom: return stage==2 && order==1;
                case Technique.Overtime: return order==0;
                default: return false;
            }
        }

        // An old root may have scrolled off the 12-impact live window. Full
        // highlight films and pending actions always have the root in scope.
        static bool ValidEvent(List<Impact> hits,int index,int rule,int actor,int cause,int order,SealCue cue)
        {
            if(cue==SealCue.None && cause!=Technique.Pouch && cause!=Technique.Payback) return true;
            int start=index-order;
            var root=start>=0 && start<hits.Count?hits[start]:null;
            if(start>=0 && (root==null || root.Order!=0)) return false;
            if(cause==Technique.Payback) {
                if(rule!=MarketRule.Payback || cue!=SealCue.None) return false;
                if(root!=null && (Technique.PaybackKind(root)==0 || root.To!=actor)) return false;
                if(index==hits.Count) return root!=null;
                var hit=hits[index];
                if(hit.Verb!=0 || (actor<0?hit.Delta<0:hit.Delta>=0) || Math.Abs(hit.Delta)>32) return false;
                return root==null || (hit.Root==root.Root && (hit.To<0 || hit.To==root.From) &&
                    (actor<0?hit.Delta<=root.Delta:hit.Delta>=root.Delta));
            }
            if(cause==Technique.Pouch)
                return rule==MarketRule.Pouch && cue==SealCue.None &&
                    (start<0 || root.Cause==Technique.Duet && root.Partner==actor);
            if(!Technique.IsSeal(cause)) return false;
            if(cue==SealCue.Guest)
                return MarketRule.Allowed(0,rule) && order==1 && (start<0 || root.Delta<0 && root.To==actor);
            if(cue!=SealCue.Twin || rule!=MarketRule.Twin || order<1 || order>2) return false;
            if(order==2 && index>0 && hits[index-1]?.Cue!=SealCue.Twin) return false;
            return start<0 || root.Cause==Technique.Duet && (order==1?root.From:root.Partner)==actor;
        }

        static bool ValidHit(List<Impact> hits,int index,Frame s,int stage,int rule)
        {
            var h=hits[index];
            return h!=null && h.Tape==0 && h.Drawn==0 && h.To>=-1 && h.To<s.Count && h.At>=0 && h.At<=s.Now &&
                h.Delta>=-80 && h.Delta<=80 && h.Verb>=0 && h.Verb<=8 &&
                h.ChargeBefore>=0 && h.ChargeBefore<=s.Capacity &&
                (h.Cause!=Technique.Duet || h.ChargeBefore==s.Capacity) &&
                (h.Cause!=Technique.Pouch || Math.Abs(h.Delta)<=Technique.PouchValue) &&
                ValidAction(stage,s.Count,h.From,h.Partner,h.PartnerVerb,h.Cause,h.Order,h.Double) &&
                (!Technique.IsSeal(h.Cause) || s.Players[h.From].Has(h.Cause)) &&
                (stage!=s.Stage || h.Cue==SealCue.None || h.From>=0 && s.Players[h.From].LastSeal==h.Cause) &&
                ValidEvent(hits,index,rule,h.From,h.Cause,h.Order,h.Cue);
        }

        // Local replays carry a cast, never a Report or an online session.
        // Bound the animation clock and audio ids before a saved film can run.
        public static bool ValidRecording(Moment scene,Fighter[] cast)
        {
            if(scene==null || (uint)scene.Stage>2 || cast==null || cast.Length<2 || cast.Length>4) return false;
            foreach(var p in cast)
                if(p==null || (uint)p.Hero>=Roster.Names.Length || !p.ValidSeals(scene.Stage)) return false;
            var view=new Frame {Stage=scene.Stage,Players=cast,MaxTeam=20*cast.Length,Now=Frame.Limit*6};
            if(!ValidMoment(scene,scene.Stage,view)) return false;
            foreach(var hit in scene.Hits)
                if(hit.Root<1 || hit.Root>hit.At || (uint)hit.Focus>1) return false;
            return true;
        }

        static bool ValidMoment(Moment m,int stage,Frame s)
        {
            if(m==null || m.Stage!=stage || !MarketRule.Allowed(stage,m.Rule) || m.MaxEnemy!=Technique.Health(stage,s.Count) ||
                m.Hits==null || m.Hits.Count<1 || m.Hits.Count>4 || m.Feet==null || m.Feet.Count!=s.Count*2*m.Hits.Count ||
                m.Team<0 || m.Team>s.MaxTeam || m.Enemy<0 || m.Enemy>m.MaxEnemy) return false;
            int hp=m.Team,boss=m.Enemy;
            for(int i=m.Hits.Count-1;i>=0;i--) {
                var h=m.Hits[i];
                if(!ValidHit(m.Hits,i,s,stage,m.Rule) || h.Order!=i) return false;
                if(i+1<m.Hits.Count && (h.Root!=m.Hits[i+1].Root || h.At>=m.Hits[i+1].At)) return false;
                if(h.Cause==Technique.Payback) {
                    int after=h.To<0?boss:hp;
                    int max=h.To<0?m.MaxEnemy:s.MaxTeam;
                    int raw=m.Hits[i-1].Delta;
                    if(after!=Math.Max(0,Math.Min(max,after-h.Delta+raw))) return false;
                }
                if(h.To<0) boss-=h.Delta;
                else hp-=h.Delta;
                if(hp<=0 || hp>s.MaxTeam || boss<=0 || boss>m.MaxEnemy) return false;
            }
            for(int i=0;i<m.Feet.Count;i+=2)
                if(!Ring.Contains(m.Feet[i],m.Feet[i+1],m.Stage)) return false;
            return true;
        }

        static bool ValidIncidents(Frame s)
        {
            if(s.Incidents==null || s.Incidents.Length==0) return true;
            if(s.Phase!=Phase.Result || s.Bingo==null || s.Bingo.Length!=Bingo.Count ||
               s.Incidents.Length>Bingo.Count) return false;
            int end=0;
            foreach(var clip in s.Incidents) {
                if(clip==null || clip.Stage<0 || clip.Stage>s.Stage || !ValidMoment(clip,clip.Stage,s) ||
                   clip.Hits[0].At<=end || clip.Hits[0].At==s.Moments[clip.Stage].Hits[0].At) return false;
                bool claimed=false;
                foreach(var stamp in s.Bingo) if(stamp.Find(clip)>=0) { claimed=true; break; }
                if(!claimed) return false;
                end=clip.Hits[clip.Hits.Count-1].At;
            }
            for(int i=0;i<Bingo.Count;i++)
                if(s.Bingo[i].At>0 && Bingo.Replay(s,i,out _)==null) return false;
            return true;
        }

        public bool IsValid()
        {
            if(Protocol!=Wire.Protocol || !string.IsNullOrEmpty(Error) || !Shift.Valid(Level) ||
                !BattlePace.Valid(Pace) || (Pace!=0 && !PaceRules) || (PaceRules && !GoldRules) ||
                Waiver && (Party || !ClauseRules) || ScratchRules && !TuneRules || TuneRules && !KickRules || KickRules && !DodgeRules || DodgeRules && !CharmRules || CharmRules && !DrinkRules || DrinkRules && !RescueRules || RescueRules && !ParadeRules || ParadeRules && !BonusRules || BonusRules && !TandemRules || TandemRules && !TransferRules || TransferRules && !BoothRules || BoothRules && !RibbonRules || RibbonRules && !MaskRules || MaskRules && !RecipeRules || RecipeRules && !DetourRules || DetourRules && !HabitRules || HabitRules && !VisitorRules || VisitorRules && !TapeRules || TapeRules && !BandRules || BandRules && !ClauseRules || ClauseRules && !TrafficRules || TrafficRules && !CarryRules || (Party || CarryRules) && !SignalRules || SignalRules && !MixRules || MixRules && !StuntRules || StuntRules && (!GoldRules || !Expedition) || ((Level!=0 || GoldRules) && !NewRules)) return false;
            if(Screenings==null || Screenings.Length>1 || (Screenings.Length==1 && Show==null)) return false;
            if((!Wire.IsCode(Code) && !Wire.IsInvite(Code)) || string.IsNullOrEmpty(Ticket) || Ticket.Length!=32 ||
                Seats==null || Seats.Length<1 || Seats.Length>4 ||
                Self<0 || Self>=Seats.Length) return false;
            if(CanRegroup && (!Playing || State?.Phase!=Phase.Result || Run<1)) return false;
            if(CanShareFinish && (!Playing || Expedition || State?.Phase!=Phase.Result || State.Turn==null)) return false;
            if(!CanShareFinish && Show!=null && Screening.IsFinish(Show.Pick)) return false;
            if(Expedition && ((uint)Shelf>31 || (Shelf&1)==0 || Show!=null)) return false;
            bool absent=false;
            int occupied=0;
            for(int i=0;i<Seats.Length;i++) {
                var p=Seats[i];
                if(p==null || (uint)p.Pin>16 || p.Hero<0 || p.Hero>3 || p.Want<0 || p.Want>4 || p.Want==p.Hero+1 ||
                   !Wire.IsName(p.Name) || (occupied&(1<<p.Hero))!=0) return false;
                if(p.Lobby && (!CanRegroup || !p.Online || p.Ready)) return false;
                if(!p.Online) absent=true;
                occupied|=1<<p.Hero;
            }
            if(ReturnSeconds!=0 && ((uint)ReturnSeconds>Wire.ReturnWindow || !absent || !Playing ||
               State?.Phase!=Phase.Result || !Wire.IsInvite(Code))) return false;
            if(!Readers.Valid(Playing?State:null,Seats)) return false;
            if(!Playing) return Show==null && (!RandomLevel || Level==0);
            var s=State;
            if(Level!=(s?.Turn?.Level??0) || (NewRules && s?.Turn?.Expanded!=true) ||
                GoldRules!=(s?.Turn?.Gold==true) || StuntRules!=(s?.Night?.Stunts==true) ||
                MixRules!=(s?.Night?.MixedGear==true) || SignalRules!=(s?.Night?.Signals==true) || CarryRules!=(s?.Night?.Carries==true) ||
                ScratchRules!=(s?.Night?.Scratches==true) || TuneRules!=(s?.Night?.Tunes==true) || KickRules!=(s?.Night?.Kicks==true) || DodgeRules!=(s?.Night?.Dodges==true) || CharmRules!=(s?.Night?.Charms==true) || DrinkRules!=(s?.Night?.Drinks==true) || RescueRules!=(s?.Night?.Rescues==true) || ParadeRules!=(s?.Night?.Parades==true) || BonusRules!=(s?.Night?.Bonuses==true) || TandemRules!=(s?.Night?.Tandems==true) || TransferRules!=(s?.Night?.Transfers==true) || BoothRules!=(s?.Night?.Booths==true) || RibbonRules!=(s?.Night?.Ribbons==true) || MaskRules!=(s?.Night?.Masks==true) || RecipeRules!=(s?.Night?.Recipes==true) || DetourRules!=(s?.Night?.Detours==true) || HabitRules!=(s?.Night?.Habits==true) || VisitorRules!=(s?.Night?.Visitors==true) || TapeRules!=(s?.Night?.Taped==true) || BandRules!=(s?.Night?.Armbands==true) || ClauseRules!=(s?.Night?.Clauses==true) || Waiver!=(s?.Night?.Waiver==true) ||
                TrafficRules!=(s?.Night?.Traffic==true) || Party!=(s?.Night?.Party==true)) return false;
            if(Expedition) {
                if(Run<1 || s?.Night==null || !s.Night.Valid(s) || s.Count!=Seats.Length ||
                    (Shelf&(1<<s.Night.Machine))==0) return false;
                for(int i=0;i<s.Count;i++) if(s.Players[i].Hero!=Seats[i].Hero) return false;
                return true;
            }
            if(s?.Expeditions!=null && s.Expeditions.Length>0) return false;
            if(s==null || s.Players==null || s.Count!=Seats.Length || s.Count<2 || s.Stage<0 || s.Stage>2 ||
               !MarketRule.Allowed(s.Stage,s.Rule) || s.Charge<0 || s.Charge>s.Capacity ||
               !ValidAction(s.Stage,s.Count,s.Actor,s.Partner,s.PartnerVerb,s.Cause,s.Streak,s.Double) ||
               (s.Phase==Phase.Fight && s.Cause==Technique.Duet && s.Charge!=s.Capacity) ||
               s.Hits==null || s.Hits.Count>12 || s.MaxTeam!=20*s.Count || s.MaxEnemy!=Technique.Health(s.Stage,s.Count) || (uint)s.Phase>3 ||
               s.Team<0 || s.Team>s.MaxTeam || s.Enemy<0 || s.Enemy>s.MaxEnemy || s.Since<0 || s.Since>s.Now ||
               (s.Phase==Phase.Draw && (s.Team==0 || s.Enemy!=s.MaxEnemy)) ||
               ((s.Phase==Phase.Replay || s.Phase==Phase.Result) && s.Hits.Count==0) ||
               s.Favorite< -1 || s.Favorite>=s.Count || s.Verb<0 || s.Verb>8) return false;
            for(int i=0;i<s.Count;i++) {
                var p=s.Players[i];
                if(p==null || p.Hero!=Seats[i].Hero || !p.ValidSeals(s.Stage) ||
                   p.Cheer<0 || p.Cheer>Roster.Cheers.Length || p.CheerAt<0 || p.CheerAt>s.Now ||
                   p.Verb<0 || p.Verb>8 || p.X<0 || p.X>1600 || p.Y<0 || p.Y>900 ||
                   p.StartX<0 || p.StartX>1600 || p.StartY<0 || p.StartY>900) return false;
            }
            if(s.Cue!=SealCue.None && (s.Phase!=Phase.Fight || s.Actor<0 ||
                s.Players[s.Actor].LastSeal!=s.Cause)) return false;
            if(s.Phase==Phase.Fight && (s.Hits.Count<s.Streak ||
                !ValidEvent(s.Hits,s.Hits.Count,s.Rule,s.Actor,s.Cause,s.Streak,s.Cue))) return false;
            if(!TurnState.Valid(s) || !Bingo.Valid(s) || !RoundStart.Valid(s)) return false;
            if((uint)s.Repaid>3 || (s.Repaid!=0 && (s.Rule!=MarketRule.Payback || s.Phase==Phase.Draw)))
                return false;
            if(s.Cause==Technique.Payback && s.Phase==Phase.Fight &&
                (s.Healing!=(s.Actor<0) || s.Verb!=0 || s.Spotlight ||
                (s.Repaid&(s.Actor<0?Technique.ReturnHeal:Technique.ReturnDamage))==0)) return false;
            int seen=0;
            for(int i=0;i<s.Hits.Count;i++) {
                if(!ValidHit(s.Hits,i,s,s.Stage,s.Rule)) return false;
                var hit=s.Hits[i];
                if(hit.Cause!=Technique.Payback) continue;
                int kind=hit.From<0?Technique.ReturnHeal:Technique.ReturnDamage;
                if((s.Repaid&kind)==0 || (seen&kind)!=0) return false;
                seen|=kind;
            }
            if(s.Phase==Phase.Result) {
                if(s.Star<0 || s.Star>=s.Count || s.Prize< -1 || s.Prize>=Roster.Awards.Length ||
                    s.Moments==null || s.Moments.Count!=s.Stage+1) return false;
                for(int i=0;i<s.Moments.Count;i++) if(!ValidMoment(s.Moments[i],i,s)) return false;
            }
            if(!ValidIncidents(s) || !RoundReceipt.Valid(s)) return false;
            if(s.Phase==Phase.Result)
                for(int i=0;i<s.Bingo.Length;i++)
                    if(s.Bingo[i].At>0 && Bingo.Replay(s,i,out _)==null) return false;
            return Show==null || Show.Valid(s,Seats);
        }
    }

    public static class Wire
    {
        public const int Port=17627;
        // Protocol 6 shares one extension and the ready votes for this round only.
        public const int Protocol=6;
        public const string Health="silryeok-room-v6";
        public const string VersionError="게임과 중계소 버전이 달라. 모두 같은 압축본을 풀고 새 중계소로 접속해 줘.";
        public const string Path="/festival";
        public const string Local="127.0.0.1:17627";
        public const string Alphabet="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public const int InviteLength=12;
        public const int ReturnWindow=30;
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
            // Only connection messages have a growing list of capability
            // flags. Receivers construct Request with zero/false/null defaults.
            // Keep commands and reports unchanged, including explicit zeros.
            if(packet is Request hello && (hello.Op=="create" || hello.Op=="join" || hello.Op=="resume"))
                return System.Text.Json.JsonSerializer.Serialize(hello,OpeningOptions);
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
        static readonly System.Text.Json.JsonSerializerOptions OpeningOptions=new System.Text.Json.JsonSerializerOptions(Options) {
            DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault
        };
#endif
    }
}
