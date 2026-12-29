#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckKeyCodec()
        {
            CheckThat(MoveInControls(0,1,0)==5 && MoveInControls(9,-1,0)==4 &&
                MoveInControls(4,0,1)==10 && MoveInControls(9,0,1)==12 &&
                MoveInControls(10,-1,0)==13 && MoveInControls(13,1,0)==10 &&
                MoveInControls(13,0,1)==18 && MoveInControls(18,0,-1)==13 &&
                MoveInControls(14,-1,0)==18 && MoveInControls(18,1,0)==14,"navigate keys, movement row and actions");
            int bound=0;
            foreach(int slot in KeyOrder) bound|=1<<slot;
            CheckThat(KeyOrder.Length==FightKeys.Count && bound==(1<<FightKeys.Count)-1 &&
                KeyOrder[0]==FightKeys.Attack && KeyOrder[9]==FightKeys.History,"gesture first, all slots retained");
            const int buttons=FightKeys.Count+5;
            for(int start=0;start<buttons;start++) {
                int seen=1<<start,previous;
                do {
                    previous=seen;
                    for(int i=0;i<buttons;i++) if((previous&(1<<i))!=0)
                        for(int sign=-1;sign<=1;sign+=2) {
                            int x=MoveInControls(i,sign,0),y=MoveInControls(i,0,sign);
                            CheckThat((uint)x<buttons && (uint)y<buttons,"focus within the key sheet");
                            seen|=(1<<x)|(1<<y);
                        }
                } while(previous!=seen);
                CheckThat(seen==(1<<buttons)-1,"all buttons reachable from "+start);
            }
            var test=new FightKeys();
            string original=test.Serialize();
            foreach(var key in new[]{KeyCode.None,KeyCode.F1,KeyCode.F11,KeyCode.Escape,KeyCode.Return,
                KeyCode.T,KeyCode.M,KeyCode.V,KeyCode.JoystickButton0,(KeyCode)999999})
                CheckThat(!test.Assign(0,key,true),"reserved shortcut "+key);
            var bad=original.Split(',');
            bad[1]=bad[2];
            CheckThat(!test.Load(string.Join(",",bad)) && !test.Load("") && !test.Load(original+",6") &&
                !test.Load("2"+original.Substring(1)) && test.Serialize()==original,"invalid layout is atomic");
            for(int i=0;i<FightKeys.Count;i++) for(int j=0;j<FightKeys.Count;j++) {
                var a=test[i];
                var b=test[j];
                CheckThat(test.Assign(i,b)==(i==j) && test.Assign(i,b,true) && test[i]==b && test[j]==a &&
                    test.Load(test.Serialize()) && test.Assign(i,a,true) && original==test.Serialize(),"swap all keys");
            }
            CheckThat(test.Assign(0,KeyCode.Keypad0) && test.Assign(1,KeyCode.Mouse4) &&
                test.Assign(2,KeyCode.LeftControl) && test.Assign(3,KeyCode.RightShift) &&
                test.Four(0)=="N0 M5 LCt RSh" && test.Load(test.Serialize()),"compact keys");
        }

        IEnumerator CheckBindings()
        {
            var end=new WaitForEndOfFrame();
            CheckKeyCodec();
            string original=keys.Serialize();
            Select("settings");
            yield return end;
            Select("traySetup"); yield return end;
            Select("traySetup"); yield return end;
            CheckThat(!showHands && PlayerPrefs.GetInt(HandsKey)==0,"keep setup on a second press");
            Select("keyEdit");
            yield return end;
            CheckThat(keyEditor && options.Count==19 && !options.Exists(c=>c.Id=="pause"),"keyboard sheet");
            CheckThat(options[0].Id=="keyHit" && options[13].Id=="keyRight" &&
                ControlName(0)=="무작위 이동 1" && ControlName(3)=="무작위 이동 4","movement row last");
            for(int i=0;i<options.Count;i++) for(int j=i+1;j<options.Count;j++)
                CheckThat(!options[i].Bounds.Overlaps(options[j].Bounds),"separate key targets "+i+" and "+j);
            Shot("bindings");
            Select("keyDodge");
            yield return end;
            CheckThat(listening==FightKeys.Dodge && options.Count==1,"keyboard capture isolates buttons");
            Shot("binding-capture");
            ListenForKey(KeyCode.T);
            yield return end;
            CheckThat(keyWarning!="" && listening==FightKeys.Dodge,"do not steal guide shortcut");
            ListenForKey(KeyCode.K);
            yield return end;
            CheckThat(listening<0 && pendingKeys[FightKeys.Dodge]==KeyCode.K,"assigned new key");
            for(int i=0;i<2;i++) {
                Select("keyDodge");
                yield return end;
                ListenForKey(KeyCode.Q);
                yield return end;
                CheckThat(options.Count==2 && pendingKeys[FightKeys.Dash]==KeyCode.Q,"no silent swap");
                if(i==0) Shot("binding-conflict");
                Select(i==0?"keyKeep":"keySwap");
                yield return end;
                CheckThat(pendingKeys[FightKeys.Dash]==(i==0?KeyCode.Q:KeyCode.K) &&
                    pendingKeys[FightKeys.Dodge]==(i==0?KeyCode.K:KeyCode.Q),"cancel or apply swap");
            }
            Select("keyHistory");
            yield return end;
            Select("keyDiscard");
            yield return end;
            CheckThat(!keyEditor && menu && keys.Serialize()==original,"cancel leaves bindings untouched");
            Select("keyEdit");
            yield return end;
            Select("keyUp");
            yield return end;
            CheckThat(listening==0,"movement remap on last row");
            ListenForKey(KeyCode.Keypad0);
            yield return end;
            CheckThat(listening==-1 && pendingKeys[0]==KeyCode.Keypad0 && focus==10,"return to movement key");
            Select("keyArrows");
            yield return end;
            VisibleLines("방향키 + ZXC");
            VisibleLines("저장하면 모든 조작키가 이 배치로 바뀝니다.      ·      Esc  취소      ·      Enter  선택");
            Select("keyHistory");
            yield return end;
            Select("keySave");
            yield return end;
            CheckThat(moveKey=="↑←↓→" && keys.ToggleHistory && dashKey=="X" && slamKey=="C" &&
                attackKey=="클릭 / Z" && LessonKeys[3]=="X" && !keyEditor && menu,"custom guide");
            Shot("binding-guide");
            Select("pause");
            yield return end;

            PracticeRate=0;
            coaching=false;
            Practice(117u);
            yield return end;
            CheckThat(bingoHint.Contains("Tab 한 번"),"draw shows custom history mode");
            Select("pause");
            yield return end;
            for(int pass=0;pass<2;pass++) {
                Select("keyEdit");
                yield return end;
                Select("keyHistoryKey");
                yield return end;
                ListenForKey(pass==0?KeyCode.H:KeyCode.Tab);
                yield return end;
                Select("keySave");
                yield return end;
                CheckThat(bingoHint.Contains(pass==0?"H 한 번":"Tab 한 번"),"refresh paused draw immediately");
            }
            Select("pause");
            yield return end;
            var bound=new[]{KeyCode.Z,KeyCode.Space,KeyCode.X,KeyCode.C,KeyCode.Mouse0,KeyCode.Q};
            int[] verbs={5,6,7,8,5,2};
            for(int i=0;i<bound.Length;i++) {
                Practice(117u);
                displayAt=Clock+30;
                while(game.Phase==Phase.Draw) local.Tick();
                ReadFightControls(k=>k==bound[i],k=>k==KeyCode.LeftArrow);
                var p=game.Players[me];
                CheckThat(p.Inputs==1 && p.Verb==verbs[i],"mapped or released control "+bound[i]);
                yield return end;
            }
            float until=Clock+8;
            while(openingWins<0 && Clock<until) yield return end;
            CheckThat(openingWins>=0,"opening estimate in history");
            ReadFightControls(k=>k==KeyCode.Alpha2 || k==KeyCode.Tab,k=>false);
            yield return end;
            yield return end;
            CheckThat(ShowingHistory && game.Players[me].Cheer==2,"toggle history and cheer");
            Shot("binding-history");
            ReadFightControls(k=>k==KeyCode.Tab,k=>false);
            yield return end;
            CheckThat(!ShowingHistory,"dismiss history");
            learned=7|(1<<5);
            coaching=true;
            lastLesson=-1;
            yield return end;
            Shot("binding-coach");
            coaching=false;
            local=null;
            game=null;
            PracticeRate=1;
            Go(Page.Home);
            yield return end;
            Debug.Log("FESTIVAL_KEYS_OK 196 swaps, discard, alternate layout, 6 inputs, history, cheers");
        }

        IEnumerator CheckBindingRestore()
        {
            var end=new WaitForEndOfFrame();
            CheckThat(keys.ToggleHistory && moveKey=="↑←↓→" && keys[FightKeys.ExtraAttack]==KeyCode.Z &&
                keys.Serialize()==PlayerPrefs.GetString(BindingId),"restore saved controls after relaunch");
            Select("settings");
            yield return end;
            CheckThat(!showHands,"restore key hints after relaunch");
            Select("trayResults"); yield return end;
            Select("trayResults"); yield return end;
            CheckThat(showHands && PlayerPrefs.GetInt(HandsKey)==1,"keep results on a second press");
            Select("keyEdit");
            yield return end;
            Select("keyDefault");
            yield return end;
            Select("keySave");
            yield return end;
            CheckThat(!keys.ToggleHistory && moveKey=="WASD" && keys.Serialize()==new FightKeys().Serialize(),
                "reset to standard controls");
            Select("pause");
            yield return end;
            PlayerPrefs.DeleteKey(BindingId);
            PlayerPrefs.DeleteKey(HandsKey);
            PlayerPrefs.Save();
            Debug.Log("FESTIVAL_BIND_LOAD_OK relaunch, default, clean");
        }
    }
}
#endif
