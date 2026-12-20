#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckEntrance()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            Shot("home");
            yield return CheckLobbyTickets();
            Select("settings"); yield return end;
            CheckThat(menu && !HomeNumber(k=>true),"no shortcuts under settings");
            Shot("settings");
            Select("pause"); yield return end;
            Select("shiftMenu"); yield return end;
            CheckThat(shiftOpen && !HomeNumber(k=>true),"no shortcuts under difficulty");
            Shot("levels");
            Select("shift0"); yield return end;
            for(int bank=0;bank<2;bank++) {
                for(int key=0;key<3;key++) {
                    KeyCode shortcut=(bank==0?KeyCode.Alpha1:KeyCode.Keypad1)+key;
                    CheckThat(page==Page.Home && HomeNumber(k=>k==shortcut),"home shortcut "+shortcut);
                    yield return end;
                    CheckThat(page==(key==0?Page.Draft:key==1?Page.Connect:Page.Book) &&
                        !HomeNumber(k=>true),"shortcut target "+shortcut);
                    if(key==0 && bank==0) {
                        for(int i=0;i<4;i++) {
                            feedback=i==3?0:2;
                            Select("hero"+i);
                            pickedAt=-1;
                            yield return end;
                            CheckThat(selected==i && options.Exists(c=>c.Id=="start" && c.Active),"staff pass "+i);
                            Shot("draft"+i);
                        }
                        feedback=2;
                    }
                    if(key==1 && bank==0) {
                        Shot("connect");
                        Select("nightSwitch"); yield return end;
                        CheckThat(nightMode,"connect can select expedition");
                        Shot("invite");
                        Select("code"); yield return end;
                        code="ABCD23";
                        yield return end;
                        CheckThat(edit=="code" && !Wire.IsInvite(code),"partial invite editing");
                        Shot("partial");
                        code="ABCD23O5WXYZ";
                        yield return end;
                        CheckThat(InvalidDigit(code)==6 && !Wire.IsInvite(code),"invalid character position");
                        Shot("invalid");
                        Select("join"); yield return end;
                        CheckThat(page==Page.Connect && link==null,"invalid code stays here");
                        PasteInternet("abcd 2345-wxyz");
                        yield return end;
                        CheckThat(code=="ABCD2345WXYZ" && InvalidDigit(code)<0 && focus>=0 &&
                            options[focus].Id=="join" && link==null,"paste regrouping with explicit join");
                        Shot("filled");
                        Select("nightSwitch"); yield return end;
                        CheckThat(code=="ABCD2345WXYZ" && !nightMode,"selection leaves code alone");
                        Select("mode"); yield return end;
                        CheckThat(!internet && options.Exists(c=>c.Id=="lan"),"local mode available");
                        Shot("local");
                        Select("mode"); yield return end;
                    }
                    if(key==2 && bank==0) Shot("book");
                    Select("back"); yield return end;
                }
            }
            Select("nightHome"); yield return end;
            Shot("departure");
            Select("nightSolo"); yield return end;
            CheckThat(page==Page.Draft && nightMode,"expedition draft");
            Shot("nightDraft");
            Select("back"); yield return end;
            Select("nightLeave"); yield return end;
            CheckThat(page==Page.Home && !nightMode && !network && game==null,"back to poster");
            Debug.Log("FESTIVAL_ENTRANCE_OK shortcuts=6 passes=4 lobbies=8");
        }
    }
}
#endif
