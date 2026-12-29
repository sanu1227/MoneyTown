using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    // Color runs from the inked outside edge to the hot center. These
    // indices are shared with ContactArt, including the two candy colors.
    internal readonly struct SparkColors
    {
        public readonly int Edge,Fire,Core;
        public SparkColors(int edge,int fire,int core)
        {
            Edge=edge;
            Fire=fire;
            Core=core;
        }

        public static readonly SparkColors Guard=new SparkColors(0x1254cf,0x258eff,0x62fcff);
        static readonly SparkColors[] paint={
            new SparkColors(0xa50034,0xff1531,0xffbf1e), // Hammer
            new SparkColors(0x2819ae,0x0078ff,0x32fffe), // Tambourine
            new SparkColors(0xc90e6f,0xffad06,0xfffa7a), // Popcorn
            new SparkColors(0x4517b9,0xc52aff,0xffadfa), // Kick
            new SparkColors(0xac2540,0xff601e,0xffdd34),
            new SparkColors(0x9e1250,0xff2440,0xffb74d),
            new SparkColors(0x911327,0xf74013,0xffdc6e),
            new SparkColors(0x00749c,0x00f8c0,0xd6ff65),
            new SparkColors(0xb70c58,0xff4081,0xffd071)
        };
        public static SparkColors For(int style)
        {
            if((uint)style<paint.Length) return paint[style];
            int material=style-RivalImpact.First;
            if((uint)material<(int)MaterialHit.Count)
                return new SparkColors(RivalImpact.Paint[material],RivalImpact.Light[material],Board.Milk);
            return paint[0];
        }
    }

    public sealed partial class FestivalGame
    {
        SparkShow stageLights;

        // The one reserved mesh lives behind the actors, like the existing
        // shock lines. Only use the arcs that were actually sent this draw.
        SparkShow StageLights(HitBeat beat,Vector2 point,Vector2 push,Vector2 floor)
        {
            var h=beat.Hit;
            if(feedback!=2 || ShowingHistory || beat.Age < -HitBeat.Flight || beat.Age>=14 ||
                h.Delta==0 && h.Blocked==0) return null;
            // Never signal the recipient, severity or win during flight.
            // A loopy self-hit has no path until it actually makes contact.
            int style=beat.Landed? h.Delta>0? h.To<0?8:7 : ImpactInk(beat) : 0;
            int other=beat.Landed && h.Partner>=0?Weapon(h.Partner):-1;
            var b=Body(h.To);
            int part=beat.Landed && h.Delta<0?PartSource(h):-1;
            var hue=beat.Landed && h.Delta==0?SparkColors.Guard:part>=0?PartColors(part):SparkColors.For(style);
            if(beat.Landed) {
                float time=beat.ContactAge;
                float falloff=beat.Thrown?1-Smooth((time-8)/5.7f):1-Smooth(beat.Motion/(beat.Heavy?9:8));
                float level=falloff*(beat.Heavy?1:h.Delta>0?.71f:.57f);
                float travel=1-Mathf.Pow(1-Mathf.Clamp01(time/(beat.Heavy?9.2f:7)),2);
                float wave=beat.Damaging?level*(1-Smooth((time-3.4f)/5)):0;
                ui.LightStage(point,floor,b.Size,hue,level,travel,wave,time*.48f,
                    level*(beat.Heavy?1:.41f),CameraMoves);
            }
            var show=ui.ReserveSparks();
            show.Prepare(beat,point,push,floor,beat.Thrown?floorContact:floor,b.Size,style,other,hue,
                beat.Landed && h.Delta<0?ContactGesture(h,style):0);
            return show;
        }

        static SparkColors PartColors(int code)
        {
            int family=PartImpact.Family(code);
            return new SparkColors(PartImpact.Shade[family],Tints[family],Board.Milk);
        }

        void LightTrail(FlightTrail trail,SparkColors hue,float fade)
        {
            if(stageLights!=null && fade>0 && (trail.Tip-trail.Tail).sqrMagnitude>18*18)
                stageLights.Trace(trail.Tail,trail.Control,trail.Tip,hue,fade);
        }
    }

    // One pooled Graphic per exchange. There is no particle simulation:
    // seeking a replay, a catch-up draw and a paused contact are absolute.
    public sealed class SparkShow : MaskableGraphic
    {
        struct Trail
        {
            public Vector2 Start,Bend,End;
            public SparkColors Hue;
            public float Fade;

            public void Draw(SparkInk ink,float power,float time,bool flying)
            {
                if(Fade>0) ink.Comet(Start,Bend,End,Hue,Fade,power,time,flying);
            }
        }

        Trail first,second;
        SparkShow lens;
        Vector2 origin,axis,ground,land;
        Rect lettering;
        SparkColors colors;
        int style,partner,gesture;
        float age,motion,scale,force;
        bool heavy,finish,heal,guard,loss,charging,carrying,followThrough;

        internal void Prepare(HitBeat beat,Vector2 point,Vector2 push,Vector2 feet,Vector2 current,
            float size,int source,int assist,SparkColors hue,int verb)
        {
            lens=null;
            charging=carrying=false;
            first=second=default;
            lettering=default;
            origin=point;
            axis=push.sqrMagnitude>.01f?push.normalized:Vector2.right;
            ground=feet;
            land=current;
            style=source;
            partner=assist;
            gesture=verb;
            colors=hue;
            age=beat.ContactAge;
            motion=beat.Motion;
            // A declared flight never gets a bigger wake for a future KO.
            heavy=beat.Landed && beat.Heavy;
            finish=beat.Thrown;
            loss=finish && beat.Hit.To>=0;
            heal=beat.Landed && beat.Hit.Delta>0;
            guard=beat.Landed && beat.Hit.Delta==0;
            force=beat.Landed?beat.Power:.82f;
            scale=Mathf.Clamp(.78f+size*.0015f,.93f,1.22f);
            SetVerticesDirty();
        }

        internal void Charge(Vector2 tip,Vector2 feet,float size,SparkColors hue,float t,float alpha,int verb,float side)
        {
            lens=null;
            charging=true;
            carrying=false;
            lettering=default;
            origin=tip;
            gesture=verb;
            axis=new Vector2(side,0);
            ground=feet;
            scale=size;
            colors=hue;
            motion=t;
            force=alpha;
            SetVerticesDirty();
        }

        internal void Trace(Vector2 tail,Vector2 bend,Vector2 tip,SparkColors hue,float fade)
        {
            var path=new Trail { Start=tail,Bend=bend,End=tip,Hue=hue,Fade=fade };
            if(first.Fade>0) second=path;
            else first=path;
        }

        internal void Carry(Vector2 torso,Vector2 grip,int hero,float size,bool left,
            float travel,float clock,bool returning)
        {
            charging=false;
            carrying=true;
            followThrough=returning;
            lens=null;
            lettering=default;
            origin=torso;
            axis=new Vector2(left?-1:1,0);
            ground=grip;
            style=hero;
            scale=size;
            motion=travel;
            age=clock;
            SetVerticesDirty();
        }

        internal void LeaveSpace(Rect value) => lettering=value;

        internal void CatchLight(SparkShow subject)
        {
            lens=subject;
            SetVerticesDirty();
        }

#if FESTIVAL_PROBE
        internal int DrawnVertices {get; private set;}
        internal bool Resolved => age>=0;
        internal int GestureId => gesture;
        internal int CrashId => Resolved && heavy && !charging && !guard && !heal && style>=RivalImpact.First?style-RivalImpact.First:-1;
        internal int HealId => Resolved && !charging && heal?style:-1;
        internal int RivalId => Resolved && !charging && !guard && !heal && style>=4 && style<=6?style-4:-1;
#endif
        internal int DuetId => !charging && !carrying && age>=0 && !guard && !heal?Duo.Find(style,partner):-1;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Draw(mesh);
#if FESTIVAL_PROBE
            DrawnVertices=mesh.currentVertCount;
#endif
        }

        void Draw(VertexHelper mesh)
        {
            bool luminous=material!=defaultMaterial;
            if(lens!=null) {
                new SparkInk(mesh,lens.lettering,luminous).Glass(lens.origin,lens.axis,lens.colors,
                    lens.age,lens.motion,lens.scale,lens.heavy,lens.finish,lens.heal);
                return;
            }
            var ink=new SparkInk(mesh,lettering,luminous);
            if(carrying) {
                ink.HandArc(origin,ground,style,scale,axis.x,motion,age,followThrough);
                return;
            }
            if(charging) {
                ink.Gather(origin,ground,scale,colors,motion,force,gesture,axis.x);
                return;
            }
            if(age>=0)
                ink.Impact(origin,axis,ground,land,style,partner,gesture,colors,age,motion,scale,force,heavy,finish,loss,heal,guard);
            first.Draw(ink,force,age,age<0);
            second.Draw(ink,force,age,age<0);
        }
    }
}
