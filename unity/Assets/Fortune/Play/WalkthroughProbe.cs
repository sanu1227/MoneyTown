#if FESTIVAL_PROBE
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using RealInput=UnityEngine.Input;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Only an isolated QA player accepts a single key or screen coordinate
        // from its own Checks folder. Use the same input dispatch as a player.
        static class Input
        {
            public static bool Walk;
            public static KeyCode Press,Held;
            public static bool GetKeyDown(KeyCode key) =>
                Walk?key!=KeyCode.None && key==Press:RealInput.GetKeyDown(key);
            public static bool GetKey(KeyCode key) =>
                Walk?key!=KeyCode.None && key==Held:RealInput.GetKey(key);
            public static bool GetMouseButtonDown(int button) =>
                Walk?button==0 && Press==KeyCode.Mouse0:RealInput.GetMouseButtonDown(button);
            public static bool GetMouseButton(int button) =>
                Walk?button==0 && Held==KeyCode.Mouse0:RealInput.GetMouseButton(button);
            public static bool anyKeyDown => Walk?Press!=KeyCode.None:RealInput.anyKeyDown;
            public static string inputString => Walk?"":RealInput.inputString;
            public static string compositionString => Walk?"":RealInput.compositionString;
            public static Vector2 mouseScrollDelta => Walk?Vector2.zero:RealInput.mouseScrollDelta;
            public static IMECompositionMode imeCompositionMode {
                get => RealInput.imeCompositionMode;
                set { if(!Walk) RealInput.imeCompositionMode=value; }
            }
            public static Vector2 compositionCursorPos {
                set { if(!Walk) RealInput.compositionCursorPos=value; }
            }
        }

        bool walkFrozen,walkRunning;
        float walkClock;

        bool WalkDecision()
        {
            if(page!=Page.Game || menu || turnGuide || ComicOpen || ShowingHistory || ReadingNight) return true;
            if(Tutoring) return tutorial==TutorialStep.EnemyHit || tutorial==TutorialStep.TeamHit ||
                tutorial==TutorialStep.Past || tutorial==TutorialStep.Summary ||
                tutorial==TutorialStep.Pick && !game.Turn.Chosen(me);
            return game.Phase==Phase.Result || game.Phase==Phase.Draw ||
                game.Picking && !game.Turn.Chosen(me);
        }

        IEnumerator Walkthrough()
        {
            var end=new WaitForEndOfFrame();
            walkClock=Clock;
            walkFrozen=true;
            for(int n=0;n<=400;n++) {
                // Signal only after the complete camera capture is on disk.
                string name="walk"+n.ToString("D3");
                Shot(name);
                Debug.Log("FESTIVAL_WALK "+name+" page="+page+" lesson="+tutorial+
                    " phase="+game?.Phase+" stage="+game?.RoundKey+" turn="+game?.Turn?.Number+
                    " choice="+(game?.Turn!=null && game.Turn.Chosen(me))+" won="+game?.Won);
                File.WriteAllText(Path.Combine(folder,name+".ready"),"");
                string file=Path.Combine(folder,name+".txt");
                while(!File.Exists(file)) yield return end;
                string[] parts=File.ReadAllText(file).Trim().Split(' ');
                if(parts[0]=="end") {
                    Debug.Log("FESTIVAL_WALK_OK frames="+(n+1));
                    yield break;
                }
                int time=int.Parse(parts[parts.Length-1]);
                CheckThat(time>=0 && time<=30000,"walk duration");
                if(parts[0]=="click" || parts[0]=="hover") {
                    int x=int.Parse(parts[1]),y=int.Parse(parts[2]);
                    CheckThat(x>=0 && x<Screen.width && y>=0 && y<Screen.height,"walk bounds");
                    ticketPointer=new Vector2(800+(x-Screen.width*.5f)/ui.Scale,450+(y-Screen.height*.5f)/ui.Scale);
                    if(parts[0]=="click") Input.Press=KeyCode.Mouse0;
                } else if(parts[0]=="key" || parts[0]=="hold") {
                    CheckThat(Enum.TryParse(parts[1],true,out KeyCode key) && Enum.IsDefined(typeof(KeyCode),key),"walk key");
                    Input.Press=key;
                } else CheckThat(parts[0]=="wait","walk input");
                Input.Held=Input.Press;
                float start=Clock;
                walkRunning=true;
                do {
                    yield return end;
                    Input.Press=KeyCode.None;
                    if(parts[0]!="hold") Input.Held=KeyCode.None;
                } while(time>0?Clock-start<time*.001f:
                    Clock-start<20 && (Clock-start<.18f || !WalkDecision()));
                walkRunning=false;
                Input.Held=KeyCode.None;
            }
            CheckThat(false,"walk frame limit");
        }
    }
}
#endif
