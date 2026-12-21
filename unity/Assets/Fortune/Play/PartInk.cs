using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    // This is the source of the impact on screen, never a prediction from
    // the player's inventory. A recipe combines two skills of the same family.
    internal static class PartImpact
    {
        internal const int First=RivalImpact.First+(int)MaterialHit.Count;
        internal static readonly int[] Shade={0xe11833,0x1363bf,0xd3630b,0xd61472,0xc60e21,0x6a31ce,
            0x5727c8,0x068a75,0x02745c,0x95109e,0xe17905,0x196cba,0x1354bf,0xc70f3e,0x8d33c7,0xcb3921};
        internal static int Family(int code)
        {
            if((uint)code<C.FormBase) return code/C.PerFamily;
            if((uint)(code-C.FormBase)<C.SuitBase-C.FormBase) return (code-C.FormBase)/2;
            if((uint)(code-C.SuitBase)<C.MachineBase-C.SuitBase) return (code-C.SuitBase)/2;
            return NightRecipe.Is(code)?(code-NightRecipe.Start)/3:-1;
        }

        internal static int Other(int code,int family) =>
            code>=C.FormBase && code<C.SuitBase && (code&1)==1?C.Partners[family]:family;

        internal static bool Special(int code) => code>=C.FormBase || code%C.PerFamily==12;
    }

    public sealed partial class FestivalGame
    {
        // Tickets, duets, tape and other special actions have their own
        // projectile. A basic hit can draw a card without firing it.
        int PartSource(Impact h) => feedback<2?-1:ActivePart(h);

        int ActivePart(Impact h)
        {
            if(!OnNight || h==null || h.From<0 || h.Partner>=0 || h.Delta==0 ||
                h.Source<=0 || ShowingHistory) return -1;
            int code=HitItem(h);
            if(code<0 || ClauseHit(h) || BroadcastHit(h) || HasPair(h)) return -1;
            return code;
        }

        // Use the item's existing flight arc. A thin secondary ribbon traces
        // the partner family of a two-family transformation. Healing keeps
        // its candy trail so a heal on an enemy still reads as a heal.
        void PartFlight(HitBeat beat,int code,Vector2 from,Vector2 point)
        {
#if FESTIVAL_PROBE
            sentPart=code;
#endif
            float t=beat.FlightProgress,alpha=1-Smooth(beat.Motion/4);
            int family=PartImpact.Family(code),other=PartImpact.Other(code,family);
            float bow=PathBend(beat,from,point);
            var tip=Vector2.Lerp(from,point,t)+Vector2.down*(bow*Hop(t)*.5f);
            var start=Vector2.Lerp(tip,from,alpha);
            var bend=(start+tip)*.5f+Vector2.down*(bow*t*t*alpha);
            float w=(PartImpact.Special(code)?28:23)*beat.Power;
            ui.Stroke(start,bend,tip,w+4,Ink,alpha);
            ui.Stroke(start,bend,tip,w,PartImpact.Shade[family],alpha);
            ui.Stroke(start,bend,tip,w*.62f,Tints[family],alpha);
            ui.Stroke(start,bend,tip,w*.20f,White,alpha);
            if(family==other) return;
            var offset=Behind((tip-start).normalized)*w*alpha;
            ui.Stroke(start+offset,bend+offset*2,tip,w*.43f,Ink,alpha);
            ui.Stroke(start+offset,bend+offset*2,tip,w*.30f,Tints[other],alpha);
        }
    }

    internal readonly partial struct DuoArt
    {
        void PartMark(int family,Vector2 p,Vector2 axis,float r,float t)
        {
            int paint=PartImpact.Shade[family],paper=FestivalGame.Tints[family];
            var v=new Vector2(-axis.y,axis.x);
            var up=Vector2.up;
            var right=Vector2.right;
            switch(family) {
                case 0: // firework with a short fuse and a white hot centre
                    InkFlare(p,axis,r*1.75f,7,Ink);
                    InkFlare(p,axis,r*1.45f,7,paint);
                    InkFlare(p,v,r,5,Sun);
                    Glint(p,r*.78f);
                    break;
                case 1: // mechanical paw
                    Disk(p,r*.81f,Ink,2);
                    Disk(p,r*.64f,paper,2);
                    for(int i=-1;i<=1;i++) {
                        var pad=p+UnitTurn(axis,i*.71f)*r*1.08f;
                        Disk(pad,r*.44f,Ink,2);
                        Disk(pad,r*.29f,i==0?Milk:paper,2);
                    }
                    break;
                case 2: // shield
                    for(int i=0;i<3;i++) {
                        var d=r*(1-.23f*i);
                        int c=i==0?Ink:i==1?paper:paint;
                        Box(p-up*d*.42f,right,d,.47f*d,c);
                        Quad(p-(right+up*.49f)*d,p+up*1.14f*d,p+(right-up*.49f)*d,p-up*.36f*d,c);
                    }
                    Box(p,right,.44f*r,.12f*r,Milk);
                    break;
                case 3:
                    for(int i=0;i<3;i++) {
                        float d=(1.12f-i*.15f)*r,h=(.55f-.16f*i)*r;
                        int c=i==0?Ink:i==1?paint:White;
                        Box(p,axis,d,h,c);
                        Box(p,v,d,h,c);
                    }
                    break;
                case 4: // return strike, twin chevrons point back at the centre
                    for(int i=0;i<2;i++) {
                        var top=p+axis*r*(1-i*1.12f);
                        for(int j=-1;j<=1;j+=2) {
                            var slant=(axis+j*v).normalized;
                            Box(top-slant*r*.60f,slant,r*.91f,.35f*r,Ink);
                            Box(top-slant*r*.65f,slant,r*.73f,.18f*r,i==0?Sun:paper);
                        }
                    }
                    break;
                case 5:
                    for(int i=1;i>=0;i--) {
                        var copy=p+(axis+v)*((i-.5f)*r*.72f);
                        Box(copy,axis,r*.84f,r,Ink);
                        Box(copy,axis,r*.68f,r*.84f,i==1?paint:paper);
                        Box(copy,axis,r*.43f,r*.57f,Milk);
                    }
                    break;
                case 6:
                    for(int i=0;i<2;i++) {
                        var x=axis*(i==0?1.63f:1.29f)*r;
                        var y=v*(i==0?.86f:.63f)*r;
                        Quad(p-x-y*.11f,p-x*.14f-y,p+x*.19f+y*.39f,p-x*.22f+y*.52f,i==0?Ink:Sun);
                        Quad(p+x+y*.11f,p+x*.14f+y,p-x*.19f-y*.39f,p+x*.22f-y*.52f,i==0?Ink:Sun);
                    }
                    break;
                case 7: // spinning minute hand
                    Disk(p,r*1.12f,Ink,2);
                    Disk(p,r*.93f,paint,2);
                    Disk(p,r*.75f,White,2);
                    Box(p+right*(.23f*r),right,.32f*r,.09f*r,Ink);
                    var hand=UnitTurn(up,t*5);
                    Box(p+hand*(.31f*r),hand,.4f*r,.12f*r,Ink);
                    break;
                case 8:
                    for(int i=0;i<2;i++) {
                        float radius=r*(i==0?1.08f:.86f);
                        int c=i==0?Ink:paper;
                        InkArc(p,axis,radius,radius,0,4.86f,(i==0?.57f:.39f)*r,c);
                        PaperRay(p-axis*r*.75f-v*radius*.92f,axis,1.48f*radius,.77f*radius,c);
                    }
                    break;
                case 9:
                    var stem=UnitTurn(up,.23f+t*.5f);
                    for(int i=0;i<2;i++) {
                        int c=i==0?Ink:paper;
                        Box(p+stem*r*.41f,stem,(1.1f-i*.13f)*r,(.29f-.13f*i)*r,c);
                        PaperRay(p+stem*r*1.32f,right,(1.04f-i*.16f)*r,(.44f-i*.13f)*r,c);
                        Disk(p-stem*r*.58f-right*r*.36f,r*(.74f-i*.19f),c,2);
                    }
                    break;
                case 10:
                    Box(p,axis,r,r,Ink);
                    Box(p,axis,r*.82f,r*.82f,Sun);
                    for(int i=-1;i<=1;i++) Disk(p+(axis+v)*i*r*.48f,r*.22f,Ink,3);
                    break;
                case 11:
                    for(int pass=0;pass<2;pass++) for(int i=-1;i<=1;i+=2) {
                        var origin=p+axis*(r*.59f*i);
                        float d=r*(pass==0?1.06f:.9f);
                        InkArc(origin,axis,d,d*.76f,-1.1f,6.15f,(pass==0?.44f:.24f)*r,pass==0?Ink:i<0?Sun:paper);
                    }
                    break;
                case 12:
                    for(int k=0;k<6;k++) {
                        var tip=UnitTurn(axis,k*Mathf.PI/3);
                        PaperRay(p,tip,r*1.47f,r*.41f,Ink);
                        PaperRay(p,tip,r*1.27f,r*.27f,paper);
                    }
                    Glint(p,r*.73f);
                    break;
                case 13:
                    for(int pass=0;pass<2;pass++) {
                        var centre=p+axis*r*.16f;
                        float h=r*(pass==0?.51f:.31f);
                        int c=pass==0?Ink:paint;
                        InkArc(centre,axis,.75f*r,.75f*r,1.1f,4.1f,h*1.15f,c);
                        for(int i=-1;i<=1;i+=2) {
                            var arm=centre+(axis*.46f+v*(i*.72f))*r;
                            Box(arm,axis,(pass==0?.72f:.61f)*r,h,c);
                            if(pass==1) Box(arm+.42f*r*axis,axis,.19f*r,h,i<0?Sky:White);
                        }
                    }
                    break;
                case 14:
                    var stringEnd=UnitTurn(-up,.5f*axis.x);
                    Box(p+stringEnd*r,stringEnd,.87f*r,r*.11f,Ink);
                    Disk(p,r*1.06f,Ink,2);
                    Disk(p,r*.89f,paint,2);
                    Disk(p+(up-right)*r*.32f,r*.28f,paper,3);
                    break;
                case 15:
                    for(int pass=0;pass<2;pass++) {
                        int c=pass==0?Ink:paper;
                        float h=r*(pass==0?.29f:.15f);
                        Box(p+axis*(.53f*r),axis,(1.1f-pass*.13f)*r,h,c);
                        Box(p-axis*(.52f*r),v,(1.04f-pass*.09f)*r,h,c);
                        for(int i=-1;i<=1;i++)
                            Box(p+(v*i*.76f-axis*.95f)*r,axis,(.53f-pass*.12f)*r,h,c);
                    }
                    break;
            }
        }

        // Shape as well as hue should distinguish two effects in rapid
        // succession. Static contact frames share the same geometry.
        void PartWake(int family,Vector2 push,float ring,float t,bool combo)
        {
            int paint=PartImpact.Shade[family],light=FestivalGame.Tints[family];
            float expand=t*(2-t),r=1-t;
            float wide=(combo?15:11)*(1-.46f*t);
            var dir=UnitTurn(push,.19f+.5f*expand);
            switch(family) {
                case 0: case 4: case 6: case 12:
                    // Fireworks fan out, electricity forks, ice splinters
                    // and a counter sends the trail back into the ring.
                    int rays=family==0?6:family==6?3:4;
                    for(int i=0;i<rays;i++) {
                        float a=(i-(rays-1)*.5f)*2.51f/rays;
                        var axis=UnitTurn(dir,a-.11f);
                        float length=ring*(1.17f+(i%2==0?.22f:0));
                        var root=axis*(ring*(.09f+.36f*expand));
                        var tip=axis*length;
                        if(family==4) (root,tip)=(tip,root);
                        float w=wide*(family==6?1.11f:family==0?.48f:.91f);
                        Vector2 lead=(tip-root).normalized;
                        if(family==6) {
                            var cross=new Vector2(-axis.y,axis.x)*22;
                            var mid=Vector2.Lerp(root,tip,.45f)+cross;
                            var next=Vector2.Lerp(root,tip,.38f)-cross;
                            for(int j=0;j<3;j++) {
                                var start=j==0?root:j==1?mid:next;
                                var stop=j==0?mid:j==1?next:tip;
                                float half=.5f*(stop-start).magnitude;
                                var unit=(stop-start).normalized;
                                Box((start+stop)*.5f,unit,half+2,w,Ink);
                                Box((start+stop)*.5f,unit,half+1,w*.76f,light);
                            }
                        } else {
                            float span=Vector2.Distance(root,tip);
                            PaperRay(root,lead,span,w+3,Ink);
                            PaperRay(root,lead,span-5,w,paint);
                            PaperRay(root,lead,span-13,w*.55f,family==0?Sun:light);
                            if(family==0) Disk(tip,5*r,Milk,3);
                        }
                    }
                    return;
                case 1: case 5: case 10: case 15:
                    for(int i=-1;i<=1;i+=2) {
                        var axis=UnitTurn(dir,i*.77f);
                        var p=axis*ring*.86f;
                        float width=ring*.42f;
                        Box(p,axis,wide+2,width+3,Ink);
                        Box(p,axis,wide,width,paint);
                        Box(p+axis*3,axis,wide*.53f,width,light);
                        Disk(p+axis*24,6*r,Milk,3);
                    }
                    return;
                default:
                    float arc=combo?2.79f:2.21f;
                    float minor=family==13?ring*.57f:ring*.92f;
                    float from=-arc*.5f;
                    InkArc(Vector2.zero,dir,ring,minor,from,arc,wide+3,Ink);
                    InkArc(Vector2.zero,dir,ring,minor,from,arc,wide,paint);
                    InkArc(Vector2.zero,dir,ring+3,minor+3,from,arc,wide*.48f,light);
                    if(family==3 || family==14) {
                        for(int i=-1;i<=1;i++) {
                            float step=ring*(1.21f-.05f*i);
                            var p=UnitTurn(dir,i*.79f-.28f)*step+Vector2.up*(expand*36);
                            float size=(12+i*3)*r;
                            Disk(p,size+2,Ink,2);
                            Disk(p,size,light,2);
                            Disk(p+Vector2.up*size*.35f,size*.43f,Milk,3);
                        }
                    } else if(family==8 || family==9 || family==13)
                        InkArc(Vector2.zero,dir,ring*.67f,minor*.66f,from,arc,wide*.33f,Milk);
                    return;
            }
        }

        // One pooled mesh behind the recipient. The small mark in front
        // still carries the attacker's contact pose or the + healing symbol.
        internal void PartBurst(int code,Vector2 push,float t)
        {
            int family=PartImpact.Family(code),other=PartImpact.Other(code,family);
            bool combo=PartImpact.Special(code);
            float expand=t*(2-t),r=1-t;
            float ring=72+61*expand;
            for(int side=-1;side<=1;side+=2) {
                int color=side<0?family:other;
                int light=FestivalGame.Tints[color];
                PartWake(color,push*side,ring,t,combo);
                for(int j=-1;j<=1;j++) {
                    var axis=UnitTurn(push*side,j*.9f+.19f+.5f*expand);
                    var p=axis*(ring+((j==0?42:21)+side*9)*(1-.41f*t));
                    float length=(j==0?77:64)*(1-.57f*t);
                    var root=p-axis*length;
                    PaperRay(root,axis,length,12*r+3,Ink);
                    PaperRay(root,axis,length-5,12*r,light);
                    if(j>0 && !combo || j!=0 && color==6) Glint(p,r*20);
                    else PartMark(color,p,UnitTurn(axis,side*t*.7f),
                        (j==0?25:18)*(1-.37f*t),t);
                }
            }
        }
    }
}
