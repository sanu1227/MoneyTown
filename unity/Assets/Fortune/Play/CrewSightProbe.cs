#if FESTIVAL_PROBE
using UnityEngine;
using System.Collections.Generic;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Face centres measured on one-third previews of each 1254px sheet.
        // Read the alpha of the actual foreground pose, including its prop.
        static readonly Vector2[,] CrewEyes={
            {new Vector2(111,65),new Vector2(356,66),new Vector2(96,274),new Vector2(302,280),
             new Vector2(140,86),new Vector2(129,85),new Vector2(124,61),new Vector2(110,54),new Vector2(127,58),new Vector2(141,96),
             new Vector2(116,79),new Vector2(104,93),new Vector2(138,90)},
            {new Vector2(117,57),new Vector2(364,61),new Vector2(106,266),new Vector2(295,273),
             new Vector2(338,85),new Vector2(313,71),new Vector2(315,59),new Vector2(320,70),new Vector2(323,65),new Vector2(345,103),
             new Vector2(321,85),new Vector2(320,100),new Vector2(342,94)},
            {new Vector2(105,80),new Vector2(348,82),new Vector2(96,282),new Vector2(295,282),
             new Vector2(139,291),new Vector2(115,299),new Vector2(124,260),new Vector2(121,264),new Vector2(114,269),new Vector2(158,305),
             new Vector2(154,285),new Vector2(111,300),new Vector2(134,292)},
            {new Vector2(102,46),new Vector2(365,56),new Vector2(83,258),new Vector2(295,255),
             new Vector2(325,261),new Vector2(332,290),new Vector2(308,247),new Vector2(302,268),new Vector2(320,263),new Vector2(358,300),
             new Vector2(293,262),new Vector2(302,292),new Vector2(306,284)}
        };
        sealed class CrewViewCheck
        {
            readonly Dictionary<string,Color32[]> poses;
            public int latest;
            public CrewViewCheck(CrewViewCheck shared=null)
            {
                poses=shared?.poses??new Dictionary<string,Color32[]>();
            }
            public int frames,tests,hidden,attackers,targets,atRest,seen,coverByStrike,coveredWithTravel;
            const int Width=418;

            Color32[] ReadMask(FestivalGame g,string name)
            {
                if(poses.TryGetValue(name,out var pixels)) return pixels;
                Texture2D atlas=System.Array.Find(g.atlas,texture=>texture.name==name);
                var previous=RenderTexture.active;
                var stage=RenderTexture.GetTemporary(Width,Width,0,RenderTextureFormat.ARGB32);
                var mask=new Texture2D(Width,Width,TextureFormat.RGBA32,false);
                try {
                    Graphics.Blit(atlas,stage);
                    RenderTexture.active=stage;
                    mask.ReadPixels(new Rect(0,0,Width,Width),0,0,false);
                    pixels=mask.GetPixels32();
                    poses.Add(name,pixels);
                    return pixels;
                } finally {
                    RenderTexture.active=previous;
                    RenderTexture.ReleaseTemporary(stage);
                    Object.Destroy(mask);
                }
            }

            bool Covers(FestivalGame g,Figure f,int hero,Vector2 point)
            {
                if(Mathf.Abs(point.x-f.Ground.x)>f.Size) return false;
                string name=PoseFrame.CrewSheet(hero,f.Drawing);
                var rect=PoseFrame.At(name,PoseFrame.CrewCell(hero,f.Drawing));
                var map=new PoseMap(f,hero);
                Vector2 p=map.Pixel(point-f.Ground+Vector2.up*f.Lift);
                if(p.x<rect.Left || p.x>=rect.Right || p.y<rect.Top || p.y>=rect.Bottom) return false;
                int column=Mathf.Clamp((int)(p.x/3),0,Width-1);
                int row=Mathf.Clamp((int)(p.y/3),0,Width-1);
                return ReadMask(g,name)[(Width-1-row)*Width+column].a>140;
            }

            public int previous,previousTargets,regressions;
            public bool Measure(FestivalGame g,HitBeat beat)
            {
                latest=0;
                if(g.game.Turn.Kind==Surprise.Mask) return false;
                frames++;
                g.KeepInside();
                int count=g.OrderCast(beat.Hit,beat);
                int old=Occluded(g,beat,count,false);
                g.LayerCrew(count);
                int current=latest=Occluded(g,beat,count,true);
                for(int i=0;i<g.game.Count;i++) {
                    if((old&(1<<i))!=0) {
                        previous++;
                        if(i==beat.Hit.To) previousTargets++;
                    }
                    if(((current&~old)&(1<<i))!=0) {
                        regressions++;
                        if(regressions<=4)
                            Debug.Log("FESTIVAL_CREW_NEW tick="+g.game.Now+" back="+i+" to="+beat.Hit.To);
                    }
                }
                return old!=0;
            }

            int Occluded(FestivalGame g,HitBeat beat,int count,bool measure)
            {
                int covered=0;
                for(int n=0;n<count;n++) {
                    int i=g.orderSeat[n];
                    if(i<0) continue;
                    var f=g.cast[i];
                    int hero=g.game.Players[i].Hero;
                    Vector2 centre=f.Ground-Vector2.up*f.Lift+new PoseMap(f,hero).Offset(3*CrewEyes[hero,f.Drawing]);
                    if(measure) {
                        tests++;
                        if(Covers(g,f,hero,centre)) seen++;
                    }
                    for(int m=n+1;m<count;m++) {
                        int other=g.orderSeat[m];
                        if(other<0) continue;
                        var front=g.cast[other];
                        int who=g.game.Players[other].Hero;
                        if(!Covers(g,front,who,centre)) continue;
                        // Ignore a stray particle, rim or single narrow accessory.
                        float radius=.042f*f.Size;
                        if(!Covers(g,front,who,centre+Vector2.right*radius) &&
                           !Covers(g,front,who,centre-Vector2.right*radius)) continue;
                        covered|=1<<i;
                        if(!measure) break;
                        hidden++;
                        if(hidden<=4 && !g.straightReturns) Debug.Log("FESTIVAL_SIGHT_PAIR tick="+g.game.Now+" age="+beat.Age+
                            " back="+hero+"/"+f.Drawing+" at="+f.Ground+" eye="+centre+" by="+who+"/"+front.Drawing+
                            " foot="+front.Ground+" lift="+front.Lift);
                        if(i==beat.Hit.To) targets++;
                        else if(i==beat.Hit.From || i==beat.Hit.Partner) attackers++;
                        else atRest++;
                        if(other==beat.Hit.From || other==beat.Hit.Partner) coverByStrike++;
                        if(front.Stride.sqrMagnitude>=16) coveredWithTravel++;
                        break;
                    }
                }
                return covered;
            }
        }
    }
}
#endif
