using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Outtake[] comic;
        int comicIndex,comicTurn,endingGag,comicCue;
        float comicAt;
        string comicFile;
        bool ComicOpen => comic!=null;
        bool CanComic => CanGuide && !turnGuide && !ShowingHistory && !Invited && !studyOdds &&
            game.Turn.CutCount>0 && (game.Picking || game.Phase==Phase.Result || SampleFinished);
        static readonly string[] Reactions={"원래 대사","정적","억울","자축"};

        void CloseComic(bool fromButton=false)
        {
            comic=null;
            comicFile=printError=null;
            buffered=0; focus=0;
            if(fromButton && game?.Phase==Phase.Result) ReturnToResult("turnCut");
            else ClearChoices(options);
            pickingAt=Clock;
        }

        void BeginStrip(int index,int reaction)
        {
            if(index!=comicIndex || endingGag!=reaction) comicFile=null;
            comicIndex=index; endingGag=reaction;
            comicAt=Clock; comicCue=0;
            printError=null;
            ClearChoices(options);
            Tone(DealCue,.58f);
        }

        void ComicAction(string id)
        {
            if(id=="turnCut" && !ComicOpen && CanComic) {
                var t=game.Turn;
                comic=new Outtake[t.CutCount];
                Array.Copy(t.Cuts,comic,t.CutCount);
                comicTurn=t.Id;
                focus=0; buffered=0; comicFile=null;
                BeginStrip(0,0);
                return;
            }
            if(!ComicOpen) return;
            if(id=="turnCutBack") CloseComic(true);
            else if(id=="turnCutNext") BeginStrip((comicIndex+1)%comic.Length,0);
            else if(id=="turnCutAgain") BeginStrip(comicIndex,endingGag);
            else if(id=="turnCutEnd") BeginStrip(comicIndex,(endingGag+1)%Reactions.Length);
            else if(id=="turnCutSave") {
                if(comicFile!=null) { OpenPrintDirectory(); return; }
                Texture2D pageImage=null;
                try {
                    // Render from the local roster only. No nickname, room
                    // code, desktop capture or connection string enters a PNG.
                    pageImage=NewsPrint.Render(this,b=>{
                        b.Begin();
                        ComicStrip(b,comic[comicIndex],3,true);
                        b.End();
                    });
                    comicFile=NewsPrint.Save(pageImage,PrintDirectory,comic:true);
                    printError=null;
                    Tone(5,.53f);
                } catch(Exception error) {
                    Debug.LogWarning("Strip save "+error.GetType().Name);
                    printError="저장 실패   ·   남은 공간과 폴더 권한을 확인해 줘.";
                } finally {
                    if(pageImage) Destroy(pageImage);
                    ClearChoices(options);
                }
            }
            else if(id.StartsWith("turnCutPick",StringComparison.Ordinal) &&
                    int.TryParse(id.Substring(11),out int index) && (uint)index<comic.Length)
                BeginStrip(index,0);
        }

        bool ComicKeys(Vector2 pos)
        {
            if(!ComicOpen) {
                if(!CanComic || !Down(KeyCode.F5)) return false;
                Activate("turnCut");
                return true;
            }
            if(Down(KeyCode.Escape) || Down(KeyCode.F5) || Down(KeyCode.JoystickButton1)) Activate("turnCutBack");
            else if(Down(KeyCode.Space)) Activate("turnCutAgain");
            else if(Down(KeyCode.N)) Activate("turnCutNext");
            else if(Down(KeyCode.R)) Activate("turnCutEnd");
            else if(Down(KeyCode.P)) Activate("turnCutSave");
            else Navigate(pos,false);
            return true;
        }

        void DrawComic()
        {
            var cut=comic[comicIndex];
            float age=feedback==0?3:Clock-comicAt;
            int next=age>=.98f?2:age>=.47f?1:0;
            if(comicCue<next) {
                comicCue=next;
                Tone(next==1?PunchCue:DealCue,.60f,next==1?.92f:1.3f);
            }
            ComicStrip(ui,cut,age,false);
            ui.NextGroup();
            ui.Box(0,701,1600,199,Ink);
            for(int i=0;i<comic.Length;i++) {
                var row=comic[i];
                Button("turnCutPick"+i,(OnNight?(row.Round/4+1)+"-"+(row.Round%4+1):Roster.Rounds[row.Round])+"  "+row.Number+"턴",47+155*i,721,147,55,
                    comicIndex==i?Sun:Indigo,21);
            }
            bool rush=network && game.Picking,due=false;
            // The last player can confirm before the eight seconds run out.
            string help=rush?PanelClock(out due)+"    /    모두 고르면 닫혀":
                "PNG에는 캐릭터 이름만 나와. 닉네임은 저장하지 않아.";
            if(printError!=null) help=rush?"저장 실패   /   "+help:printError;
            else if(comicFile!=null) help=rush?"저장 완료   /   "+help:"저장 완료    ·    "+comicFile;
            int tint=printError!=null || due && game.Turn.Seconds<=3?Coral:due?Sun:rush?Aqua:Milk;
            ui.Words(help,675,721,878,51,22,tint,Right);
#if FESTIVAL_PROBE
            comicClock=ui.LastDropText;
#endif
            Button("turnCutBack",due?"F5   고르러 가기":"F5   닫기",47,795,200,69,due?Sun:Milk,23);
            Button("turnCutNext","N    다른 장면",262,795,246,69,Indigo,23,comic.Length>1);
            Button("turnCutAgain","Space   다시 보기",523,795,317,69,Milk,23);
            Button("turnCutEnd","R    결말   /   "+Reactions[endingGag],855,795,374,69,Aqua,23);
            Button("turnCutSave",comicFile==null?"P   PNG 저장":"P   폴더 열기",1244,795,309,69,Sun,25);
        }
    }
}
