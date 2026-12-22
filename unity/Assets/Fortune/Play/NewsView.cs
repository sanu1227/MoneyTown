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
        string printError,photoFile;
        bool PrintingPhoto => news && cutsForPrint==null;
        bool ShowingPrint => news && !Watching;
        bool PrintingJournal => PrintingPhoto && page==Page.Journal;
        string PrintedName => PrintingJournal?SouvenirFilename:PrintingPhoto?photoFile:cutFiles?[cutNumber];
        bool resumeAfterPrint;

        string PrintDirectory
        {
            get {
#if FESTIVAL_PROBE
                if(!string.IsNullOrEmpty(folder)) {
                    // Export checks use the real encoder in a capture directory,
                    // separate from both real souvenirs and old QA profiles.
                    if(kind=="night" || kind=="turns" || kind=="press")
                        return Path.Combine(folder,kind+"-prints");
                    return Path.Combine(folder,kind,"FrontPages");
                }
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

        void OpenPhoto()
        {
            if(!CanReadEnding || !endingOpen || news) return;
            try {
                news=NewsPrint.Render(this,lettering,new ParkPhoto(session));
                printError=null;
                focus=0;
                ClearChoices(options);
            } catch(Exception error) {
                Debug.LogWarning("Photo render "+error.GetType().Name);
                printError="기념사진을 만들지 못했어. 다시 눌러 줘.";
            }
        }

        void OpenNews()
        {
            if(film==null || news || Watching || confirmingErase || swapPlay!=null || menu) return;
            resumeAfterPrint=pausedAt<0 && FilmProgress<1;
            if(pausedAt<0) pausedAt=FilmProgress;
            firstCut=FilmIndex;
            cutsForPrint=new NewsCut[film.Hits.Count];
            cutFiles=new string[cutsForPrint.Length];
            for(int i=0;i<cutsForPrint.Length;i++) cutsForPrint[i]=new NewsCut(review,i,VerdictOf(review.Hits[i]));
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
                var next=NewsPrint.Render(this,lettering,cutsForPrint,number);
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
            bool photo=PrintingPhoto;
            DropNews();
            printError=null;
            if(!photo) {
                if(cutNumber!=firstCut) SeekFilm(cutNumber);
                else if(resumeAfterPrint) ToggleFilm();
            }
            focus=0;
            ClearChoices(options);
        }

        void WriteNews()
        {
            if(!ShowingPrint || PrintedName!=null) return;
            try {
                string name=NewsPrint.Save(news,PrintDirectory,PrintingPhoto,souvenir:PrintingJournal);
                if(PrintingJournal) souvenirFiles[SouvenirKey]=name;
                else if(PrintingPhoto) photoFile=name;
                else cutFiles[cutNumber]=name;
                ClearChoices(options);
                printError=null;
                Tone(5,.53f);
            } catch(Exception error) {
                Debug.LogWarning("Front page save "+error.GetType().Name);
                printError="저장하지 못했어. 폴더 권한과 남은 공간을 확인해 줘.";
                ClearChoices(options);
            }
        }

        void OpenNewsDirectory()
        {
            if(!ShowingPrint || PrintedName==null) return;
            OpenPrintDirectory();
        }

        void OpenPrintDirectory()
        {
            try {
                // This local folder opens only when the user selects its button.
                var path=PrintDirectory;
                if(!Directory.Exists(path)) throw new DirectoryNotFoundException();
                using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
                    FileName=path,UseShellExecute=true
                })) {}
            } catch(Exception) {
                printError="폴더를 열지 못했어. 게임 안내의 저장 경로를 확인해 줘.";
                ClearChoices(options);
            }
        }

        void NewsKeys(Vector2 pos)
        {
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) Activate("newsBack");
            else if(PrintingPhoto && Input.GetKeyDown(PrintingJournal?KeyCode.C:KeyCode.P)) Activate("newsBack");
            else if(PrintingPhoto && !PrintingJournal && Input.GetKeyDown(KeyCode.E)) { LeaveNews(); ToggleEnding(false); }
            else if(!PrintingPhoto && Input.GetKeyDown(KeyCode.LeftArrow)) Activate("newsLeft");
            else if(!PrintingPhoto && Input.GetKeyDown(KeyCode.RightArrow)) Activate("newsRight");
            else if(Input.GetKeyDown(KeyCode.S)) Activate("newsSave");
            else if(Invited && Input.GetKeyDown(KeyCode.G)) Activate("newsJoin");
            else if(Input.GetKeyDown(KeyCode.M)) Activate("mute");
            else Navigate(pos,false);
        }

        void NewsAction(string id)
        {
            if(id=="newsBack") LeaveNews();
            else if(id=="newsLeft") PrintCut(cutNumber-1);
            else if(id=="newsRight") PrintCut(cutNumber+1);
            else if(id=="newsSave") WriteNews();
            else if(id=="newsFolder") OpenNewsDirectory();
            else if(id=="newsJoin" && Invited) {
                if(!PrintingPhoto) LeaveNews();
                AcceptFilm();
            }
            else if(id=="newsDecline") DeclineFilm();
        }

        void DrawNews()
        {
            ui.Box(0,0,1600,900,Ink);
            ui.Print(news,120,12,1360,765);
            bool photo=PrintingPhoto;
            bool saved=PrintedName!=null;
            // Returning to the comic is the default. Saving always takes an explicit action.
            if(photo) Button("newsBack",PrintingJournal?"Esc  사고첩":"Esc  뒷이야기",1310,809,241,65,White,24);
            if(!saved) Button("newsSave","S   PNG 저장",1060,809,238,65,Sun,25);
            else Button("newsFolder","폴더 열기",1060,809,238,65,Milk,25);
            if(!photo) {
                int n=cutsForPrint.Length;
                Button("newsBack","Esc  돌아가기",1310,809,241,65,White,24);
                Button("newsLeft","←",48,809,96,65,Milk,29,cutNumber>0);
                ui.Words((cutNumber+1)+" / "+n+"타",146,807,153,65,28,Sun);
                Button("newsRight","→",302,809,96,65,Milk,29,cutNumber+1<n);
            }
            float x=photo?62:420,w=photo?960:625;
            if(Invited) {
                shownInvite=Show.Id;
                Button("newsJoin","G    "+room.Seats[Show.Owner].Name+"의 초대   "+InviteSeconds()+"초",
                    x+12,809,w-182,65,Aqua,24);
                Button("newsDecline","닫기",x+w-144,809,131,65,Milk,22);
            }
            else if(printError!=null) ui.Words(printError,x,809,w,65,23,Sun);
            else {
                string title=PrintingJournal?"실력겜   /   사고첩 미리보기":photo?"파도랜드 기념사진":"파도일보   /   미리보기";
                ui.Words(saved?"저장 완료":title,x,801,w,40,25,saved?Aqua:White);
                ui.Words(saved?PrintedName:"별명 없이 캐릭터 이름으로 내 PC에 저장해.",x,844,w,37,20,Slate);
            }
        }
    }
}
