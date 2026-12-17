using System;
using System.Collections.Generic;
using System.Linq;
namespace QuestReel {
internal interface IWindow {
    Frame Look(bool player=false);
    void Wait(int ms);
    void Watch(Frame f,Card c);
    void Dismiss(Frame f);
    void Scroll(Frame f,bool up,int retry);
    void Turn(Frame f,bool right);
    void RevealTime(Frame f,int shift);
}
internal class Playback {
    int remaining=-1, confirmations=0;
    double observedAt;
    public bool Ended(View v, double elapsed) {
        if(v.Duration>0 && v.Position>=0 && v.Position<=v.Duration) {
            remaining=v.Duration-v.Position;
            observedAt=elapsed;
        }
        if(v.Challenge || v.Phone || !v.HasPlayer || !v.Done) {confirmations=0;return false;}
        // A disabled Claim Reward control is present even at the start.
        bool atEnd=v.Duration>0 && v.Position==v.Duration;
        bool enabledWithoutTime=v.Unlocked && v.Position<0 && remaining>=0 && remaining<=3 && elapsed-observedAt>=remaining+1;
        if(!atEnd && !enabledWithoutTime){confirmations=0;return false;}
        return ++confirmations>=2;
    }
}
internal class Runner {
    internal bool ListChecked {get;private set;}
    readonly IWindow client;
    readonly Action<string,string> report;
    readonly Action<Card,string> onScan;
    readonly Dictionary<string,Card> pending;
    readonly Action<Card,bool> resolved;
    readonly int requested;
    readonly List<Card> seen=new List<Card>();
    bool Seen(Card c){return seen.Any(old=>Shelf.SameCard(c,old));}
    readonly Dictionary<string,Featured> featured=new Dictionary<string,Featured>();
    readonly HashSet<string> shelfSteps=new HashSet<string>();
    readonly HashSet<string> matches=new HashSet<string>();
    bool forward;
    bool ReadShelf(Frame f){
        var v=f.Scene;
        if(v.Features.Count==0)return false;
        foreach(var item in v.Features){
            if(featured.ContainsKey(item.Key))continue;
            featured.Add(item.Key,item);
            report("featured",item.Kind+"  "+item.Progress+"   ·   "+item.Title+"  ·  "+item.Publisher);
        }
        if(shelfSteps.Count>=24)return false;
        var keys=String.Join("|",v.Features.Select(t=>t.Key));
        if(!forward && !v.Previous.IsEmpty && shelfSteps.Add("L"+keys)){
            client.Turn(f,false);client.Wait(850);return true;
        }
        if(v.Previous.IsEmpty && v.Next.IsEmpty)return false;
        forward=true;
        if(!v.Next.IsEmpty && shelfSteps.Add("R"+keys)){
            client.Turn(f,true);client.Wait(850);return true;
        }
        return false;
    }
    string Display(Card c){
        var feature=featured.Values.FirstOrDefault(t=>t.Video && !t.Complete && !t.Mobile && Shelf.Matches(t,c,featured.Values));
        if(feature==null)return c.Title;
        matches.Add(feature.Key);
        return c.Title+"  ·  Featured";
    }
    public Runner(IWindow d,Action<string,string> log,IEnumerable<Card> selection=null,Action<Card,string> scanned=null,Action<Card,bool> completed=null){
        client=d;report=log;onScan=scanned;resolved=completed;
        if(selection==null)return;
        pending=new Dictionary<string,Card>();
        foreach(var c in selection)if(!c.Mobile && !String.IsNullOrEmpty(c.Key))pending[c.Key]=c;
        requested=pending.Count;
    }
    void Resolve(Card c,bool finished){
        if(pending!=null)pending.Remove(c.Key);
        if(resolved!=null)resolved(c,finished);
    }
    static void Check(View v) {
        if(v.Challenge)throw new InvalidOperationException("Discord needs your attention. Check the prompt manually.");
    }
    void ReturnToGrid(){
        for(int i=0;i<5;i++){
            client.Wait(600);
            using(var f=client.Look()){
                Check(f.Scene);
                if(!f.Scene.Phone && !f.Scene.HasPlayer && f.Scene.Grid)return;
            }
        }
        throw new InvalidOperationException("The quest list did not reappear. Close the dialog manually.");
    }
    bool Play(Card card){
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var tracker=new Playback();
        bool found=false,ended=false;
        int misses=0,step=0;
        while(watch.Elapsed.TotalSeconds<1200){
            client.Wait(step++==0?1100:1350);
            using(var f=client.Look(true)){
                var v=f.Scene;
                Check(v);
                if(v.Phone) {
                    client.Dismiss(f);
                    report("mobile",card.Title);
                    break;
                }
                if(!v.HasPlayer){
                    if(++misses>=6)throw new InvalidOperationException(found?"Player no longer visible. Check Discord before restarting.":"Could not confirm playback. Check the open quest in Discord.");
                    continue;
                }
                misses=0;
                if(!found){report("playing",card.Title);found=true;}
                if(tracker.Ended(v,watch.Elapsed.TotalSeconds)){
                    client.Dismiss(f);
                    report("done",card.Title);
                    ended=true;
                    break;
                }
                if((v.Position<0 && (step%4==1 || v.Unlocked)) ||
                   (v.Position>=0 && v.Duration-v.Position<=10))
                    client.RevealTime(f,step%2==0 ? 12 : (step%8<4 ? -12 : -24));
                if(watch.Elapsed.TotalSeconds>1180)throw new InvalidOperationException("Playback is taking longer than expected. Check Discord.");
            }
        }
        ReturnToGrid();
        return ended;
    }
    void ToTop(){
        string last=null;
        int still=0;
        for(int i=0;i<=60;i++){
            using(var f=client.Look()){
                var v=f.Scene;
                Check(v);
                if(v.Phone || v.HasPlayer || !v.Grid)throw new InvalidOperationException("Open All Quests and close any dialogs.");
                if(v.Signature==last)still++;else still=0;
                if(still>=2)return;
                last=v.Signature;
                client.Scroll(f,true,still);
            }
            client.Wait(550);
        }
        throw new InvalidOperationException("Could not confirm the top of All Quests. Wait for the list to settle and retry.");
    }
    public string Run(bool preview){
        if(pending!=null && requested==0)return "No playable videos selected.";
        string last=null;
        int staticCount=0,scrolls=0,found=0,missing=0;
        bool first=true,rewound=false;
        while(true){
            using(var f=client.Look()){
                View v=f.Scene;
                Check(v);
                if(v.Phone){
                    if(preview)return "Phone prompt detected. Scan left it open.";
                    if(!first)throw new InvalidOperationException("Check the phone prompt in Discord.");
                    client.Dismiss(f);
                    report("mobile","Phone prompt");
                    first=false;
                    ReturnToGrid();
                    continue;
                }
                if(v.HasPlayer)throw new InvalidOperationException("Close the open video and start from All Quests.");
                if(!v.Grid) {
                    if(first)throw new InvalidOperationException("Open Quests → All Quests in Discord. Use the English interface.");
                    if(++missing<=3){client.Wait(900);continue;}
                    throw new InvalidOperationException("Lost the quest list while scrolling. Check Discord and restart.");
                }
                if(first && !v.Home && v.Cards.Count==0 && v.Features.Count==0)throw new InvalidOperationException("Show the All Quests tab and its video cards.");
                first=false;
                if(!rewound){
                    report("stage","Finding the top of All Quests");
                    ToTop();
                    rewound=true;
                    report("stage",preview?"Scanning all rows":"Checking all rows for videos");
                    continue;
                }
                missing=0;
                if(ReadShelf(f)){last=null;staticCount=0;continue;}
                foreach(var c in v.Cards.Where(c=>c.Mobile && !Seen(c))){
                    seen.Add(c);report("mobile",Display(c));
                    if(!preview)Resolve(c,false);
                }
                if(pending!=null && pending.Count==0)return "Selection checked. Mobile quests were skipped.";
                if(preview) {
                    foreach(var c in v.Cards.Where(c=>!c.Mobile)){
                        var label=Display(c);
                        if(!Seen(c)){
                            seen.Add(c);found++;
                            string entry=c.Title+"  ·  "+c.Label+"  ·  "+c.Reward+(label==c.Title?"":"  ·  Featured");
                            if(onScan==null)report("scan",entry);else onScan(c,entry);
                        }
                    }
                }
                var card=preview?null:v.Cards.FirstOrDefault(c=>!c.Mobile && !Seen(c) && (pending==null || pending.ContainsKey(c.Key)));
                if(card!=null){
                    seen.Add(card);
                    last=null;staticCount=0;
                    client.Watch(f,card);
                    report("open",Display(card));
                    Resolve(card,Play(card));
                    if(pending!=null && pending.Count==0)return "Selection finished. Claim any rewards in Discord.";
                    continue;
                }
                if(v.Signature==last)staticCount++;else staticCount=0;
                if(staticCount>=3){
                    ListChecked=true;
                    if(pending!=null){
                        foreach(var missed in pending.Values)report("unmatched",missed.Title+"  ·  No current Watch button");
                        return pending.Count+" of "+requested+" selected videos could not be matched. Scan again.";
                    }
                    foreach(var t in featured.Values.Where(t=>t.Video && !t.Complete && !t.Mobile && !matches.Contains(t.Key)))
                        report("unmatched",t.Title+"  ·  No matching Watch button");
                    if(preview)return found+" video"+(found==1?"":"s")+" found. "+featured.Count+" featured cards checked. No quests opened.";
                    return "Reached the end of the list. Rewards are yours to claim.";
                }
                if(++scrolls>160)throw new InvalidOperationException("Scrolling limit reached. Check the remaining rows manually.");
                last=v.Signature;
                client.Scroll(f,false,staticCount);
            }
            client.Wait(staticCount==0?650:staticCount==1?1100:2000);
        }
    }
}
}
