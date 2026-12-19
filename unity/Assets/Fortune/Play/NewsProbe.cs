#if FESTIVAL_PROBE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int PrintCount => Directory.Exists(PrintDirectory)?Directory.GetFiles(PrintDirectory).Length:0;

        void CheckPage(string path)
        {
            var bytes=File.ReadAllBytes(path);
            var image=new Texture2D(2,2,TextureFormat.RGB24,false);
            try {
                CheckThat(image.LoadImage(bytes) && image.width==1600 && image.height==900,"read printed PNG");
                var a=news.GetPixels32();
                var b=image.GetPixels32();
                int dark=0,light=0;
                bool equal=a.Length==b.Length;
                for(int i=0;equal && i<a.Length;i++) {
                    equal=a[i].r==b[i].r && a[i].g==b[i].g && a[i].b==b[i].b;
                    if(a[i].r<45 && a[i].g<45 && a[i].b<65) dark++;
                    if(a[i].r>223 && a[i].g>214 && a[i].b>178) light++;
                }
                CheckThat(equal && dark>10000 && light>20000,"full-resolution print equals preview");
            } finally { Destroy(image); }
        }

        IEnumerator ProbeNews(string label,bool write)
        {
            var end=new WaitForEndOfFrame();
            var scene=film;
            int start=FilmIndex;
            float time=pausedAt;
            int previous=PrintCount;
            Select("newspaper");
            yield return end;
            CheckThat(news && news.width==1600 && news.height==900 && cutNumber==start &&
                PrintCount==previous,
                "fixed size and preview stays private");
            if(label!=null) Shot(label);
            if(write) {
                Select("newsSave");
                yield return end;
                CheckThat(printError==null && !string.IsNullOrEmpty(cutFiles[cutNumber]) &&
                    options.Exists(o=>o.Id=="newsFolder"),"photo ready");
                string path=Path.Combine(PrintDirectory,cutFiles[cutNumber]);
                CheckPage(path);
                Activate("newsSave");
                CheckThat(Directory.GetFiles(PrintDirectory).Length==previous+1,"one PNG per press");
                Debug.Log("FESTIVAL_PAPER "+label+" "+Path.GetFileName(path));
            }
            Select("newsBack");
            yield return end;
            CheckThat(!news && scene==film && (time<0?pausedAt<0:pausedAt==time && FilmIndex==start),
                "return to the same film cursor");
        }

        IEnumerator CheckSeasonPhotos()
        {
            var end=new WaitForEndOfFrame();
            int photos=0,papers=PrintCount;
            for(int roster=3;roster<16;roster++) {
                var players=new System.Collections.Generic.List<int>();
                for(int i=0;i<4;i++) if((roster&(1<<i))!=0) players.Add(i);
                if(players.Count<2) continue;
                int got=0;
                for(uint seed=1;seed<=200 && got!=3;seed++) {
                    var match=new Match(seed,players.ToArray());
                    while(match.State.Phase!=Phase.Result) match.Tick();
                    int bit=match.State.Won?1:2;
                    if((got&bit)!=0) continue;
                    got|=bit;
                    game=match.State;
                    Go(Page.Game);
                    yield return end;
                    string before=Wire.Encode(session);
                    int prior=PrintCount;
                    string label="photo-"+roster+(session.Won?"-win":"-loss");
                    Select("ending");
                    yield return end;
                    Select("photo");
                    yield return end;
                    CheckThat(PrintingPhoto && PrintedName==null && PrintCount==prior &&
                        options[0].Id=="newsBack" && !options.Exists(c=>c.Id=="newsRight"),"safe photo preview");
                    Shot(label);
                    Select("newsSave");
                    yield return end;
                    CheckThat(PrintedName!=null && PrintedName.StartsWith("파도랜드_기념사진_") &&
                        options.Exists(o=>o.Id=="newsFolder") && printError==null,"souvenir ready");
                    string saved=PrintedName;
                    string path=Path.Combine(PrintDirectory,saved);
                    CheckPage(path);
                    Activate("newsSave");
                    CheckThat(PrintCount==prior+1,"one souvenir, even on a double tap");
                    Select("newsBack");
                    yield return end;
                    CheckThat(!news && endingOpen && options[0].Id=="closeEnding","same ending");
                    Select("photo");
                    yield return end;
                    CheckThat(PrintingPhoto && PrintedName==saved && options.Exists(o=>o.Id=="newsFolder"),
                        "keep the folder on reopening the same match");
                    CheckPage(path);
                    Select("newsBack");
                    yield return end;
                    Select("closeEnding");
                    yield return end;
                    CheckThat(!news && !endingOpen && options[0].Id=="again" &&
                        before==Wire.Encode(session),"unaltered results after saving");
                    Debug.Log("FESTIVAL_SOUVENIR "+label+" "+saved);
                    photos++;
                    players.Reverse();
                }
                CheckThat(got==3,"both endings for "+roster);
            }
            CheckThat(photos==22 && PrintCount==papers+photos &&
                Directory.GetFiles(PrintDirectory,"*.tmp").Length==0,"all parties, no temporary images");
            Debug.Log("FESTIVAL_PHOTOS_OK png="+photos+" rosters=11 checkedRGB="+(1600L*900*photos*2));
        }

        IEnumerator CheckPress()
        {
            var end=new WaitForEndOfFrame();
            const int all=(1<<(Technique.Payback+2))-1;
            int causes=0,kinds=0,returns=0,plates=0;
            bool stepped=false,checkedWriteError=false;
            selected=0;
            Practice(117u);
            PracticeRate=0;
            local=null;
            for(int n=2;n<=4;n++) for(uint seed=1;seed<=1000;seed++) {
                if(causes==all && kinds==255 && returns==31) break;
                int[] heroes=new int[n];
                for(int i=0;i<n;i++) heroes[i]=((int)seed+i)%4;
                var match=new Match(seed,heroes);
                game=match.State;
                while(game.Phase!=Phase.Result) match.Tick();
                var scenes=new System.Collections.Generic.List<Moment>(game.Moments);
                scenes.AddRange(game.Incidents);
                foreach(var scene in scenes) for(int i=0;i<scene.Hits.Count;i++) {
                    var h=scene.Hits[i];
                    int cause=1<<(h.Cause+1);
                    int flags=(h.Partner>=0 && h.Blunder?1:0) | (h.From>=0 && h.To<0 && h.Delta>0?2:0) |
                        (h.From>=0 && h.To==h.From && h.Delta<0?4:0) | (h.Delta==0?8:0) |
                        (h.Partner>=0 && h.To>=0 && h.To!=h.From && h.To!=h.Partner?16:0) |
                        (scene.Hits.Count==4?32:0) | (scene.Stage==2 && h.To<0 && h.From>=0 && h.Delta>0?64:0) |
                        (h.From>=0 && h.To>=0 && h.Delta<0 && scene.Team==0 && i==scene.Hits.Count-1?128:0);
                    int reply=h.Cause!=Technique.Payback?0:h.Delta==0?16:
                        1<<((h.From<0?2:0)+(h.To<0?1:0));
                    if((causes&cause)!=0 && (flags&~kinds)==0 && (reply&~returns)==0) continue;
                    returns|=reply;
                    kinds|=flags;
                    causes|=cause;
                    string label="cut-"+plates+"-c"+(h.Cause+1)+"-m"+flags;
                    string original=Wire.Encode(scene);
                    StartFilm(scene);
                    SeekFilm(i);
                    yield return end;
                    yield return ProbeNews(label,true);
                    plates++;
                    if(!stepped && scene.Hits.Count==4) {
                        SeekFilm(0);
                        yield return end;
                        Select("newspaper");
                        yield return end;
                        for(int j=1;j<4;j++) {
                            Select("newsRight");
                            yield return end;
                            CheckThat(cutNumber==j && cutFiles[j]==null,"next article");
                        }
                        Select("newsLeft");
                        yield return end;
                        Select("newsBack");
                        yield return end;
                        CheckThat(FilmIndex==2 && pausedAt>=0,"resume from selected impact");
                        stepped=true;
                    }
                    if(!checkedWriteError) {
                        var file=Directory.GetFiles(PrintDirectory)[0];
                        long size=new FileInfo(file).Length;
                        try { NewsPrint.Save(Texture2D.blackTexture,file); }
                        catch(IOException) { checkedWriteError=true; }
                        CheckThat(checkedWriteError && new FileInfo(file).Length==size,"unavailable directory leaves prior page intact");
                    }
                    CheckThat(Wire.Encode(scene)==original,"article never edits a film");
                    CloseFilm();
                }
            }
            CheckThat(causes==all && kinds==255 && returns==31 && stepped && checkedWriteError,
                "press coverage "+causes+" / "+kinds+" / "+returns);
            CheckThat(Directory.GetFiles(PrintDirectory).Length==plates &&
                Directory.GetFiles(PrintDirectory,"*.png").Length==plates,"no staging files left");
            yield return CheckSeasonPhotos();
            Debug.Log("FESTIVAL_PRESS_OK png="+plates+" causes="+(Technique.Payback+2)+" flags=8 returns=5 checkedRGB="+(1600L*900*plates));
        }
    }
}
#endif
