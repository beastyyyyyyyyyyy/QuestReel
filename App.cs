using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Linq;
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
namespace QuestReel {
class App {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    Window win;
    IntPtr handle;
    CancellationTokenSource source;
    int opened,finished,skipped,found,featureCount;
    class Entry {
        public Card Video; public string Detail;
        public CheckBox Check; public Button Play; public Border Panel;
        public bool Resolved;
    }
    readonly List<Entry> results=new List<Entry>();
    bool changing;
    bool Across { get { return Get<CheckBox>("AllAccounts").IsChecked==true; } }
    string tab;
    void Switch(string page){
        tab=page;
        foreach(string name in new[]{"Log","Features","Videos"}){
            bool active=page==name;
            Get<StackPanel>(name).Visibility=active?Visibility.Visible:Visibility.Collapsed;
            var b=Get<Button>(name=="Log"?"LogTab":name=="Features"?"Toggle":"ListTab");
            b.Background=Paint(active?"#443860":"#21222B");
            b.Foreground=Paint(active?"#F4EFFF":"#B5B7C8");
        }
        Get<Grid>("Tools").Visibility=page=="Videos"?Visibility.Visible:Visibility.Collapsed;
        Get<ScrollViewer>("Feed").ScrollToTop();
        Refresh();
    }
    List<Card> Selection(){
        var active=results.Where(e=>!e.Resolved);
        if(active.Any(e=>e.Check.IsChecked==true))active=active.Where(e=>e.Check.IsChecked==true);
        else active=active.Where(e=>e.Panel.Visibility==Visibility.Visible);
        return active.Select(e=>e.Video).ToList();
    }
    void Refresh(){
        if(changing)return;
        var query=Get<TextBox>("Search").Text.Trim();
        Get<TextBlock>("Hint").Visibility=query.Length==0?Visibility.Visible:Visibility.Collapsed;
        foreach(var e in results){
            e.Panel.Visibility=e.Detail.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;
            e.Panel.Background=Paint(e.Check.IsChecked==true?"#302843":"#1A1B23");
            e.Check.IsEnabled=e.Play.IsEnabled=source==null && !e.Resolved;
        }
        int visible=results.Count(e=>e.Panel.Visibility==Visibility.Visible);
        Get<TextBlock>("NoMatch").Visibility=tab=="Videos" && visible==0?Visibility.Visible:Visibility.Collapsed;
        Get<Button>("ListTab").Content="Videos  "+results.Count;
        Get<Button>("ListTab").IsEnabled=results.Count>0 && !Across;
        Get<Button>("Pick").IsEnabled=source==null && results.Any(e=>!e.Resolved && e.Panel.Visibility==Visibility.Visible);
        Get<Button>("Clear").IsEnabled=source==null && (query.Length>0 || results.Any(e=>e.Check.IsChecked==true));
        var start=Get<Button>("Start");
        start.IsEnabled=true;
        Get<Button>("Scan").Content=Across?"Scan accounts":"Scan only";
        if(source!=null){start.Content="Stop  ·  F8";return;}
        if(Across){start.Content="▶   Play across accounts";return;}
        if(results.Count==0){start.Content="▶   Start queue";return;}
        var chosen=Selection();
        int marked=results.Count(e=>e.Check.IsChecked==true);
        start.IsEnabled=chosen.Count>0;
        start.Content=chosen.Count==0?"No playable matches":"▶   Play "+(marked>0?"selected":query.Length>0?"matches":"all")+"  ("+chosen.Count+")";
    }
    void Mark(bool select){
        changing=true;
        if(!select)Get<TextBox>("Search").Clear();
        foreach(var e in results)if(!e.Resolved && (!select || e.Panel.Visibility==Visibility.Visible))e.Check.IsChecked=select;
        changing=false;Refresh();
    }
    void VideoRow(Card c,string detail){
        var e=new Entry{Video=c,Detail=detail};
        var row=new DockPanel();
        e.Panel=new Border{Child=row,CornerRadius=new CornerRadius(9),Padding=new Thickness(13,9,10,9),Margin=new Thickness(0,0,4,5)};
        e.Check=new CheckBox{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,12,0),ToolTip="Include in selection"};
        System.Windows.Automation.AutomationProperties.SetName(e.Check,"Select "+detail);
        e.Check.Checked+=delegate{Refresh();};e.Check.Unchecked+=delegate{Refresh();};
        row.Children.Add(e.Check);
        e.Play=new Button{Content="▶  Play",FontSize=12,Width=72,Height=30,Margin=new Thickness(12,0,0,0),ToolTip="Play only this video\n"+detail};
        e.Play.Click+=delegate{if(source==null && !e.Resolved)Begin(false,new List<Card>{c});};
        DockPanel.SetDock(e.Play,Dock.Right);row.Children.Add(e.Play);
        var labels=new StackPanel{ToolTip=detail};
        labels.Children.Add(new TextBlock{Text=c.Title,FontWeight=FontWeights.SemiBold,FontSize=13,TextTrimming=TextTrimming.CharacterEllipsis});
        var sub=detail.Substring(c.Title.Length).Trim(' ','·');
        labels.Children.Add(new TextBlock{Text=sub,FontSize=12,Foreground=Paint("#B7B3C9"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,0)});
        row.Children.Add(labels);
        results.Add(e);
        Get<StackPanel>("Videos").Children.Add(e.Panel);
        Refresh();
    }
    void Resolved(Card card,bool finishedVideo){
        if(win.Dispatcher.HasShutdownStarted)return;
        win.Dispatcher.Invoke(new Action(delegate{
            foreach(var e in results.Where(x=>x.Video.Key==card.Key)){
                e.Resolved=true;e.Check.IsChecked=false;
                e.Play.Content=finishedVideo?"Finished":"Mobile";
                e.Play.Foreground=Paint(finishedVideo?"#70ECCC":"#C9B7F8");
            }
            Refresh();
        }));
    }
    T Get<T>(string name) where T:class{return win.FindName(name) as T;}
    void Text(string name,string value){Get<TextBlock>(name).Text=value;}
    static Brush Paint(string color){return (Brush)new BrushConverter().ConvertFrom(color);}
    IntPtr Hook(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==0x312 && w.ToInt32()==731 && source!=null){source.Cancel();handled=true;}
        return IntPtr.Zero;
    }
    void Row(string state,string detail,string color="#C2B2FF",bool feature=false) {
        var log=Get<StackPanel>(feature?"Features":"Log");
        var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
        row.Children.Add(new TextBlock{Text=state,Width=100,Foreground=Paint(color),FontWeight=FontWeights.SemiBold,FontSize=13});
        row.Children.Add(new TextBlock{Text=detail,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,Foreground=Paint("#D5D5E4"),FontSize=13,ToolTip=detail});
        if(feature)log.Children.Add(row);else log.Children.Insert(0,row);
    }
    void Scanned(Card c,string detail){
        if(win.Dispatcher.HasShutdownStarted)return;
        win.Dispatcher.Invoke(new Action(delegate{
            Text("Opened",(++found).ToString());win.Title="Scanning • "+found+" found • F8 to stop";
            VideoRow(c,detail);
        }));
    }
    void Update(string code,string detail){
        if(win.Dispatcher.HasShutdownStarted)return;
        win.Dispatcher.Invoke(new Action(delegate{
            string kind="Found",color="#C2B2FF";
            switch(code) {
                case "account":kind="Profile";color="#76E1C0";win.Title=detail+" • F8 to stop";break;
                case "summary":kind="Summary";color="#76E1C0";break;
                case "featured":
                    featureCount++;
                    var parts=detail.Split(new[]{"   ·   "},StringSplitOptions.None);
                    Row(parts[0],parts[1],"#A2E2D1",true);
                    Get<Button>("Toggle").IsEnabled=true;
                    Get<Button>("Toggle").Content="Featured  "+featureCount;
                    return;
                case "unmatched":kind="Check";color="#FFBC83";break;
                case "stage":kind="Queue";win.Title=detail+" • F8 to stop";break;
                case "scan":Text("Opened",(++found).ToString());win.Title="Scanning • "+found+" found • F8 to stop";break;
                case "mobile":kind="Skipped";Text("Skipped",(++skipped).ToString());break;
                case "open":kind="Opening";Text("Opened",(++opened).ToString());break;
                case "playing":kind="Playing";win.Title="Playing • "+detail+" • F8 to stop";break;
                case "done":kind="Finished";color="#76E1C0";Text("Finished",(++finished).ToString());break;
            }
            Row(kind,detail,color);
        }));
    }
    void State(string name,string note,string dot){
        Text("State",name);Text("Note",note);
        Get<System.Windows.Shapes.Ellipse>("Dot").Fill=Paint(dot);
    }
    void AccountMode(){
        if(source!=null)return;
        Get<Button>("CheckMenu").Visibility=Across?Visibility.Visible:Visibility.Collapsed;
        if(Across){
            Switch("Log");
            State("All accounts","Runs the full list for every signed-in profile, then returns to the first. Discord may restrict automation.","#FFBC83");
        }else State("Ready","Only the current profile will be used. Open All Quests before starting.","#76E1C0");
        Refresh();
    }
    string RunAcross(Desktop d,bool preview){
        var loop=new AccountLoop(d,Update);
        return loop.Run(delegate(int index){
            int count=0;
            Action<string,string> progress=delegate(string code,string detail){
                if(code=="featured")return;
                if(code==(preview?"scan":"done"))count++;
                Update(code,detail);
            };
            var runner=new Runner(d,progress);
            runner.Run(preview);
            if(!runner.ListChecked)throw new InvalidOperationException("The quest list could not be verified. Switching stopped.");
            return count;
        },preview);
    }
    async void Begin(bool preview,List<Card> selection=null,bool checkOnly=false) {
        if(source!=null){source.Cancel();return;}
        bool across=Across;
        var h=Desktop.Find();
        if(h==IntPtr.Zero){State("Offline","Open the Discord desktop app, select Quests → All Quests, then try again.","#FFBC83");return;}
        if(!RegisterHotKey(handle,731,0x4000,0x77)){State("Stopped","F8 is in use by another program. Free the shortcut to start safely.","#FFBC83");return;}
        source=new CancellationTokenSource();
        Get<CheckBox>("AllAccounts").IsEnabled=false;
        Get<Button>("CheckMenu").IsEnabled=false;
        var token=source.Token;
        Get<StackPanel>("Log").Children.Clear();
        Get<StackPanel>("Features").Children.Clear();
        if(preview || across){
            results.Clear();Get<StackPanel>("Videos").Children.Clear();Get<TextBox>("Search").Clear();
        }
        Get<Border>("Hero").Visibility=Visibility.Collapsed;
        featureCount=0;Switch("Log");
        Get<Button>("Toggle").Content="Featured  0";
        Get<Button>("Toggle").IsEnabled=false;
        opened=finished=skipped=found=0;
        Text("CountLabel",preview?"Found":"Opened");
        Text("Opened","0");Text("Finished","0");Text("Skipped","0");
        Get<Button>("Start").Content="Stop queue";
        Get<Button>("Scan").IsEnabled=false;
        State(preview?"Scanning":"Running","Leave Discord in front. Press F8 at any time to stop.","#76E1C0");
        win.Title="Quest Reel • F8 to stop";
        Desktop.Activate(h);
        win.WindowState=WindowState.Minimized;
        try{
            string result=await Task.Run(delegate{
                var d=new Desktop(h,token);
                Thread.Sleep(700);
                d.Guard();
                if(checkOnly)return d.CheckMenu();
                return across?RunAcross(d,preview):new Runner(d,Update,selection,Scanned,Resolved).Run(preview);
            });
            if(checkOnly)Row("Profiles",result,"#76E1C0");
            State(checkOnly?"Checked":preview?"Scanned":"Finished",result,"#76E1C0");
        }catch(OperationCanceledException){State("Stopped","Queue stopped. Any open video stays under your control.","#FFBC83");}
        catch(Exception e){State("Stopped",e.Message,"#FFBC83");}
        finally{
            UnregisterHotKey(handle,731);
            source.Dispose();source=null;
            Get<CheckBox>("AllAccounts").IsEnabled=true;
            Get<Button>("CheckMenu").IsEnabled=true;
            win.Title="Quest Reel";
            Switch(preview && results.Count>0?"Videos":"Log");
            if(results.Count==0)Get<Border>("Hero").Visibility=Visibility.Visible;
            Get<Button>("Scan").IsEnabled=true;
            win.WindowState=WindowState.Normal;
        }
    }
    void Run(string[] args){
        var app=new Application();
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))win=(Window)XamlReader.Load(stream);
        win.Height=Math.Min(win.Height,SystemParameters.WorkArea.Height-8);
        win.SourceInitialized+=delegate{
            handle=new WindowInteropHelper(win).Handle;
            HwndSource.FromHwnd(handle).AddHook(Hook);
        };
        win.Closing+=delegate{if(source!=null){source.Cancel();UnregisterHotKey(handle,731);}};
        Get<CheckBox>("AllAccounts").Checked+=delegate{AccountMode();};
        Get<CheckBox>("AllAccounts").Unchecked+=delegate{AccountMode();};
        Get<Button>("Start").Click+=delegate{Begin(false,Across || results.Count==0?null:Selection());};
        Get<Button>("Scan").Click+=delegate{Begin(true);};
        Get<Button>("CheckMenu").Click+=delegate{Begin(true,null,true);};
        Get<Button>("Toggle").Click+=delegate{Switch("Features");};
        Get<Button>("ListTab").Click+=delegate{Switch("Videos");};
        Get<Button>("LogTab").Click+=delegate{Switch("Log");};
        Get<Button>("Pick").Click+=delegate{Mark(true);};
        Get<Button>("Clear").Click+=delegate{Mark(false);};
        Get<TextBox>("Search").TextChanged+=delegate{Refresh();Get<ScrollViewer>("Feed").ScrollToTop();};
        Switch("Log");
        Row("Caution","Discord may restrict accounts for automation.");
        Row("Ready","Both modes scroll from top to bottom.");
#if PREVIEW
        win.ContentRendered+=delegate{
            var panel=(FrameworkElement)win.Content;
            var r=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
            r.Render(panel);
            var file=new PngBitmapEncoder();
            file.Frames.Add(BitmapFrame.Create(r));
            using(var output=File.Create("work\\ui.png"))file.Save(output);
            win.Close();
        };
#endif
        app.Run(win);
    }
    [STAThread] static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
        try{new App().Run(args);}catch(Exception e){
#if PREVIEW
            Console.WriteLine(e.ToString());Environment.ExitCode=1;
#else
            MessageBox.Show(e.Message,"Quest Reel");
#endif
        }
    }
}
}
