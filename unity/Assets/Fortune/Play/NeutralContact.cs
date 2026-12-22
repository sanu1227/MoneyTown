using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // The blocked dispenser pops its last heart back into the slot.
        // Keep every part inside the space set aside for the word and icon.
        internal void FullHeart(float hop)
        {
            var p=new Vector2(-1,1-15*hop);
            var y=Vector2.up;
            Box(new Vector2(0,11),Vector2.right,13,4,Sun);
            Box(new Vector2(0,11),Vector2.right,10,2,Ink);
            float r=13+4*hop;
            Heart(p,r+5,Ink);
            Heart(p,r+2,Sun);
            Heart(p,r,Raspberry);
            Heart(p+2*y,r-1,Ruby);
            Disk(p+new Vector2(-.52f,-.53f)*r,2.9f,White,2);
            if(hop>.28f) {
                for(int i=-1;i<=1;i+=2) {
                    var direction=new Vector2(i*.8f,-.6f);
                    var tip=p+direction*26;
                    Box(tip,direction,6*hop,3,Ink);
                    Box(tip,direction,5*hop,1.6f,Milk);
                }
            }
        }

        // A striped rubber guard. Compress the middle on a stop. Open the
        // seam when the strike punches through the remaining protection.
        internal void Bumper(float side,float bounce,float gap)
        {
            for(int half=-1;half<=1;half+=2) {
                Vector2 Rim(float t,float edge)
                {
                    float curve=t*t;
                    float x=27-36*curve+bounce*(1-curve)+edge*(1-.43f*curve);
                    float y=gap+(49+.72f*edge-5*gap/16)*t;
                    return new Vector2(side*x,half*y);
                }
                for(int i=0;i<10;i++) {
                    float a=i*.1f,b=(i+1)*.1f;
                    Quad(Rim(a,13),Rim(b,13),Rim(b,-13),Rim(a,-13),Ink);
                    if(i==9 || i==0 && gap>0) continue;
                    bool stripe=i<2 || i==6 || i==7;
                    Quad(Rim(a,9),Rim(b,9),Rim(b,-9),Rim(a,-9),stripe?Milk:0x12d6ec);
                    Quad(Rim(a,-3),Rim(b,-3),Rim(b,-9),Rim(a,-9),stripe?Sky:Blue);
                    if(!stripe) Quad(Rim(a,7),Rim(b,7),Rim(b,4),Rim(a,4),Milk);
                }
                if(bounce>1 || gap>2) {
                    var p=new Vector2(side*(48+bounce+gap*.5f),half*(9+gap));
                    var u=new Vector2(side*.8f,half*.6f);
                    Box(p,u,12,5,Ink);
                    Box(p,u,9,2,Sun);
                }
            }
        }
    }

    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int bumperAt;
        float bumperGap,bumperBounce;
        float heartHop;
