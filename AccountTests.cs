using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace QuestReel {
internal sealed class AccountTests : IAccounts {
    readonly AccountList menu=new AccountList {Active="profile_b"};
    readonly List<string> path=new List<string>();
    public AccountTests(){
        menu.Rows.Add("profile_a",new Point(100,60));
        menu.Rows.Add("profile_b",new Point(100,100));
        menu.Rows.Add("profile_c",new Point(100,140));
    }
    public AccountList CurrentMenu(){return menu;}
    public void Change(string from,string to,string[] known){
        menu.Validate(from,known);
        if(!menu.Rows.ContainsKey(to))throw new Exception("Unexpected target");
        path.Add(to);
        menu.Active=to;
        foreach(var id in known)menu.Rows[id]=new Point(100,200-menu.Rows[id].Y);
        menu.Validate(to,known);
    }
    static void Check(bool pass,string what){
        if(!pass)throw new Exception(what);
        Console.WriteLine("PASS "+what);
    }
    static void Stops(Action run,string what){
        try{run();}catch(InvalidOperationException){Check(true,what);return;}
        throw new Exception("Did not stop: "+what);
    }
    sealed class FakeWindow:IWindow {
        readonly View grid=new View{Grid=true,Home=true,Signature="one screen"};
        bool playing;
        public int opened,closed;
        public FakeWindow(bool video){
            grid.Cards.Add(new Card{Key="phone",Title="Phone",Mobile=true});
            if(video)grid.Cards.Add(new Card{Key="same",Title="Sample",Seconds=14});
        }
        public Frame Look(bool player=false){
            return new Frame{Image=new Bitmap(1,1),Scene=playing?
                new View{HasPlayer=true,Duration=14,Position=14,Done=true}:grid};
        }
        public void Wait(int ms){}
        public void Watch(Frame f,Card c){
            if(c.Mobile || ++opened>1)throw new Exception("Unexpected video");
            playing=true;
        }
        public void Dismiss(Frame f){playing=false;closed++;}
        public void Scroll(Frame f,bool up,int retry){}
        public void Turn(Frame f,bool right){throw new Exception("Unexpected carousel");}
        public void RevealTime(Frame f,int shift){}
    }
    static void QueueTest(bool scan){
        var fake=new AccountTests();
        var counts=new List<int>();
        var loop=new AccountLoop(fake,(k,t)=>{});
        loop.Run(i=>{
            var window=new FakeWindow(i!=2);
            int count=0;
            var runner=new Runner(window,(k,t)=>{if(k==(scan?"scan":"done"))count++;});
            runner.Run(scan);
            counts.Add(count);
            if(!runner.ListChecked || window.opened!=(scan?0:count) || window.closed!=window.opened)
                throw new Exception("Incomplete queue or unexpected player action");
            return count;
        },scan);
        Check(counts.SequenceEqual(new[]{1,0,1}) && fake.menu.Active=="profile_b",
            (scan?"scan":"play")+" handles duplicate videos across profiles and an empty middle queue");
    }
    static void Main(string[] input){
        QueueTest(true);
        QueueTest(false);
        var fake=new AccountTests();
        var logs=new List<string>();
        var loop=new AccountLoop(fake,(k,t)=>logs.Add(t));
        int calls=0;
        var status=loop.Run(i=>{calls++;return i==2?4:0;},true);
        Check(calls==3 && status.Contains("4 videos"),"empty accounts advance and counts aggregate");
        Check(String.Join(" ",fake.path)=="profile_a profile_c profile_b","reordered rows visited once, initial profile restored");
        Check(!logs.Any(t=>t.Contains("profile_")),"no account names in activity");
        fake.path.Clear();
        Stops(()=>loop.Run(i=>-1,false),"incomplete scan stops");
        Check(fake.path.Count==0,"no further account actions after failure");
        try{loop.Run(i=>{throw new OperationCanceledException();},false);throw new Exception("Cancellation ignored");}
        catch(OperationCanceledException){Check(fake.path.Count==0,"cancellation interrupts rotation immediately");}
        var known=fake.menu.Order;
        Stops(()=>fake.menu.Validate("profile_a",known),"wrong active account refused");
        fake.menu.Rows.Remove("profile_c");
        Stops(()=>fake.menu.Validate("profile_b",known),"removed account refused");
        fake.menu.Rows.Remove("profile_a");
        Check(loop.Run(i=>0,true).StartsWith("1 account ") && fake.path.Count==0,"single account never switches");
        var v=new View();v.Lines.Add(new Line{Text="Verification required"});
        Check(AccountUI.Blocked(v),"verification blocks menu input");
        v=new View{Width=1920,Height=1032};
        v.Lines.Add(new Line{Text="Voice Connected",Left=65,Y=863});
        Check(AccountUI.InCall(v),"active voice call blocks switching");
        v.Lines[0].Y=90;
        Check(!AccountUI.InCall(v),"unrelated header does not look like a call");
        if(input.Length==4){
            using(var first=new Bitmap(input[0]))
            using(var profile=new Bitmap(input[1]))
            using(var sub=new Bitmap(input[2]))
            using(var last=new Bitmap(input[3])){
                var p=AccountUI.Profile(Reader.Read(first));
                Check(p.X>20 && p.X<90 && p.Y>966 && p.Y<1023,"profile located above taskbar");
                Check(AccountUI.Switch(Reader.Read(profile))!=null,"profile menu recognized");
                var v2=Reader.Read(sub);
                var list=AccountUI.Parse(v2,sub);
                Check(list!=null && list.Rows.Count==3 && list.Rows[list.Active].Y<90,"three profile rows and active checkmark recognized");
                Check(AccountUI.Quests(Reader.Read(last))!=null,"Quests navigation distinguished from header");
                using(var blank=new Bitmap(sub.Width,sub.Height))
                    Check(AccountUI.Parse(v2,blank)==null,"no switching without a checkmark");
            }
        }
    }
}
}
