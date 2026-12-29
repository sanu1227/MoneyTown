using System.Security.Cryptography;
using Sillyeok;

namespace FestivalRelay;

public sealed partial class Rooms
{
    public sealed class Client
    {
        internal Room Room;
        internal string Ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        internal readonly Seat Public = new Seat { Online=true };
        internal long Connection, HeldUntil;
        internal SemaphoreSlim Launch;
        internal long LimitAt;
        internal long NextInvite;
        internal int Requests, BufferedPress, Shelf=1;
        internal bool ConfirmsRandom;
        internal bool HasName, SupportsFinish, SupportsLobby, SupportsPayback, SupportsTurns, SupportsBlack, SupportsGold, SupportsStunts, SupportsMix, SupportsSignals, SupportsCarry, SupportsTraffic, SupportsClauses, SupportsBands, SupportsTape, SupportsVisitors, SupportsHabits, SupportsPace, SupportsDetours, SupportsRecipes, SupportsMasks, SupportsRibbons, SupportsBooths, SupportsTransfers, SupportsTandems, SupportsBonuses, SupportsParades, SupportsRescues, SupportsDrinks, SupportsCharms, SupportsDodges, SupportsKicks, SupportsTunes, SupportsScratches;
        public string Code => Room.Code;
    }

    internal sealed class Room
    {
        internal string Code;
        internal int Run, Level, Pace, ExtraHalf;
        internal bool PaceRules => GoldRules && Clients.All(c=>c.SupportsPace);
        internal bool Party, Waiver, RandomLevel;
        internal bool RollInLobby => Session==null && RandomLevel && NewRules;

        internal void RulesChanged(bool wasRandom)
        {
            if(wasRandom!=RollInLobby)
                foreach(var member in Clients) member.Public.Ready=false;
        }
        internal bool DodgeRules => Expedition && (Session==null?Clients.All(c=>c.SupportsDodges):Session.State.Night?.Dodges==true);
        internal bool ScratchRules => Expedition && (Session==null?Clients.All(c=>c.SupportsScratches):Session.State.Night?.Scratches==true);
        internal bool TuneRules => Expedition && (Session==null?Clients.All(c=>c.SupportsTunes):Session.State.Night?.Tunes==true);
        internal bool KickRules => Expedition && (Session==null?Clients.All(c=>c.SupportsKicks):Session.State.Night?.Kicks==true);
        internal bool CharmRules => Expedition && (Session==null?Clients.All(c=>c.SupportsCharms):Session.State.Night?.Charms==true);
        internal bool DrinkRules => Expedition && (Session==null?Clients.All(c=>c.SupportsDrinks):Session.State.Night?.Drinks==true);
        internal bool RescueRules => Expedition && (Session==null?Clients.All(c=>c.SupportsRescues):Session.State.Night?.Rescues==true);
        internal bool ParadeRules => Expedition && (Session==null?Clients.All(c=>c.SupportsParades):Session.State.Night?.Parades==true);
        internal bool BonusRules => Expedition && (Session==null?Clients.All(c=>c.SupportsBonuses):Session.State.Night?.Bonuses==true);
        internal bool TandemRules => Expedition && (Session==null?Clients.All(c=>c.SupportsTandems):Session.State.Night?.Tandems==true);
        internal bool TransferRules => Expedition && (Session==null?Clients.All(c=>c.SupportsTransfers):Session.State.Night?.Transfers==true);
        internal bool BoothRules => Expedition && (Session==null?Clients.All(c=>c.SupportsBooths):Session.State.Night?.Booths==true);
        internal bool RibbonRules => Expedition && (Session==null?Clients.All(c=>c.SupportsRibbons):Session.State.Night?.Ribbons==true);
        internal bool MaskRules => Expedition && (Session==null?Clients.All(c=>c.SupportsMasks):Session.State.Night?.Masks==true);
        internal bool RecipeRules => Expedition && (Session==null?Clients.All(c=>c.SupportsRecipes):Session.State.Night?.Recipes==true);
        internal bool DetourRules => Expedition && (Session==null?Clients.All(c=>c.SupportsDetours):Session.State.Night?.Detours==true);
        internal bool HabitRules => Expedition && (Session==null?Clients.All(c=>c.SupportsHabits):Session.State.Night?.Habits==true);
        internal bool VisitorRules => Expedition && (Session==null?Clients.All(c=>c.SupportsVisitors):Session.State.Night?.Visitors==true);
        internal bool TapeRules => Expedition && (Session==null?Clients.All(c=>c.SupportsTape):Session.State.Night?.Taped==true);
        internal bool BandRules => Expedition && (Session==null?Clients.All(c=>c.SupportsBands):Session.State.Night?.Armbands==true);
        internal bool ClauseRules => Expedition && (Session==null?Clients.All(c=>c.SupportsClauses):Session.State.Night?.Clauses==true);
        internal bool TrafficRules => Expedition && (Session==null?Clients.All(c=>c.SupportsTraffic):Session.State.Night?.Traffic==true);
        internal bool CarryRules => Expedition && (Session==null?Clients.All(c=>c.SupportsCarry):Session.State.Night?.Carries==true);
        internal bool SignalRules => Expedition && (Session==null?Clients.All(c=>c.SupportsSignals):Session.State.Night?.Signals==true);
        internal bool MixRules => Expedition && (Session==null?Clients.All(c=>c.SupportsMix):Session.State.Night?.MixedGear==true);
        internal bool StuntRules => Expedition && (Session==null?Clients.All(c=>c.SupportsStunts):Session.State.Night?.Stunts==true);
        internal bool GoldRules => Session==null?Clients.All(c=>c.SupportsGold):Session.State.Turn?.Gold==true;
        internal bool NewRules => Session==null?Clients.All(c=>c.SupportsBlack):Session.State.Turn?.Expanded==true;
        internal Match Session;
        internal NightRoutes Routes;
        internal bool TurnExpedition;
        internal bool Expedition => Routes!=null;
        internal int Shelf => Expedition?Clients.Aggregate(1,(bits,c)=>bits|c.Shelf):0;
        internal Reading Readers;
        internal Screening Show;
        internal int ScreenId;
        internal long EmptySince;
        internal readonly List<Client> Clients = new();
        internal bool Finished => Session?.State.Phase==Phase.Result;
        internal bool CanRegroup => Finished && Clients.All(c=>c.SupportsLobby);
        internal bool CanShareFinish => Finished && !Expedition && Session.State.Turn!=null &&
            Clients.All(c=>c.SupportsFinish);
        internal bool Empty => Clients.All(c=>!c.Public.Online);
    }

