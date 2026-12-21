using System;
using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        SceneSearch finder;
        bool searching,replaceQuery;
        string searchText="",composing="";
        Reel beforeSearch;
        int beforeDistrict,beforeFocus;
        bool Finding => searching && page==Page.Cinema;
        int copiedFilm=-1;
        float copiedFilmUntil;
        string FilmNumber => finder.Selected<0?"":"#"+(finder.Selected+1).ToString("000");

        bool CopyNumber()
        {
            if(!Finding || finder.Selected<0) return false;
#if FESTIVAL_PROBE
            if(testFilmClipboard!=null) testFilmClipboard=FilmNumber;
            else
#endif
            GUIUtility.systemCopyBuffer=FilmNumber;
            copiedFilm=finder.Selected;
            copiedFilmUntil=Clock+1.8f;
            return true;
        }
        static readonly string[] Suggestions={"보스 키링","적 회복","동전 세우기","상어","전원 야근","200-K"};
        static readonly string[] SuggestIds={"turnFilmTag0","turnFilmTag1","turnFilmTag2","turnFilmTag3","turnFilmTag4","turnFilmTag5"};

        void OpenSearch()
        {
            copiedFilm=-1;
            beforeSearch=reel;
            beforeDistrict=district;
            beforeFocus=focus;
            if(finder==null) finder=new SceneSearch();
            searching=true;
            randomScreening=false;
            SetQuery("");
            finder.Select(0);
            ClearChoices(options);
        }

        void CloseSearch()
        {
            searching=replaceQuery=false;
            searchText=composing="";
            reel=beforeSearch; district=beforeDistrict;
            focus=beforeFocus; focusMouse=false;
            ClearChoices(options);
        }

        void SetQuery(string text,bool select=false)
        {
            searchText=SceneSearch.Clean(text);
            composing="";
            replaceQuery=select && searchText.Length>0;
            finder.Find(searchText);
            focusMouse=false;
        }

        void ChooseFilm()
        {
            if(finder.Selected<0) return;
            searchText=finder.Query;
            replaceQuery=false;
            composing="";
            PlaySample(finder.Selected);
        }

        // Only the currently visible row may start a film. A click can arrive
        // on the same frame that a new IME syllable changes the result list.
        bool FindAction(string id)
        {
            if(id=="turnFilmLeaveFind" || id=="turnFilmBack") CloseSearch();
            else if(id=="turnFilmPoster" && PosterReady) ChooseFilm();
            else if(id=="turnFilmCopy") return CopyNumber();
            else if(id=="turnFilmClear") SetQuery("");
            else if(id=="turnFilmInput") replaceQuery=searchText.Length>0;
            else if(id=="turnFilmFindPrev" || id=="turnFilmFindNext")
                finder.Flip(id=="turnFilmFindPrev"?-1:1);
            else {
                int suggestion=Array.IndexOf(SuggestIds,id);
                if(suggestion>=0) SetQuery(Suggestions[suggestion],true);
                else {
                    const string tag="turnFilmMatch";
                    if(!id.StartsWith(tag,StringComparison.Ordinal) ||
                        !int.TryParse(id.Substring(tag.Length),out int index)) return false;
                    int row=finder.Position(index);
                    if(row<0 || row/SceneSearch.PageSize!=finder.Page || !finder.Select(row)) return false;
                    ChooseFilm();
                }
            }
            return true;
        }

        void FindKeys(Vector2 pos)
        {
            bool ctrl=Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
            bool paste=ctrl && Down(KeyCode.V);
            var typed=paste?GUIUtility.systemCopyBuffer:ctrl?"":Input.inputString;
            if(!ReadQuery(Down,typed,Input.compositionString,ctrl,paste))
                Navigate(pos,true);
        }

        bool ReadQuery(Func<KeyCode,bool> down,string typed,string ime,bool ctrl,bool paste)
        {
            if(down(KeyCode.JoystickButton1) || down(KeyCode.F2)) {
                Activate("turnFilmLeaveFind");
                return true;
            }
            bool hadIme=composing.Length>0;
            if(down(KeyCode.Escape) && !hadIme && string.IsNullOrEmpty(ime)) {
                Activate("turnFilmLeaveFind");
                return true;
            }
            if(down(KeyCode.F6)) { CopyNumber(); return true; }
            if(paste && typed!=null && typed.TrimStart().StartsWith("#",StringComparison.Ordinal)) {
                SetQuery(typed.Trim());
                return true;
            }
            if(ctrl && (down(KeyCode.A) || down(KeyCode.F))) {
                replaceQuery=searchText.Length>0;
                return true;
            }
            string previous=finder.Query;
            bool refreshing=hadIme || !string.IsNullOrEmpty(ime) || !string.IsNullOrEmpty(typed);
            // Do not let composition backspaces or Enter also delete a
            // committed syllable or start a film. IME text is preview only.
            composing=SceneSearch.Clean(ime);
            if(!hadIme && composing.Length==0 && (down(KeyCode.Backspace) || down(KeyCode.Delete))) {
                if(replaceQuery || down(KeyCode.Delete)) SetQuery("");
                else if(searchText.Length>0) SetQuery(searchText.Substring(0,searchText.Length-1));
                return true;
            }
            if(!string.IsNullOrEmpty(typed)) {
                if(!paste) typed=typed.Replace("\n","").Replace("\r","").Replace("\t","");
                if(typed.Length>0) {
                    string updated=SceneSearch.Clean((replaceQuery?"":searchText)+typed);
                    if(!replaceQuery || updated.Length>0) {
                        searchText=updated;
                        replaceQuery=false;
                    }
                }
            }
            if(refreshing) finder.Find((replaceQuery && composing.Length>0?"":searchText)+composing);
            if(previous!=finder.Query) { focusMouse=false; return true; }
            if(composing.Length>0 || hadIme) return false;
            if(down(KeyCode.Return) || down(KeyCode.KeypadEnter) || down(KeyCode.JoystickButton0)) {
                ChooseFilm();
                return true;
            }
            if(down(KeyCode.PageUp) || down(KeyCode.JoystickButton4)) finder.Flip(-1);
            else if(down(KeyCode.PageDown) || down(KeyCode.JoystickButton5)) finder.Flip(1);
            else if(down(KeyCode.Home)) finder.Select(0);
            else if(down(KeyCode.End)) finder.Select(finder.Count-1);
            else if(down(KeyCode.LeftArrow)) finder.Move(-1);
            else if(down(KeyCode.RightArrow) || down(KeyCode.Tab)) finder.Move(1);
            else if(down(KeyCode.UpArrow)) finder.Move(PosterReady?-1:-2);
            else if(down(KeyCode.DownArrow)) finder.Move(PosterReady?1:2);
            else return false;
            focusMouse=false; replaceQuery=false;
            return true;
        }
    }
}
