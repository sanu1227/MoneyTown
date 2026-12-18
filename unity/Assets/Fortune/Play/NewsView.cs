using System;
using System.IO;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        Texture2D news;
        NewsCut[] cutsForPrint;
        string[] cutFiles;
        int cutNumber,firstCut;
        string printError;
        bool resumeAfterPrint;

        string PrintDirectory
        {
            get {
#if FESTIVAL_PROBE
                if(!string.IsNullOrEmpty(folder)) return Path.Combine(folder,kind,"FrontPages");
#endif
                return Path.Combine(Application.persistentDataPath,"FrontPages");
            }
        }

        void DropNews()
        {
            if(news) Destroy(news);
            news=null;
            cutFiles=null;
            cutsForPrint=null;
        }

        void OpenNews()
        {
            if(film==null || news || Watching || confirmingErase || swapPlay!=null || menu) return;
            resumeAfterPrint=pausedAt<0 && FilmProgress<1;
            if(pausedAt<0) pausedAt=FilmProgress;
            firstCut=FilmIndex;
            cutsForPrint=new NewsCut[film.Hits.Count];
            cutFiles=new string[cutsForPrint.Length];
            for(int i=0;i<cutsForPrint.Length;i++) cutsForPrint[i]=new NewsCut(review,i);
            PrintCut(firstCut);
            if(!news) {
                DropNews();
                ShelfMessage(printError);
                if(resumeAfterPrint) ToggleFilm();
            }
        }

        void PrintCut(int number)
        {
            if(cutsForPrint==null || number<0 || number>=cutsForPrint.Length) return;
            try {
                var next=NewsPrint.Render(atlas,lettering,cutsForPrint,number);
                if(news) Destroy(news);
                news=next;
                cutNumber=number;
                printError=null;
                focus=0;
                ClearChoices(options);
            } catch(Exception error) {
                Debug.LogWarning("Front page render "+error.GetType().Name);
                printError="호외를 그리지 못했어. 다시 보기를 다시 열어 줘.";
            }
        }

        void LeaveNews()
        {
            DropNews();
            if(cutNumber!=firstCut) SeekFilm(cutNumber);
            else if(resumeAfterPrint) ToggleFilm();
            focus=0;
            ClearChoices(options);
        }

        void WriteNews()
        {
            if(!news || cutFiles[cutNumber]!=null) return;
            try {
                cutFiles[cutNumber]=NewsPrint.Save(news,PrintDirectory);
                printError=null;
                Tone(5,.53f);
            } catch(Exception error) {
                Debug.LogWarning("Front page save "+error.GetType().Name);
                printError="저장하지 못했어. 폴더 권한과 남은 공간을 확인해 줘.";
            }
        }

        void OpenNewsDirectory()
        {
            if(!news || cutFiles[cutNumber]==null) return;
            try {
                // This local folder opens only when the user selects its button.
                var path=PrintDirectory;
                if(!Directory.Exists(path)) throw new DirectoryNotFoundException();
                using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
                    FileName=path,UseShellExecute=true
                })) {}
            } catch(Exception) {
                printError="폴더를 열지 못했어. 게임 안내의 저장 경로를 확인해 줘.";
            }
        }

        void NewsKeys(Vector2 pos)
        {
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Activate("newsBack");
            else if(Input.GetKeyDown(KeyCode.LeftArrow)) Activate("newsLeft");
            else if(Input.GetKeyDown(KeyCode.RightArrow)) Activate("newsRight");
            else if(Input.GetKeyDown(KeyCode.S)) Activate("newsSave");
            else if(Invited && Input.GetKeyDown(KeyCode.G)) Activate("newsJoin");
            else Navigate(pos,false);
        }

        void NewsAction(string id)
        {
            if(id=="newsBack") LeaveNews();
            else if(id=="newsLeft") PrintCut(cutNumber-1);
            else if(id=="newsRight") PrintCut(cutNumber+1);
            else if(id=="newsSave") WriteNews();
            else if(id=="newsFolder") OpenNewsDirectory();
            else if(id=="newsJoin" && Invited) { LeaveNews(); AcceptFilm(); }
        }

        void DrawNews()
        {
            ui.Box(0,0,1600,900,Ink);
            ui.Print(news,120,12,1360,765);
            int n=cutsForPrint.Length;
            bool saved=cutFiles[cutNumber]!=null;
            if(!saved) Button("newsSave","S   PNG 저장",1060,809,238,65,Sun,25);
            else Button("newsFolder","폴더 열기",1060,809,238,65,Milk,25);
            Button("newsBack","Esc  돌아가기",1310,809,241,65,White,24);
            Button("newsLeft","←",48,809,96,65,Milk,29,cutNumber>0);
            ui.Words((cutNumber+1)+" / "+n+"타",146,807,153,65,28,Sun);
            Button("newsRight","→",302,809,96,65,Milk,29,cutNumber+1<n);
            if(Invited) Button("newsJoin","G   같이 보기 초대   "+InviteSeconds()+"초",471,809,492,65,Aqua,24);
            else if(printError!=null) ui.Words(printError,411,809,633,65,23,Sun);
            else {
                ui.Words(saved?"저장 완료":"복작일보   /   미리보기",438,801,592,40,25,saved?Aqua:White);
                ui.Words(saved?cutFiles[cutNumber]:"별명 없이 캐릭터 이름으로 내 PC에 저장해.",
                    420,844,625,37,20,Slate);
            }
        }
    }
}