    readonly Dictionary<string,Room> active=new();
    readonly object gate=new();
    long clock,serial;
    readonly Func<uint> seed;
    readonly Func<int> drawLevel;
    readonly string invite;

    public Rooms(Func<uint> random=null,string invite=null,Func<int> drawLevel=null) {
        if(invite!=null && !Wire.IsInvite(invite)) throw new ArgumentException(nameof(invite));
        this.invite=invite;
        this.drawLevel=drawLevel ?? (()=>RandomNumberGenerator.GetInt32(Shift.Count));
        seed=random ?? (()=>BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)));
    }

    public int Count { get { lock(gate) return active.Count; } }
    public void Tick()
    {
        lock(gate) {
            clock++;
            foreach(var r in active.Values) {
                if(r.Empty && clock-r.EmptySince>=Wire.ReturnWindow*Frame.Rate) {
                    active.Remove(r.Code);
                    continue;
                }
                var before=r.Session?.State.Latest;
                AdvanceMatch(r);
                // The regular direct-connection interval is longer than a
                // double-speed flight. Wake the existing sender on launch.
                // Only Tick releases, under the gate. A slow socket keeps
                // one notification and always reads the latest snapshot.
                var after=r.Session?.State.Latest;
                if(after!=null && after!=before)
                    foreach(var c in r.Clients) if(c.Launch?.CurrentCount==0) c.Launch.Release();
                FlushPresses(r);
                TickScreen(r);
                if(invite!=null && r.Finished && !r.Empty && r.Clients.Any(p=>p.HeldUntil==clock))
                    TryStart(r);
            }
        }
    }

    string Code()
    {
        string code;
        do {
            code=new string(Enumerable.Range(0,6).Select(_=>Wire.Alphabet[RandomNumberGenerator.GetInt32(Wire.Alphabet.Length)]).ToArray());
        } while(active.ContainsKey(code));
        return code;
    }

    public (Client player,long id,string error) Enter(Request packet) => Enter(packet,null);

    internal (Client player,long id,string error) Enter(Request packet,SemaphoreSlim launch)
    {
        lock(gate) {
            if (packet==null || packet.Hero<0 || packet.Hero>3) return (null,0,"선수 정보를 확인해 줘.");
            if(packet.SupportsPace && !packet.SupportsGold) return (null,0,Wire.VersionError);
            if(packet.SupportsDodges && !packet.SupportsCharms) return (null,0,Wire.VersionError);
            if(packet.SupportsScratches && !packet.SupportsTunes) return (null,0,Wire.VersionError);
            if(packet.SupportsTunes && !packet.SupportsKicks) return (null,0,Wire.VersionError);
            if(packet.SupportsKicks && !packet.SupportsDodges) return (null,0,Wire.VersionError);
            if(packet.SupportsCharms && !packet.SupportsDrinks) return (null,0,Wire.VersionError);
            if(packet.SupportsDrinks && !packet.SupportsRescues) return (null,0,Wire.VersionError);
            if(packet.SupportsRescues && !packet.SupportsParades) return (null,0,Wire.VersionError);
            if(packet.SupportsParades && !packet.SupportsBonuses) return (null,0,Wire.VersionError);
            if(packet.SupportsBonuses && !packet.SupportsTandems) return (null,0,Wire.VersionError);
            if(packet.SupportsTandems && !packet.SupportsTransfers) return (null,0,Wire.VersionError);
            if(packet.SupportsTransfers && !packet.SupportsBooths) return (null,0,Wire.VersionError);
            if(packet.SupportsBooths && !packet.SupportsRibbons) return (null,0,Wire.VersionError);
            if(packet.SupportsRibbons && !packet.SupportsMasks) return (null,0,Wire.VersionError);
            if(packet.SupportsMasks && !packet.SupportsRecipes) return (null,0,Wire.VersionError);
            if(packet.SupportsRecipes && !packet.SupportsDetours) return (null,0,Wire.VersionError);
            if(packet.SupportsDetours && !packet.SupportsHabits) return (null,0,Wire.VersionError);
            if(packet.SupportsHabits && !packet.SupportsVisitors)
                return (null,0,"직업병과 손님 난입을 함께 지원하는 버전이 필요해.");
            if(packet.SupportsVisitors && !packet.SupportsTape)
                return (null,0,"손님 난입과 테이프 개조를 함께 지원하는 버전이 필요해.");
            if(packet.SupportsTape && !packet.SupportsBands)
                return (null,0,"테이프 개조와 완장을 함께 지원하는 버전이 필요해.");
            if(packet.SupportsBands && !packet.SupportsClauses)
                return (null,0,"완장과 약관을 함께 지원하는 버전이 필요해.");
            if(packet.Waiver && (!packet.SupportsClauses || packet.Party || packet.Op!="create" || !packet.Expedition) ||
                packet.SupportsClauses && !packet.SupportsTraffic)
                return (null,0,"약관 체험은 새 원정 방에서만 켤 수 있어.");
            if(packet.Party && (!packet.SupportsSignals || packet.Op!="create" || !packet.Expedition) || packet.SupportsSignals && !packet.SupportsMix || packet.SupportsCarry && !packet.SupportsSignals ||
                packet.SupportsTraffic && !packet.SupportsCarry)
                return (null,0,"특집 방송은 새 원정 방에서만 켤 수 있어.");
            if(packet.Op=="create" && packet.Value!=0 &&
                (packet.Value!=Request.RandomDifficulty || !packet.SupportsBlack || packet.Level!=0))
                return (null,0,"난이도 설정을 확인하세요.");
            if(!Shift.Valid(packet.Level) || packet.SupportsMix && !packet.SupportsStunts || packet.SupportsStunts && !packet.SupportsGold ||
                packet.SupportsGold && !packet.SupportsBlack || packet.SupportsBlack && !packet.SupportsTurns ||
                (packet.Level!=0 && (!packet.SupportsBlack || packet.Op!="create")))
                return (null,0,"난이도 설정을 확인해 줘.");
            bool expeditionCapable=packet.SupportsStreets || packet.SupportsTurns;
            if(expeditionCapable && ((uint)packet.Shelf>31 || (uint)packet.Pin>16))
                return (null,0,"원정 수첩을 확인해 줘.");
            if(packet.Protocol!=Wire.Protocol) return (null,0,Wire.VersionError);
            Room room;
            if(packet.Op=="create") {
                if(active.Count>=(invite==null?64:1)) return (null,0,"비어 있는 경기장이 없어.");
                if(packet.Expedition && !expeditionCapable) return (null,0,Wire.VersionError);
                room=new Room { Code=invite??Code(), Level=packet.Level, Party=packet.Party, Waiver=packet.Waiver, Routes=packet.Expedition?new NightRoutes(seed()):null,
                    RandomLevel=packet.Value==Request.RandomDifficulty, TurnExpedition=packet.Expedition && packet.SupportsTurns };
                active.Add(room.Code,room);
            } else {
                if(packet.Code==null || !active.TryGetValue(packet.Code,out room))
                    return (null,0,"방 코드를 다시 확인해 줘.");
                if(!packet.SupportsPace && room.Session!=null && room.Pace!=0)
                    return (null,0,"배속으로 진행 중인 방이야. 0.32 이상으로 돌아와 줘.");
                if(!packet.SupportsDetours && room.Session?.State.Night?.Detours==true)
                    return (null,0,"샛길이 열리는 방이야. 0.33 이상으로 돌아와 줘.");
                if(!packet.SupportsDodges && packet.SupportsCharms && room.Session?.State.Night?.Dodges==true)
                    return (null,0,"야간 피구가 있는 원정이야. 0.55 이상으로 돌아와 줘.");
                if(!packet.SupportsScratches && packet.SupportsTunes && room.Session?.State.Night?.Scratches==true)
                    return (null,0,"반쪽 복권이 있는 원정이야. 0.60 이상으로 돌아와 줘.");
                if(!packet.SupportsTunes && packet.SupportsKicks && room.Session?.State.Night?.Tunes==true)
                    return (null,0,"야매 수리가 있는 원정이야. 0.58 이상으로 돌아와 줘.");
                if(!packet.SupportsKicks && packet.SupportsDodges && room.Session?.State.Night?.Kicks==true)
                    return (null,0,"퇴근 슛이 있는 원정이야. 0.57 이상으로 돌아와 줘.");
                if(!packet.SupportsCharms && packet.SupportsDrinks && room.Session?.State.Night?.Charms==true)
                    return (null,0,"키링이 있는 원정이야. 0.54 이상으로 돌아와 줘.");
                if(!packet.SupportsDrinks && room.Session?.State.Night?.Drinks==true)
                    return (null,0,"리필이 있는 원정이야. 0.53 이상으로 돌아와 줘.");
                if(!packet.SupportsRescues && room.Session?.State.Night?.Rescues==true)
                    return (null,0,"수습반이 있는 원정이야. 0.51 이상으로 돌아와 줘.");
                if(!packet.SupportsParades && room.Session?.State.Night?.Parades==true)
                    return (null,0,"첫길 퍼레이드가 있는 원정이야. 0.50 이상으로 돌아와 줘.");
                if(!packet.SupportsBonuses && room.Session?.State.Night?.Bonuses==true)
                    return (null,0,"2+1 사은품이 있는 원정이야. 0.49 이상으로 돌아와 줘.");
                if(!packet.SupportsTandems && room.Session?.State.Night?.Tandems==true)
                    return (null,0,"즉석 콤비가 있는 원정이야. 0.47 이상으로 돌아와 줘.");
                if(!packet.SupportsTransfers && room.Session?.State.Night?.Transfers==true)
                    return (null,0,"스킬 환승이 있는 원정이야. 0.44 이상으로 돌아와 줘.");
                if(!packet.SupportsBooths && room.Session?.State.Night?.Booths==true)
                    return (null,0,"놀이 부스가 있는 원정이야. 0.42 이상으로 돌아와 줘.");
                if(!packet.SupportsRibbons && room.Session?.State.Night?.Ribbons==true)
                    return (null,0,"선물 리본이 있는 원정이야. 0.40 이상으로 돌아와 줘.");
                if(!packet.SupportsMasks && room.Session?.State.Night?.Masks==true)
                    return (null,0,"탈 대타가 있는 원정이야. 0.39 이상으로 돌아와 줘.");
                if(!packet.SupportsRecipes && room.Session?.State.Night?.Recipes==true)
                    return (null,0,"비밀 메뉴가 열린 방이야. 0.35 이상으로 돌아와 줘.");
                if(!packet.SupportsHabits && room.Session?.State.Night?.Habits==true)
                    return (null,0,"직업병이 있는 원정이야. 0.30 이상으로 돌아와 줘.");
                if(!packet.SupportsVisitors && room.Session?.State.Night?.Visitors==true)
                    return (null,0,"손님이 있는 원정이야. 0.29 이상으로 돌아와 줘.");
                if(!packet.SupportsTape && room.Session?.State.Night?.Taped==true)
                    return (null,0,"테이프 개조가 있는 원정이야. 0.28 이상으로 돌아와 줘.");
                if(!packet.SupportsBands && room.Session?.State.Night?.Armbands==true)
                    return (null,0,"이 원정은 완장이 있어. 0.27 이상이어야 해.");
                if(!packet.SupportsClauses && (room.Waiver || room.Session?.State.Night?.Clauses==true))
                    return (null,0,"이 방에는 깨알 약관이 있어. 모두 0.26 이상이어야 해.");
                if(!packet.SupportsTraffic && room.Session?.State.Night?.Traffic==true)
                    return (null,0,"긴급 출동이 있는 원정이야. 같은 버전으로 돌아와 줘.");
                if(!packet.SupportsCarry && room.Session?.State.Night?.Carries==true)
                    return (null,0,"인계품이 있는 원정이야. 같은 버전으로 돌아와 줘.");
                if(!packet.SupportsSignals && (room.Party || room.Session?.State.Night?.Signals==true))
                    return (null,0,"방송 사고가 켜진 원정이야. 같은 버전으로 들어와 줘.");
                if(!packet.SupportsMix && room.Session?.State.Night?.MixedGear==true)
                    return (null,0,"짝짝이 장비가 적용된 원정이야. 같은 버전으로 돌아와 줘.");
                if(!packet.SupportsStunts && room.Session?.State.Night?.Stunts==true)
                    return (null,0,"놀이기구가 움직이는 원정이야. 같은 버전으로 돌아와 줘.");
                if(!packet.SupportsGold && room.Session?.State.Turn?.Gold==true)
                    return (null,0,"금박 표가 있는 경기야. 같은 버전으로 돌아와 줘.");
                if(!packet.SupportsBlack && (room.Level!=0 || room.Session?.State.Turn?.Expanded==true))
                    return (null,0,"검은 표와 난이도를 지원하는 버전으로 접속해 줘.");
                if(room.Expedition && (!expeditionCapable || room.TurnExpedition!=packet.SupportsTurns))
                    return (null,0,"막차 원정 방이야. 친구와 같은 버전으로 접속해 줘.");
                if(packet.Op=="resume") {
                    if(string.IsNullOrEmpty(packet.Ticket)) return (null,0,"복귀할 때 쓴 입장권이 필요해.");
                    var seat=room.Clients.Find(c=>c.Ticket==packet.Ticket);
                    if(seat==null) return (null,0,"돌아갈 자리가 없어. 다시 참가해 줘.");
                    // A resumed client must still understand the active match.
                    if(room.Session?.State.AllowPayback==true && !packet.SupportsPayback)
                        return (null,0,Wire.VersionError);
                    if(room.Session?.State.Turn!=null && !packet.SupportsTurns)
                        return (null,0,Wire.VersionError);
                    // An older player can resume a seat. Retire only the
                    // optional screening before that player sees a new id.
                    bool beforeResume=room.RollInLobby;
                    seat.ConfirmsRandom=packet.Value==Request.RandomDifficulty;
                    seat.SupportsFinish=packet.SupportsFinish;
                    if(!seat.SupportsFinish && room.Show!=null && Screening.IsFinish(room.Show.Pick))
                        room.Show=null;
                    seat.SupportsTurns=packet.SupportsTurns;
                    seat.SupportsBlack=packet.SupportsBlack;
                    seat.SupportsGold=packet.SupportsGold;
                    seat.SupportsStunts=packet.SupportsStunts;
                    seat.SupportsMix=packet.SupportsMix;
                    seat.SupportsSignals=packet.SupportsSignals;
                    seat.SupportsCarry=packet.SupportsCarry;
                    seat.SupportsTraffic=packet.SupportsTraffic;
                    seat.SupportsClauses=packet.SupportsClauses;
                    seat.SupportsBands=packet.SupportsBands;
                    seat.SupportsTape=packet.SupportsTape;
                    seat.SupportsVisitors=packet.SupportsVisitors;
                    seat.SupportsHabits=packet.SupportsHabits;
                    seat.SupportsPace=packet.SupportsPace;
                    seat.SupportsDetours=packet.SupportsDetours;
                    seat.SupportsRecipes=packet.SupportsRecipes;
                    seat.SupportsMasks=packet.SupportsMasks;
                    seat.SupportsRibbons=packet.SupportsRibbons;
                    seat.SupportsBooths=packet.SupportsBooths;
                    seat.SupportsTransfers=packet.SupportsTransfers;
                    seat.SupportsTandems=packet.SupportsTandems;
                    seat.SupportsBonuses=packet.SupportsBonuses;
                    seat.SupportsParades=packet.SupportsParades;
                    seat.SupportsRescues=packet.SupportsRescues;
                    seat.SupportsDrinks=packet.SupportsDrinks;
                    seat.SupportsCharms=packet.SupportsCharms;
                    seat.SupportsDodges=packet.SupportsDodges;
                seat.SupportsTunes=packet.SupportsTunes;
                seat.SupportsScratches=packet.SupportsScratches;
                seat.SupportsKicks=packet.SupportsKicks;
                    if(!seat.SupportsPace && room.Pace!=0) SetPace(room,0);
                    seat.SupportsPayback=packet.SupportsPayback;
                    if(room.Expedition) seat.Shelf|=packet.Shelf;
                    seat.BufferedPress=0;
                    seat.Launch=launch;
                    seat.Connection=++serial;
                    seat.HeldUntil=0;
                    seat.Public.Online=true;
                    room.RulesChanged(beforeResume);
                    return (seat,seat.Connection,null);
                }
                if(packet.Op!="join") return (null,0,"입장 정보를 확인해 줘.");
                if(room.Session!=null) return (null,0,"이미 경기가 시작됐어.");
                if(room.Clients.Count>=4) return (null,0,"네 자리가 모두 찼어.");
            }
            int hero=packet.Hero;
            while(room.Clients.Any(c=>c.Public.Hero==hero)) hero=(hero+1)%4;
            var client=new Client { Room=room,Connection=++serial,Launch=launch };
            client.ConfirmsRandom=packet.Value==Request.RandomDifficulty;
            client.SupportsFinish=packet.SupportsFinish;
            client.SupportsLobby=packet.SupportsLobby;
            client.SupportsTurns=packet.SupportsTurns;
            client.SupportsBlack=packet.SupportsBlack;
            client.SupportsGold=packet.SupportsGold;
            client.SupportsStunts=packet.SupportsStunts;
            client.SupportsMix=packet.SupportsMix;
            client.SupportsSignals=packet.SupportsSignals;
            client.SupportsCarry=packet.SupportsCarry;
            client.SupportsTraffic=packet.SupportsTraffic;
            client.SupportsClauses=packet.SupportsClauses;
            client.SupportsBands=packet.SupportsBands;
            client.SupportsTape=packet.SupportsTape;
            client.SupportsVisitors=packet.SupportsVisitors;
            client.SupportsHabits=packet.SupportsHabits;
            client.SupportsPace=packet.SupportsPace;
            client.SupportsDetours=packet.SupportsDetours;
            client.SupportsRecipes=packet.SupportsRecipes;
            client.SupportsMasks=packet.SupportsMasks;
            client.SupportsRibbons=packet.SupportsRibbons;
            client.SupportsBooths=packet.SupportsBooths;
            client.SupportsTransfers=packet.SupportsTransfers;
            client.SupportsTandems=packet.SupportsTandems;
            client.SupportsBonuses=packet.SupportsBonuses;
            client.SupportsParades=packet.SupportsParades;
            client.SupportsRescues=packet.SupportsRescues;
            client.SupportsDrinks=packet.SupportsDrinks;
            client.SupportsCharms=packet.SupportsCharms;
            client.SupportsDodges=packet.SupportsDodges;
            client.SupportsTunes=packet.SupportsTunes;
            client.SupportsScratches=packet.SupportsScratches;
            client.SupportsKicks=packet.SupportsKicks;
            client.SupportsPayback=packet.SupportsPayback;
            if(room.Expedition) {
                client.Shelf|=packet.Shelf;
                client.Public.Pin=packet.Pin;
                client.Public.Veteran=packet.Veteran;
            }
            client.Public.Hero=hero;
            client.HasName=Wire.IsName(packet.Name);
            client.Public.Name=client.HasName?packet.Name:Roster.Names[hero];
            bool beforeJoin=room.RollInLobby;
            room.Clients.Add(client);
            room.RulesChanged(beforeJoin);
            if(!client.SupportsPace && room.Pace!=0) SetPace(room,0);
            return (client,client.Connection,null);
        }
    }

    bool Connected(Client c,long id) => c!=null && c.Public.Online && c.Connection==id && active.ContainsKey(c.Code);

    // Keep the completed run available while a friend's automatic reconnect
    // is in flight. The latest unexpected drop determines the group wait.
    int ReturnSeconds(Room r)
    {
        if(invite==null || !r.Finished) return 0;
        long end=clock;
        foreach(var c in r.Clients) end=Math.Max(end,c.HeldUntil);
        return (int)((end-clock+Frame.Rate-1)/Frame.Rate);
    }

    void TryStart(Room r)
    {
        if(r.Session!=null && !r.Finished) return;
        if(r.Empty || ReturnSeconds(r)>0) return;
        bool lobby=r.CanRegroup && r.Clients.All(c=>!c.Public.Online || c.Public.Lobby);
        if(!lobby && r.Clients.Any(c=>c.Public.Online && !c.Public.Ready)) return;
        r.Show=null;
        r.ExtraHalf=0;
        r.Readers=default;
        r.Clients.RemoveAll(c=>!c.Public.Online);
        if(lobby || r.Clients.Count<2) {
            // Keep the join code, tickets, nicknames and chosen heroes. Leave
            // the completed run number intact so old result votes expire here.
            if(r.Finished) foreach(var p in r.Clients) p.Public.Ready=p.Public.Lobby=false;
            r.Session=null;
            if(r.RandomLevel) r.Level=0;
            return;
        }
        // Only a new match consumes a draw. A rematch may have a different
        // roster, so check the remaining clients, not the previous session.
        if(r.RandomLevel) r.Level=r.Clients.All(c=>c.SupportsBlack)?drawLevel():0;
        int[] heroes=r.Clients.Select(c=>c.Public.Hero).ToArray();
        // Keep mixed rooms with pre-0.60 clients on the original deal.
        // The server sends the finished opening, without extra messages.
        bool currentDeal=r.Clients.All(c=>c.SupportsScratches);
        r.Session=r.Expedition?Match.ForNight(seed(),heroes,r.Routes.Next(),r.Shelf,spread:currentDeal):
            Match.ForRoom(seed(),heroes,r.Clients.All(c=>c.SupportsPayback),spread:currentDeal);
        if(r.Clients.All(c=>c.SupportsTurns)) r.Session.WithTurns(true,r.Level,
            expanded:r.Clients.All(c=>c.SupportsBlack),gold:r.Clients.All(c=>c.SupportsGold),
            stunts:r.Clients.All(c=>c.SupportsStunts),mix:r.Clients.All(c=>c.SupportsMix),
            signals:r.Clients.All(c=>c.SupportsSignals),party:r.Party,carry:r.Clients.All(c=>c.SupportsCarry),
            traffic:r.Clients.All(c=>c.SupportsTraffic),clauses:r.Clients.All(c=>c.SupportsClauses),
            waiver:r.Waiver,bands:r.Clients.All(c=>c.SupportsBands),tape:r.Clients.All(c=>c.SupportsTape),
            visitors:r.Clients.All(c=>c.SupportsVisitors),habits:r.Clients.All(c=>c.SupportsHabits),
            detours:r.Clients.All(c=>c.SupportsDetours),recipes:r.Clients.All(c=>c.SupportsRecipes),masks:r.Clients.All(c=>c.SupportsMasks),
            ribbons:r.Clients.All(c=>c.SupportsRibbons),booths:r.Clients.All(c=>c.SupportsBooths),transfers:r.Clients.All(c=>c.SupportsTransfers),
            tandems:r.Clients.All(c=>c.SupportsTandems),bonuses:r.Clients.All(c=>c.SupportsBonuses),
            parades:r.Clients.All(c=>c.SupportsParades),
            rescues:r.Clients.All(c=>c.SupportsRescues),drinks:r.Clients.All(c=>c.SupportsDrinks),
            charms:r.Clients.All(c=>c.SupportsCharms),dodges:r.Clients.All(c=>c.SupportsDodges),
                    kicks:r.Clients.All(c=>c.SupportsKicks),tunes:r.Clients.All(c=>c.SupportsTunes),
                    scratches:currentDeal);
        r.Run++;
        foreach(var p in r.Clients) p.Public.Ready=p.Public.Lobby=false;
    }

    static void ReleaseRequests(Room room,Client client)
    {
        client.Public.Want=0;
        foreach(var p in room.Clients)
            if(p.Public.Want==client.Public.Hero+1) p.Public.Want=0;
    }

    static void Assign(Client c,int hero)
    {
        c.Public.Hero=hero;
        if(!c.HasName) c.Public.Name=Roster.Names[hero];
    }

    static void Choose(Room room,Client c,int hero)
    {
        if(room.Session!=null || c.Public.Ready || hero<0 || hero>3) return;
        var recipient=room.Clients.Find(p=>p.Public.Hero==hero);
        if(recipient==c) { c.Public.Want=0; return; }
        if(recipient!=null) {
            if(recipient.Public.Ready) return;
            if(recipient.Public.Want!=c.Public.Hero+1) {
                c.Public.Want=c.Public.Want==hero+1 ? 0 : hero+1;
                return;
            }
            ReleaseRequests(room,recipient);
        }
        ReleaseRequests(room,c);
        if(recipient!=null) Assign(recipient,c.Public.Hero);
        Assign(c,hero);
    }

    static void SetPace(Room room,int pace)
    {
        room.Pace=pace;
        room.ExtraHalf=0;
        foreach(var member in room.Clients) member.Public.Ready=false;
    }

    public bool Receive(Client c,long id,Request msg)
    {
        lock(gate) {
            if(!Connected(c,id) || msg==null) return false;
            if(clock>=c.LimitAt) { c.Requests=0; c.LimitAt=clock+Frame.Rate; }
            if(++c.Requests>40) return false;
            var r=c.Room;
            if(msg.Op=="leave") { Exit(c,id,true); return false; }
            if(msg.Op=="party" || msg.Op=="waiver") {
                bool waiver=msg.Op=="waiver";
                if(r.Session==null && r.Clients[0]==c && (waiver?r.ClauseRules:r.SignalRules) &&
                    (uint)msg.Value<=1 && msg.Run==r.Run && (waiver?r.Waiver:r.Party)!=(msg.Value==1)) {
                    r.Waiver=waiver && msg.Value==1;
                    r.Party=!waiver && msg.Value==1;
                    foreach(var member in r.Clients) member.Public.Ready=false;
                }
                return true;
            }
            if(msg.Op=="pace") {
                if(r.Session==null && r.Clients[0]==c && r.PaceRules && msg.Run==r.Run &&
                    BattlePace.Valid(msg.Value) && r.Pace!=msg.Value) SetPace(r,msg.Value);
                return true;
            }
            if(msg.Op=="level") {
                // Only the original room owner in the lobby can change the rules.
                if(r.Session==null && r.Clients[0]==c && !r.RandomLevel && r.NewRules && Shift.Valid(msg.Value) &&
                    msg.Run==r.Run && r.Level!=msg.Value) {
                    r.Level=msg.Value;
                    foreach(var member in r.Clients) member.Public.Ready=false;
                }
                return true;
            }
            if(msg.Op=="choose") Choose(r,c,msg.Value);
            if(Reading.IsCommand(msg.Op)) {
                ReadOdds(r,c,msg);
                return true;
            }
            if(Request.FilmCommand(msg.Op)) {
                if(!r.Expedition) ScreenCommand(r,c,msg);
                return true;
            }
            if(Request.NightCommand(msg.Op)) {
                if(!r.Expedition || msg.Run!=r.Run) return true;
                int seat=r.Clients.IndexOf(c);
                if(msg.Op=="wish") r.Session?.Wish(seat,msg.Value);
                if(msg.Op=="unwrap") r.Session?.OpenGift(seat);
                if(msg.Op=="restock" && (uint)msg.Value<=31 && (r.Finished || r.Session==null))
                    c.Shelf|=msg.Value;
                return true;
            }
            // Each person may switch votes until every connected player agrees.
            // A late result command can neither ready a new lobby nor vote for
            // the next game's result. Older rooms keep the original ready op.
            if(msg.Op=="next") {
                if(!r.CanRegroup || msg.Run!=r.Run || (uint)msg.Value>2 ||
                   r.Show?.Contains(r.Clients.IndexOf(c))==true) return true;
                c.Public.Ready=msg.Value==1;
                c.Public.Lobby=msg.Value==2;
                TryStart(r);
                return true;
            }
            if(msg.Op=="ready" && (r.Session==null || (r.Finished && !r.CanRegroup))) {
                if(r.Show?.Contains(r.Clients.IndexOf(c))==true ||
                    (c.SupportsBlack && r.Session==null && msg.Value==1 && (msg.Screen!=Shift.Confirmation(r.Level,r.Party,r.Waiver,r.Pace,c.ConfirmsRandom && r.RollInLobby) || msg.Run!=r.Run))) return true;
                ReleaseRequests(r,c);
                c.Public.Ready=msg.Value==1;
                TryStart(r);
            }
            if(msg.Op=="stamp" && msg.Run==r.Run)
                r.Session?.Stamp(r.Clients.IndexOf(c),msg.Screen,msg.Value);
            if(msg.Op=="press") Press(c,msg.Value);
            if(msg.Op=="react" && r.Session!=null) r.Session.React(r.Clients.IndexOf(c),msg.Value);
            return true;
        }
    }

    // A packet sent exactly on cooldown can arrive one server tick early.
    // Keep just one intent. Walking never replaces a deliberate gesture.
    static void Press(Client c,int verb)
    {
        var r=c.Room;
        if(verb<1 || verb>8 || r.Session?.State.Phase!=Phase.Fight) return;
        if(r.Session.State.Turn!=null && (verb>=5 || r.Session.State.Between)) return;
        if(r.Session.Press(r.Clients.IndexOf(c),verb)) c.BufferedPress=0;
        else c.BufferedPress=Match.PreferGesture(c.BufferedPress,verb);
    }

    static void FlushPresses(Room r)
    {
        for(int i=0;i<r.Clients.Count;i++) {
            var c=r.Clients[i];
            if(c.BufferedPress==0) continue;
            if(!c.Public.Online || r.Session?.State.Phase!=Phase.Fight || r.Session.State.Between ||
               r.Session.Press(i,c.BufferedPress)) c.BufferedPress=0;
        }
    }

    public void Exit(Client c,long id,bool explicitLeave=false)
    {
        lock(gate) {
            if(!Connected(c,id)) return;
            var r=c.Room;
            int seat=r.Clients.IndexOf(c);
            r.Readers.Confirmed&=~(1<<seat);
            LeaveScreen(r,seat);
            c.Launch=null;
            c.Public.Online=c.Public.Ready=c.Public.Lobby=false;
            c.BufferedPress=0;
            ReleaseRequests(r,c);
            if(explicitLeave) c.Ticket=null;
            else if(invite!=null && r.Session!=null) c.HeldUntil=clock+Wire.ReturnWindow*Frame.Rate;
            if(r.Session==null) {
                bool beforeLeave=r.RollInLobby;
                r.Clients.Remove(c);
                r.RulesChanged(beforeLeave);
            }
            if(r.Empty) {
                r.EmptySince=clock;
                if(explicitLeave || r.Session==null) active.Remove(r.Code);
            } else TryStart(r);
        }
    }

    public string Snapshot(Client c,long id)
    {
        lock(gate) {
            if(!Connected(c,id)) return null;
            var room=c.Room;
            return Wire.Encode(new Report {
                Protocol=Wire.Protocol,Ticket=c.Ticket,Code=room.Code,Self=room.Clients.IndexOf(c),Run=room.Run,
                Expedition=room.Expedition,Shelf=room.Shelf,Level=room.Level,RandomLevel=room.RandomLevel,Pace=room.Pace,PaceRules=room.PaceRules,NewRules=room.NewRules,GoldRules=room.GoldRules,StuntRules=room.StuntRules,MixRules=room.MixRules,SignalRules=room.SignalRules,CarryRules=room.CarryRules,TrafficRules=room.TrafficRules,ClauseRules=room.ClauseRules,BandRules=room.BandRules,TapeRules=room.TapeRules,VisitorRules=room.VisitorRules,HabitRules=room.HabitRules,DetourRules=room.DetourRules,RecipeRules=room.RecipeRules,MaskRules=room.MaskRules,RibbonRules=room.RibbonRules,BoothRules=room.BoothRules,TransferRules=room.TransferRules,TandemRules=room.TandemRules,BonusRules=room.BonusRules,ParadeRules=room.ParadeRules,RescueRules=room.RescueRules,DrinkRules=room.DrinkRules,CharmRules=room.CharmRules,DodgeRules=room.DodgeRules,KickRules=room.KickRules,TuneRules=room.TuneRules,ScratchRules=room.ScratchRules,Party=room.Party,Waiver=room.Waiver,
                Seats=room.Clients.Select(p=>p.Public).ToArray(), Playing=room.Session!=null,
                State=room.Session?.State, Readers=room.Readers, CanRegroup=room.CanRegroup,
                CanShareFinish=room.CanShareFinish,
                ReturnSeconds=ReturnSeconds(room),
                Screenings=room.Show==null?Array.Empty<Screening>():new[]{room.Show}
            });
        }
    }
}