#endif
        static float ShieldSide(Vector2 push,bool left) =>
            Mathf.Abs(push.x)>.22f?-Mathf.Sign(push.x):left?-1:1;

        // The rim compresses and the recipient gives way on the same frame.
        // The two springs reverse together. The body settles more slowly.
        static float GuardSpring(float age,float damping) =>
            Mathf.Cos(1.5f*age)*Mathf.Exp(-damping*age);

        void HoldShield(ref Figure body,HitBeat beat,Vector2 push)
        {
            var hit=beat.Hit;
            float age=beat.Motion;
            if(feedback==0 || age>=4 || ShowingHistory || Cancelled(hit)) return;
            float side=ShieldSide(push,body.Left);
            float load=GuardSpring(age,.46f)*(1-Smooth((age-2)/2));
            float force=(hit.Blocked>=2?9:6.5f)*StyleAmount;
            if(hit.To<0) {
                // Rotate the drawing around its base. The cart, key, shadow
                // and health gauge stay on their own track.
                body.ResponseLean=side*force*load*(Street?1:.64f);
                return;
            }
            // A blocked runner can take a step during the rebound. Carry the
            // shoulder turn into the stride without planting a moving shoe.
            bool planted=body.Pose==0 && Mathf.Abs(body.Tilt)<=.01f;
            if(!planted && body.Pose!=1) return;
            if(planted && feedback==2 && age<3.2f) {
                body.Pose=PoseFrame.Brace;
                body.Left=side<0;
                body.Step=0;
                strokes[hit.To]=-1;
            }
            body.ResponseLean=side*force*load;
            body.Tilt+=body.ResponseLean;
            if(planted) PlantFoot(ref body,game.Players[hit.To].Hero);
        }

        void DrawBumper(HitBeat beat,Vector2 push)
        {
            var h=beat.Hit;
            if(!beat.Landed || h.Blocked<=0 || h.Delta>0 || beat.Motion>=6 ||
                ShowingHistory || Cancelled(h)) return;
            var body=Body(h.To);
            float side=ShieldSide(push,body.Left);
            float t=beat.Motion/6;
            float strength=feedback==2?1:feedback==1?.45f:0;
            float bounce=-14*strength*GuardSpring(beat.Motion,5f/6);
            float gap=beat.Damaging?5+strength*13*Smooth(t*1.6f):0;
            // Let the two halves clear both the silhouette and the contact
            // ink. Street sprites are often almost as wide as they are tall.
            float size=Mathf.Clamp(1.1f*body.Size,132,230);
            float offset=body.Size*(Street && h.To<0?.46f:.375f);
            if(beat.Damaging) offset+=size*(.09f+strength*.1f*Smooth(t*2));
            Vector2 center=body.Chest+new Vector2(side*offset,0);
            float edge=.43f*size;
            center.x=Mathf.Clamp(center.x,side<0?edge:0,side<0?1600:1600-edge);
            ui.Bumper(center,size,side,bounce,gap,1-Smooth((t-.57f)/.43f));
#if FESTIVAL_PROBE
            bumperAt=h.At;
            bumperGap=gap;
            bumperBounce=bounce;
#endif
        }

        // A tether, not a stream of sweets. An absorbed attack, a full
        // recovery and a status change don't add a single HP.
        void NeutralPath(HitBeat beat,Vector2 from,Vector2 to)
        {
            if(beat.Motion>=4 || beat.FlightProgress<=0) return;
            float travel=beat.FlightProgress,bend=PathBend(beat,from,to);
            Vector2 tip=Vector2.Lerp(from,to,travel)+Vector2.down*(.5f*bend*Hop(travel));
            Vector2 mid=Vector2.Lerp(from,(from+to)*.5f+Vector2.down*bend,travel);
            float opacity=1-Smooth(beat.Motion/4);
            ui.Stroke(from,mid,tip,12,Ink,opacity);
            ui.Stroke(from,mid,tip,6,Milk,opacity);
        }

        static int ZeroInk(FloorSignal sign) =>
            sign==FloorSignal.Full?Milk:sign==FloorSignal.Trigger?Sun:sign==FloorSignal.Cancel?0xffb1c4:0x90dfff;

        void NeutralBadge(FloorSignal sign,string text,float x,float y,float opacity,float age)
        {
            int ink=ZeroInk(sign);
            ui.Box(x-71,y-31,142,62,Ink,8,opacity);
            ui.Box(x-66,y-26,132,52,ink,7,opacity);
            ui.Box(x-61,y-22,38,44,Ink,5,opacity);
            var p=new Vector2(x-42,y);
            switch(sign) {
                case FloorSignal.Full:
                    float hop=feedback<2?0:Hop(age/3.2f)+.19f*Hop((age-3.2f)/1.7f);
                    ui.FullHeart(p,hop,opacity);
#if FESTIVAL_PROBE
                    heartHop=hop;
#endif
                    break;
                case FloorSignal.Stop:
                    for(int i=-1;i<=1;i+=2) ui.Box(p.x+i*7-3,p.y-12,6,24,ink,0,opacity);
                    break;
                case FloorSignal.Cancel:
                    for(int i=-1;i<=1;i+=2) ui.Box(p.x-14,p.y-3,28,6,ink,0,opacity,45*i);
                    break;
                default:
                    for(int i=0;i<3;i++) ui.Box(p.x-14,p.y-3,28,6,ink,0,opacity,60*i);
                    break;
            }
            ui.Words(text,x-24,y-24,85,45,text.Length>3?29:33,Ink,opacity:opacity);
        }

        static int NeutralIndex(FloorSignal sign) => sign==FloorSignal.Stop?0:sign==FloorSignal.Cancel?1:
            sign==FloorSignal.Trigger?2:3;

        static AudioClip NeutralCue(int i)
        {
            var s=new float[Hz/3];
            if(i==0) {
                Note(s,0,338,.12f,.35f,1);
                Note(s,.006f,1216,.24f,.28f,2);
                Note(s,.017f,1744,.15f,.17f,2);
                return Clip("방패 튕김",s);
            }
            if(i==1) {
                Note(s,0,846,.064f,.30f,3);
                Note(s,.026f,447,.085f,.34f,3);
                Note(s,.075f,207,.113f,.29f,1);
                return Clip("테이프 끊김",s);
            }
            if(i==2) {
                Note(s,0,290,.048f,.32f,1);
                Note(s,.025f,929,.16f,.28f,2);
                Note(s,.091f,929,.14f,.24f,2);
                return Clip("효과 스위치",s);
            }
            // One cue, two dry clicks. The second is the return to the slot.
            Note(s,0,540,.087f,.32f,1);
            Note(s,.004f,1920,.047f,.16f,2);
            Note(s,.145f,360,.116f,.27f,1);
            Note(s,.151f,1220,.052f,.13f,3);
            return Clip("하트 반납",s);
        }
    }
}
