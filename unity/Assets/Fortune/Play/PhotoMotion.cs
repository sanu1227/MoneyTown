using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A private slow look at one public action, never a second simulation.
        // No focus movement: stop or finish on the exact photo we came from.
        const float PhotoSpan=1.32f,PhotoLanding=.4f;
        int reelTurn=-1,reelOrigin,reelFirst,reelSize,reelSound;
        float reelAt;
        bool CanPlayPhoto => SimpleFight && PinnedReview && turnJournal.Selected>=0 &&
            resultTurn==game.Turn.Id && !TicketsCovered;
        bool PlayingPhoto => reelTurn>=0 && CanPlayPhoto && reelTurn==game.Turn.Id &&
            turnJournal.Selected==reelOrigin;

        void PlaybackButton()
        {
            int count=turnJournal.PlaybackSpan(game,out _);
            if(count==0) return;
            string key=keys.Owner(KeyCode.R)<0?"R   ":"";
            string label=count>1?count+"타 이어 보기":"천천히 보기";
            Button("turnPlay",key+label,644,609,312,67,Sun,26);
        }

        bool StartPlayback()
        {
            if(!CanPlayPhoto || PlayingPhoto) return false;
            int count=turnJournal.PlaybackSpan(game,out int first);
            if(count==0) return false;
            reelFirst=first;
            reelSize=count;
            reelOrigin=turnJournal.Selected;
            reelTurn=game.Turn.Id;
            reelSound=-1;
            reelAt=Clock;
            Tone(DealCue,.52f);
            return true;
        }

        void DrawPlayback(TurnState t)
        {
            float elapsed=Mathf.Max(0,Clock-reelAt);
            int offset=Mathf.Min(reelSize-1,(int)(elapsed/PhotoSpan));
            int index=reelFirst+offset;
            float time=elapsed-offset*PhotoSpan;
            var beat=new HitBeat(turnJournal,index,game.Count,(time-PhotoLanding)*12.5f);
            int owner=turnJournal.OwnerOf(game,index);
            string title=owner>=-1?(owner==me?"내":ShareName(owner))+" 차례":"기록된 한 타";
            ui.Box(187,65,1226,620,Ink,11);
            ui.Box(197,74,1199,70,Indigo,8);
            ui.Box(203,79,150,59,Sun,9);
            ui.Words((t.Number-1)+"턴",207,78,140,60,31,Ink);
            ui.Words(title,371,77,243,60,30,Milk,Left);
            if(!beat.Landed) ui.Words("느리게 보기",633,77,330,60,25,Aqua);
            Button("turnStill","Esc   사진으로",1143,80,239,58,Milk,24);
            ui.NextGroup();
            PlaybackStage(beat);
            ui.NextGroup();
            PlaybackList(beat);
            PlaybackMeters(beat);
            for(int i=0;i<reelSize;i++) {
                float segment=1176f/reelSize;
                float x=208+i*segment;
                ui.Box(x,660,segment-8,7,Slate,3,.45f);
                ui.Box(x,660,(segment-8)*Mathf.Clamp01(elapsed/PhotoSpan-i),7,Sun,3);
            }
            if(beat.Landed && reelSound<index) {
                reelSound=index;
                if(beat.Age<5) PlaybackSound(beat);
            }
#if FESTIVAL_PROBE
            samplePlayback=beat;
#endif
        }

        void PlaybackSound(HitBeat beat)
        {
            var h=beat.Hit;
            if(h.Delta==0) Tone(FirstNeutralCue+NeutralIndex(ContactSignal(h)),.55f);
            else if(h.Delta>0) Tone(h.To<0?WrongMedicine:SealHit(h)?FirstSealCue+h.Cause:CareCue,.78f);
            else {
                int cue=ImpactCue(beat,turnJournal.StreetAt(beat.Index).By);
                float pitch=(beat.Heavy?.85f:.91f)*(1+.042f*h.Order);
                if(h.Cause==Technique.Drum) pitch*=1.24f;
                if(h.Cause==Technique.Echo) pitch*=.79f;
                Tone(cue,beat.Heavy?.8f:.68f,pitch,.1f);
                int partner=turnJournal.PartnerAt(beat.Index);
                if(partner>=0) Tone(Smack+Weapon(partner),.46f,1.04f,-.1f);
                if(h.Blocked>0) Tone(FirstNeutralCue,.39f,1.1f,.1f);
                else if(beat.Heavy) Tone(2,.45f,pitch,.05f);
                if(beat.RivalBackfire || h.From==h.To && h.Blunder) Tone(LoopCue,.54f,pitch);
                else if(h.Blunder) Tone(Mistake,.48f);
            }
        }

        // The next actor is known; their target and HP change arrive at contact.
        void PlaybackList(HitBeat beat)
        {
            for(int i=0;i<reelSize;i++) {
                int index=reelFirst+i;
                var h=turnJournal[index];
                var mark=turnJournal.StreetAt(index);
                bool now=index==beat.Index,done=index<beat.Index || now && beat.Landed;
                float y=157+i*108+(4-reelSize)*54;
                int paper=now?Sun:Indigo,ink=now?Ink:Milk;
                ui.Box(1032,y,348,98,paper,8);
                int number=reelSize>1?i+1:h.Order+1;
                ui.Words(number+"타",1041,y+17,61,60,26,ink);
                ui.Words(now || done?PhotoMove(h):"다음",1113,y+4,248,42,23,ink,Left);
                string who=PhotoActor(h.From,mark.By);
                int partner=turnJournal.PartnerAt(index);
                if(partner>=0) who+=" + "+HandName(partner);
                ui.Box(1100,y+48,265,42,Ink,5);
                string target=mark.Spill==0?PhotoActor(h.To,mark.To):(NightCatalog.Bits(mark.Spill)+1)+"마리";
                string label=done?target+"   "+Plus(h.Delta):who;
                ui.Words(label,1112,y+46,245,44,24,done?ResultInk(h):now?Milk:Slate,Left);
            }
        }

        void PlaybackMeters(HitBeat beat)
        {
            var hp=turnJournal.Health(beat.Index);
            Meter(207,"우리 팀",hp.TeamBefore,beat.Team,Aqua,game.MaxTeam);
            Meter(799,Street?"적 무리":"상대",hp.FoeBefore,beat.Enemy,Chili,game.MaxEnemy);

            void Meter(int x,string side,int from,int to,int color,int limit)
            {
                ui.Box(x,612,580,40,Indigo,8);
                ui.Box(x+7,617,132,30,color,5);
                ui.Words(side,x+10,611,123,40,22,Ink);
                string total=from==to?to.ToString():from+"  →  "+to;
                ui.Words(total,x+144,605,219,51,29,from==to?Milk:to<from?Coral:Mint);
                if(limit>=Mathf.Max(1,Mathf.Max(from,to))) {
                    float px=191f/limit;
                    ui.Box(x+368,624,191,16,Ink,2);
                    if(from>to) ui.Box(x+368,624,px*from,16,Sun,2);
                    if(to>0) ui.Box(x+368,624,px*to,16,color,2);
                }
            }
        }

        void PlaybackStage(HitBeat beat)
        {
            var h=beat.Hit;
            int index=beat.Index,partner=turnJournal.PartnerAt(index);
            var mark=turnJournal.StreetAt(index);
            bool self=h.From==h.To && partner<0 && (!Street || h.From>=0 || mark.By==mark.To);
            bool pair=partner>=0 && h.From!=h.To && partner!=h.To;
            bool switched=partner>=0 && h.From==h.To;
            bool hard=beat.Heavy,hit=beat.Damaging && beat.Landed;
            float motion=feedback>1?1:feedback==1?.32f:0;
            float feet=536,origin=pair?492:412;
            float baseX=self?608:793;
            float advance=(76*beat.Thrust-21*Hop((beat.Age+5)/3.7f))*motion;
            float dest=baseX+(hard?62:44)*beat.Knock*motion;
            if(Street) ui.Panorama(Roads[Trip.Zone],Trip.Round*.5f,207,151,800,450);
            else ui.Art(Venue,-1,207,151,800,450);
            ui.NextGroup();
            ui.Box(207,151,800,450,Ink,0,.21f);
            if(!self) {
                int actor=switched?partner:h.From;
                var main=PlaybackPose(beat,actor,switched?h.PartnerVerb:h.Verb,origin+advance,feet,pair?228:252);
                var other=pair?PlaybackPose(beat,partner,h.PartnerVerb,338+advance*.61f,449,170):default;
                if(feedback>0 && beat.Motion<3.8f && beat.Age> -HitBeat.Flight) {
                    var target=new Vector2(baseX-58,438);
                    if(pair) PlaybackTrail(beat,other,partner,target,true);
                    PlaybackTrail(beat,main,actor,target,false);
                }
                if(pair) PlaybackSender(other,partner,-1);
                PlaybackSender(main,actor,mark.By);
            }
            float lift=motion*((hard?59:35)*beat.RecoilLift+(hit?0:17*Hop(beat.Age/6)));
            var person=new Figure {
                Ground=new Vector2(dest,feet),Size=247,Left=true,Lift=lift,
                Tilt=hit?(-12*beat.Knock-5*beat.ContactPush)*motion:0,
                Pose=hit && beat.Motion<beat.Footfall?3:hit && beat.Braking?4:
                    h.Delta>0 && beat.Landed?1:0
            };
            if(self && !beat.Landed && h.From>=0 && feedback>1 && (uint)(h.Verb-5)<4)
                PreviewGesture(ref person,game.Players[h.From].Hero,h.Verb-5,CardPoseAt(h.Verb-5)*Smooth((beat.Age+5)/5));
            ui.Oval(dest,feet,191,28,Ink,opacity:.5f);
            DrawPhotoFighter(person,h.To,mark.To,false,hit && beat.Motion<beat.Footfall);
            ui.NextGroup();
            if(beat.Landed) {
                PlaybackImpact(beat,person);
                PlaybackHeading(beat);
            }
            string sender=PhotoActor(h.From,mark.By);
            if(partner>=0) sender+=" + "+PhotoPlayer(partner);
            int tone=beat.Landed?ResultInk(h):Milk;
            if(self) {
                ui.Badge(404,548,408,44,Ink,9);
                ui.Words(sender,414,548,388,44,25,Sun);
            } else {
                ui.Badge(225,548,401,44,Ink,9);
                ui.Words(sender,234,548,383,44,23,Sun);
                ui.Badge(635,548,350,44,Ink,9);
                ui.Words(PhotoActor(h.To,mark.To),647,548,326,44,23,tone);
            }
        }

        Figure PlaybackPose(HitBeat beat,int actor,int verb,float x,float feet,float size)
        {
            var f=new Figure {Ground=new Vector2(x,feet),Size=size,Pose=beat.Landed?2:4};
            if(feedback>1) {
                if(actor>=0 && (uint)(verb-5)<4) {
                    float cut=CardPoseAt(verb-5);
                    float tick=beat.Landed?cut+(12-cut)*Smooth(beat.Motion/7):cut*Smooth(1+beat.Age/5);
                    f.Pose=0;
                    PreviewGesture(ref f,game.Players[actor].Hero,verb-5,tick);
                } else {
                    f.Tilt=11*beat.Thrust;
                    f.Lift=17*Hop((beat.Age+4)/6);
                }
            }
            return f;
        }

        void PlaybackSender(Figure f,int actor,int unit)
        {
            ui.Oval(f.Ground.x,f.Ground.y,f.Size*.79f,f.Size*.12f,Ink,opacity:.5f);
            DrawPhotoFighter(f,actor,unit,true,false);
        }

        void PlaybackTrail(HitBeat beat,Figure f,int actor,Vector2 target,bool assist)
        {
            var h=beat.Hit;
            var origin=actor>=0 && (f.Pose==2 || f.Pose==5)?
                WeaponPoint(f,game.Players[actor].Hero):f.Chest+Vector2.right*(f.Size*.19f);
            float u=beat.FlightProgress,fade=1-Smooth(beat.Motion/3.8f);
            var path=new FlightTrail(origin,target,assist?68: -86,u,fade);
            float bright=fade*(feedback==2?1:.57f);
            if(h.Delta>0) {
                ui.Stroke(path.Tail,path.Control,path.Tip,12,h.To>=0?Mint:Coral,bright);
                if(!beat.Landed) ui.Prop(ParkProp.Hearts,path.Tip,61,61,18-42*u);
            } else if(h.Delta<0) {
                int style=Weapon(actor);
                if(!assist && CounterKick(h)) {
                    ReturnFlight(path,style,bright,beat.Motion);
                    return;
                }
                var material=actor<0?NightMaterial(beat,turnJournal.StreetAt(beat.Index).By):MaterialHit.None;
                Slash(path.Tail,path.Control,path.Tip,assist?16:beat.Heavy?28:21,style,bright,material);
            } else if(!beat.Landed) ui.Stroke(path.Tail,path.Control,path.Tip,6,Milk,.7f*bright);
        }

        void PlaybackImpact(HitBeat beat,Figure body)
        {
            var h=beat.Hit;
            int style=ImpactInk(beat,turnJournal.StreetAt(beat.Index).By);
            var point=body.Chest-new Vector2(body.Size*.24f,0);
            if(feedback>0 && h.Delta!=0) {
                float scale=feedback==1?.4f:beat.Heavy?.75f:.62f;
                int verb=ContactGesture(h,style);
                if(h.Delta>0) style=h.To<0?8:7;
                var edge=h.Delta<0 && h.To>=0?FaceEdge(body,Weapon(h.To),scale,ref point):default;
                ui.Contact(style,point,Vector2.right,scale,.07f+beat.Motion/5.8f,1,true,edge,verb);
            }
        }

        void PlaybackHeading(HitBeat beat)
        {
            var h=beat.Hit;
            int spill=turnJournal.StreetAt(beat.Index).Spill;
            string result=h.Delta<0?(beat.RivalBackfire?"자폭!":h.From<0 && h.To>=0?"피격!":
                h.Blunder?"오발!":h.From==h.To?"자기 피해":"명중!"):
                h.Delta>0?(h.To>=0?"회복!":"적 회복!"):ContactSignal(h) switch {
                    FloorSignal.Full=>"체력 가득",FloorSignal.Cancel=>"상쇄!",FloorSignal.Stop=>"방어!",_=>"변화 없음"
                };
            if(spill!=0) result=(NightCatalog.Bits(spill)+1)+"마리 합계";
            int ink=ResultInk(h);
            float pop=feedback>1?Hop(beat.Age/3):0;
            ui.Badge(623,77,352,64,Ink,11);
            ui.Words(result,637,77,178,60,30,ink);
            ui.Words(Plus(h.Delta),828,75-2*pop,129,63,43,Milk,border:3,rotation:4*pop);
        }
    }
}
