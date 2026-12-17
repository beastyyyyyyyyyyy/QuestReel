using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace QuestReel {
// Menu labels are transient identifiers. Never include them in reports or exceptions.
internal sealed class AccountList {
    internal readonly Dictionary<string,Point> Rows=new Dictionary<string,Point>(StringComparer.OrdinalIgnoreCase);
    internal string Active;
    internal string[] Order {
        get { return new[]{Active}.Concat(Rows.Where(r=>r.Key!=Active).OrderBy(r=>r.Value.Y).Select(r=>r.Key)).ToArray(); }
    }
    internal void Validate(string expected,string[] known){
        if(Active==null || Active!=expected || Rows.Count!=known.Length || !known.All(Rows.ContainsKey))
            throw new InvalidOperationException("The active account or account list changed. Check Discord before restarting.");
    }
}
internal static class AccountUI {
    internal static bool InCall(View v){
        return v.Lines.Any(t=>t.Left<v.Width*.28 &&
            (t.Y>v.Height*.68 && Regex.IsMatch(t.Text,@"\b(voice connected|voice connecting|rtc connecting|in a call|disconnect call|streaming to)\b",RegexOptions.IgnoreCase)
             || Regex.IsMatch(t.Text,@"^Open Call$",RegexOptions.IgnoreCase)));
    }
    internal static bool Blocked(View v){
        return v.Challenge || v.Phone || v.HasPlayer ||
            v.Has(@"^(log in|login|welcome back!|enter your password|two.factor authentication|check your email|verify your email|verification required|switch failed|account disabled|sign in|something.s going on here|log in with qr code)$");
    }
    internal static Line Quests(View v){
        var q=v.Lines.FirstOrDefault(t=>Regex.IsMatch(t.Text,@"^(?:.\s+)?Quests$") && t.X<v.Width*.42 && t.Y>v.Height*.075 && t.Y<v.Height*.58);
        if(q==null)return null;
        var neighbors=v.Lines.Where(a=>Math.Abs(a.Left-q.Left)<Math.Max(36,q.Height*3) && a.Y<q.Y &&
            Regex.IsMatch(a.Text,@"^(?:.{1,3}\s+)?(Friends|Nitro|Nitro Home|Shop)(?: NEW)?$",RegexOptions.IgnoreCase));
        return neighbors.Select(t=>t.Text).Distinct().Count()>=2?q:null;
    }
    internal static Point Profile(View v){
        var q=Quests(v);
        if(q==null || !v.Grid || Blocked(v))return Point.Empty;
        var above=v.Lines.FirstOrDefault(a=>a.Y<q.Y && Math.Abs(a.Left-q.Left)<Math.Max(36,q.Height*3) && Regex.IsMatch(a.Text,@"^(?:.{1,3}\s+)?Shop(?: NEW)?$"));
        int step=above==null?(int)Math.Round(q.Y/5.74):q.Y-above.Y;
        if(step<25 || step>96 || q.Left<step*2.2 || q.Left>step*4.1)return Point.Empty;
        var status=v.Lines.LastOrDefault(t=>t.Y>v.Height-step*2.4 && t.Left<step*3 &&
            Regex.IsMatch(t.Text,@"^(?:.\s+)?(Do Not Disturb|Online|Idle|Invisible|Offline)$",RegexOptions.IgnoreCase));
        int y=status==null?v.Height-(int)(step*.94):status.Y-step/4;
        return new Point((int)(step*.96),y);
    }
    internal static Line Switch(View v){
        return v.Lines.FirstOrDefault(t=>t.Left<v.Width*.32 && Regex.IsMatch(t.Text,@"^(?:.{1,3}\s*)?s?witch\s*accounts(?:\s*.)?$",RegexOptions.IgnoreCase) &&
            v.Lines.Any(a=>Math.Abs(a.Left-t.Left)<Math.Max(30,t.Height*3) &&
                ((a.Y>t.Y && a.Y-t.Y<Math.Max(90,t.Height*8) && Regex.IsMatch(a.Text,@"Copy User [il1]D",RegexOptions.IgnoreCase)) ||
                 (Regex.IsMatch(a.Text,@"\b(Edit Profile|Badges|Clips|Do Not Disturb|[0-9,]+ Orbs)\b",RegexOptions.IgnoreCase) && a.Y<t.Y))));
    }
    // A narrow second pass separates menu labels from profile icons and card text.
    internal static void ReadMenu(View v,Bitmap image,double unit){
        if(Switch(v)!=null)return;
        int x=(int)(unit*63),y=Math.Max(0,v.Height-(int)(unit*520));
        int w=Math.Min((int)(unit*182),v.Width-x);
        if(w<60)return;
        using(var strip=image.Clone(new Rectangle(x,y,w,v.Height-y),image.PixelFormat)){
            var extra=Reader.Read(strip);
            foreach(var l in extra.Lines){
                l.Left+=x;l.Right+=x;l.X+=x;l.Y+=y;
                v.Lines.Add(l);
            }
        }
    }
    static bool IsChecked(Bitmap b,Line row,int step){
        int y0=Math.Max(0,row.Y-step/4),y1=Math.Min(b.Height,row.Y+step/4);
        int blue=0,white=0;
        for(int x=row.Right+2;x<Math.Min(row.Left+step*5,b.Width);x++){
            for(int y=y0;y<y1;y++){
                var c=b.GetPixel(x,y);
                if(Reader.Blue(c))blue++;
                if(c.R>195 && c.G>195 && c.B>195)white++;
            }
            if(blue>step*step*.040 && white>=2)return true;
        }
        return false;
    }
    internal static AccountList Parse(View v,Bitmap image){
        var sw=Switch(v);
        if(sw==null || Blocked(v))return null;
        var end=v.Lines.FirstOrDefault(a=>a.Text=="Manage Accounts" && a.Left>sw.Right && a.Y>sw.Y);
        if(end==null)return null;
        int step=(int)Math.Round((end.Right-end.Left)*.375);
        if(step<23 || step>100 || end.Left-sw.Left<step*3 || end.Left-sw.Left>step*9)return null;
        var list=new AccountList();
        // Read consecutive rows immediately above Manage Accounts, bounded by the submenu.
        var lines=v.Lines.Where(a=>a.Left>end.Left+step*.38 && a.Left<end.Left+step*1.24 &&
                a.Y<end.Y-step*.7 && a.Y>end.Y-step*5.9 && a.Right<end.Left+step*5.35)
            .OrderByDescending(a=>a.Y).ToArray();
        for(int i=0;i<lines.Length && i<5;i++){
            var row=lines[i];
            if(Math.Abs((end.Y-row.Y)/((double)step)-(1.35+i))>.29)break;
            string id=row.Text.ToLowerInvariant().Trim();
            if(!Regex.IsMatch(id,@"^[a-z0-9_.]{2,32}$") || list.Rows.ContainsKey(id))return null;
            list.Rows.Add(id,new Point(row.X,row.Y));
            if(IsChecked(image,row,step)){
                if(list.Active!=null)return null;
                list.Active=id;
            }
        }
        if(list.Active==null || list.Rows.Count==0)return null;
        if(sw.Y<list.Rows.Values.Min(p=>p.Y)-step || sw.Y>list.Rows.Values.Max(p=>p.Y)+step)return null;
        return list;
    }
}

internal interface IAccounts {
    AccountList CurrentMenu();
    void Change(string from,string to,string[] known);
}
internal partial class Desktop : IAccounts {
    static void RequireAccountSurface(View v){
        if(AccountUI.Blocked(v))throw new InvalidOperationException("Discord needs attention. Account switching stopped.");
    }
    void QuestPage(bool allowNavigation,bool checkOnly=false){
        bool clicked=false;
        string needed="All Quests";
        for(int i=0;i<16;i++){
            using(var f=Look(true)){
                var v=f.Scene;
                RequireAccountSurface(v);
                var nav=AccountUI.Quests(v);
                if(!checkOnly && AccountUI.InCall(v))throw new InvalidOperationException("Voice call detected. Finish your call before switching accounts.");
                bool available=v.Has(@"^Available Quests$");
                bool tabs=v.AllTab && v.ClaimedTab || available && (v.AllTab || v.ClaimedTab);
                needed=nav==null?"the Home sidebar":!tabs?"the quest tabs":"loaded quest cards";
                if(nav!=null && tabs &&
                    (v.Features.Count!=0 || v.Cards.Count!=0 || v.Has(@"^(Available Quests|No quests available|No available quests)|^Promoted by|^Sponsored$|^Claim Reward$|^Ends \d")))return;
                if(allowNavigation && nav!=null && !clicked && !v.Home){
                    ClickVerified(f,nav.X,nav.Y,17,7);
                    clicked=true;
                }
            }
            if(!allowNavigation && i>=2)break;
            Wait(750);
        }
        throw new InvalidOperationException("Could not read "+needed+". Open Home → Quests → All Quests with the default zoom and dark theme.");
    }
    AccountList Menu(string from,string target,string[] known){
        double unit;
        using(var home=Look(true)){
            var p=AccountUI.Profile(home.Scene);
            if(p.IsEmpty || AccountUI.Switch(home.Scene)!=null)
                throw new InvalidOperationException("Close Discord menus and show the All Quests page.");
            unit=p.X/38.0;
            ClickVerified(home,p.X,p.Y,8,8);
        }
        Wait(550);
        using(var profile=Look(true)){
            RequireAccountSurface(profile.Scene);
            AccountUI.ReadMenu(profile.Scene,profile.Image,unit);
            if(target!=null && AccountUI.InCall(profile.Scene))throw new InvalidOperationException("Finish your call before switching accounts.");
            var sw=AccountUI.Switch(profile.Scene);
            if(sw==null)throw new InvalidOperationException("Could not read Switch Accounts. No profile was selected.");
            Move(profile,new Point(profile.Area.Left+sw.X,profile.Area.Top+sw.Y));
        }
        Wait(650);
        AccountList prior=null;
        for(int i=0;i<4;i++){
            using(var menu=Look(true)){
                RequireAccountSurface(menu.Scene);
                AccountUI.ReadMenu(menu.Scene,menu.Image,unit);
                var list=AccountUI.Parse(menu.Scene,menu.Image);
                if(list!=null && prior!=null && list.Active==prior.Active && list.Order.SequenceEqual(prior.Order)){
                    if(known!=null)list.Validate(from,known);
                    if(target!=null){
                        if(AccountUI.InCall(menu.Scene))throw new InvalidOperationException("Call detected. Account switching stopped.");
                        Point location;
                        if(target==list.Active || !list.Rows.TryGetValue(target,out location) || prior.Rows[target]!=location)
                            throw new InvalidOperationException("The profile row moved. Switching stopped.");
                        ClickVerified(menu,location.X,location.Y,12,6);
                    }else{
                        for(int j=0;j<2;j++){
                            Send(new Input{Type=1,Key=27},new Input{Type=1,Key=27,KeyFlags=2});
                            Wait(340);
                            using(var check=Look(true)){
                                RequireAccountSurface(check.Scene);
                                AccountUI.ReadMenu(check.Scene,check.Image,unit);
                                if(AccountUI.Switch(check.Scene)==null && check.Scene.Home && !check.Scene.Has(@"^Manage Accounts$"))return list;
                            }
                        }
                        throw new InvalidOperationException("Close the profile menu manually, then retry.");
                    }
                    return list;
                }
                prior=list;
            }
            Wait(350);
        }
        throw new InvalidOperationException("Could not verify the account list and active checkmark. No profile was selected.");
    }
    public AccountList CurrentMenu(){
        QuestPage(false);
        return Menu(null,null,null);
    }
    internal string CheckMenu(){
        QuestPage(false,true);
        bool call;
        using(var f=Look(true))call=AccountUI.InCall(f.Scene);
        int n=Menu(null,null,null).Rows.Count;
        return n+" signed-in profile"+(n==1?"":"s")+" detected. No accounts changed."+(call?" Finish your call before switching.":"");
    }
    public void Change(string from,string to,string[] known){
        QuestPage(false);
        Menu(from,to,known);
        Wait(3500);
        QuestPage(true);
        Menu(to,null,known);
        QuestPage(false);
    }
}
internal sealed class AccountLoop {
    readonly IAccounts ui;
    readonly Action<string,string> log;
    internal AccountLoop(IAccounts client,Action<string,string> report){ui=client;log=report;}
    internal string Run(Func<int,int> process,bool scan){
        var current=ui.CurrentMenu();
        var order=current.Order;
        if(order.Length<1 || order.Length>5)throw new InvalidOperationException("Could not verify the signed-in profiles.");
        int total=0;
        for(int i=0;i<order.Length;i++){
            if(i>0)ui.Change(order[i-1],order[i],order);
            log("account","Account "+(i+1)+" of "+order.Length);
            int count=process(i+1);
            if(count<0)throw new InvalidOperationException("Could not verify this account's list. No further switches.");
            total+=count;
            log("summary","Account "+(i+1)+"  ·  "+count+(scan?" available":" finished"));
        }
        if(order.Length>1)ui.Change(order.Last(),order.First(),order);
        return order.Length+" account"+(order.Length==1?"":"s")+" checked. "+total+" videos "+(scan?"found.":"finished.")+" Starting account active.";
    }
}
}
