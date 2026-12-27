namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Reuse public captions across rendered frames. Network snapshots
        // replace every Impact, so key by displayed content, not references.
        struct HitWords
        {
            (string,string,string,int,int,bool,bool,int) key;
            public string Amount,Target,Badge,Link,Description,Lead,ShortLead;

            public void Read(Impact h,string from,string to,string mate,int verdict)
            {
                var next=(from,to,mate,h.Cause,h.Delta,h.From==h.To,h.To<0,verdict);
                if(key==next) return;
                key=next;
                Amount=Roster.Change(h);
                Target=to+"  "+Amount;
                Badge=h.To<0?Amount:Target;
                Link=to+" "+Amount;
                Lead=ShortLead=mate==null?from:from+" + "+mate;
                if(h.Cause==Technique.Overtime) {
                    Lead=ShortLead=Roster.RulingName(verdict);
                    Link=Roster.RulingSide(h)+" "+Amount;
                } else if(h.Order>0) {
                    string skill=h.Cause==Technique.Echo?"두 번째 쿵":h.Cause==Technique.Bloom?"사탕":Technique.Name(h.Cause);
                    Lead=from+" · "+skill;
                    ShortLead=from.Length>4?from:from+" "+(Technique.IsSeal(h.Cause)?shortSeals[h.Cause]:skill);
                }
                Description=Roster.Describe(h,from,to,mate,verdict);
            }
        }
        // During play at most four links of a single combo are on screen.
        readonly HitWords[] captions=new HitWords[4];

        int VerdictOf(Impact h)
        {
            if(h.Cause!=Technique.Overtime) return 0;
            if(page==Page.Shelf) return shelf[shelfIndex].Verdict;
            return Moment.Verdict(session,h);
        }

        ref HitWords Caption(Impact h)
        {
            ref var text=ref captions[h.Order];
            text.Read(h,NameOf(h.From),NameOf(h.To),h.Partner<0?null:NameOf(h.Partner),VerdictOf(h));
            return ref text;
        }

        readonly (string Name,bool Mine,bool Away,bool Star,string Text)[] tags=
            new (string,bool,bool,bool,string)[4];
        // The same crew is on the floor for the live hit and the replay.
        bool TurnLabels => game.Turn!=null && (InFight || Replay);

        string PlayerCaption(int seat,bool away,bool star)
        {
            string name=TurnLabels?turnName[seat]:NameOf(seat);
            bool mine=seat==me;
            ref var last=ref tags[seat];
            if(last.Name!=name || last.Mine!=mine || last.Away!=away || last.Star!=star)
                last=(name,mine,away,star,(mine?"나 ":"")+name+(away?"  자동":"")+(star?"  인기 폭발":""));
            return last.Text;
        }

        (int Stage,int Rule,bool Frenzy,string Text) headingText;
        string RoundHeading()
        {
            if(headingText.Text==null || headingText.Stage!=game.Stage || headingText.Rule!=game.Rule ||
               headingText.Frenzy!=game.Frenzy) {
                string title=game.Rule>0?Roster.Rules[game.Rule]+(game.Frenzy?" 발동":""):Roster.Streets[0];
                headingText=(game.Stage,game.Rule,game.Frenzy,Roster.Rounds[game.Stage]+"   /   "+title);
            }
            return headingText.Text;
        }

        (string Key,int Lines,string Action,string Text) footer;
        string CardStatus(int lines,string action)
        {
            if(footer.Lines!=lines || footer.Key!=historyKey || footer.Action!=action)
                footer=(historyKey,lines,action,historyKey+"  빙고 "+lines+"줄    ·    "+action);
            return footer.Text;
        }
    }
}
