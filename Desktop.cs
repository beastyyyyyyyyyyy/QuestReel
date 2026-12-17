using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace QuestReel {
internal class Frame:IDisposable {
    internal Bitmap Image;
    internal View Scene;
    internal Rectangle Area;
    public void Dispose(){Image.Dispose();}
}
internal partial class Desktop : IWindow {
    [StructLayout(LayoutKind.Sequential)]struct Rect {public int L,T,R,B;}
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int how);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point pt);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] messages,int size);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)]public uint Type;
        [FieldOffset(8)]public ushort Key;
        [FieldOffset(12)]public uint KeyFlags;
        [FieldOffset(16)]public int Data;
        [FieldOffset(20)]public uint Flags;
    }
    internal static bool IsClient(string name) {
        return new[]{"Discord","DiscordPTB","DiscordCanary","DiscordDevelopment"}.Contains(name,StringComparer.OrdinalIgnoreCase);
    }
    internal static IntPtr Find() {
        foreach(var p in Process.GetProcesses())using(p){
            try{if(IsClient(p.ProcessName) && p.MainWindowHandle!=IntPtr.Zero)return p.MainWindowHandle;}catch{}
        }
        return IntPtr.Zero;
    }
    readonly IntPtr window;
    readonly int process;
    readonly CancellationToken stop;
    internal Desktop(IntPtr h,CancellationToken cancel) {
        window=h;stop=cancel;
        GetWindowThreadProcessId(window,out process);
        using(var p=Process.GetProcessById(process))if(!IsClient(p.ProcessName))throw new InvalidOperationException("Open the Discord desktop app first.");
    }
    internal static void Activate(IntPtr target){
        if(IsIconic(target))ShowWindowAsync(target,9);
        SetForegroundWindow(target);
    }
    public void Guard() {
        stop.ThrowIfCancellationRequested();
        int pid;
        GetWindowThreadProcessId(window,out pid);
        if(window!=GetForegroundWindow() || pid!=process || IsIconic(window))
            throw new InvalidOperationException("Discord lost focus. Return to All Quests and start again.");
        if((GetAsyncKeyState(0x77)&0x8000)!=0)throw new OperationCanceledException();
    }
    public void Wait(int ms){
        for(int t=0;t<ms;t+=100){Guard();Thread.Sleep(Math.Min(ms-t,100));}
    }
    Rectangle Bounds(){
        Rect r;
        Point origin=new Point(0,0);
        if(!GetClientRect(window,out r) || !ClientToScreen(window,ref origin) || r.R<720 || r.B<480)
            throw new InvalidOperationException("Maximize Discord to make the quest buttons readable.");
        var result=new Rectangle(origin.X,origin.Y,r.R,r.B);
        var visible=Rectangle.Intersect(System.Windows.Forms.Screen.FromRectangle(result).Bounds,result);
        if(visible.Width<result.Width-32 || visible.Height<result.Height-32)
            throw new InvalidOperationException("Keep the whole Discord window visible on one monitor.");
        return visible;
    }
    static Bitmap Capture(Rectangle r) {
        var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
        try{using(var g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);return b;}
        catch{b.Dispose();throw;}
    }
    public Frame Look(bool player=false) {
        Guard();
        var area=Bounds();
        var frame=new Frame{Area=area,Image=Capture(area)};
        try{
            Guard();
            frame.Scene=Reader.Read(frame.Image,player ? 0 : Math.Min(290,area.Width/6));
            Guard();
            return frame;
        }catch{frame.Dispose();throw;}
    }
    void Send(params Input[] messages) {
        Guard();
        foreach(int k in new[]{1,2,16,17,18,91,92})if((GetAsyncKeyState(k)&0x8000)!=0)
            throw new InvalidOperationException("A mouse button or modifier key was held. Queue stopped.");
        if(SendInput((uint)messages.Length,messages,40)!=messages.Length)throw new InvalidOperationException("Windows blocked the input. Queue stopped.");
    }
    void Target(Frame f,Point p) {
        Guard();
        if(f.Area!=Bounds() || GetAncestor(WindowFromPoint(p),2)!=window)
            throw new InvalidOperationException("Discord moved or another window covered it. Start again.");
    }
    void Move(Frame f,Point p) {
        Target(f,p);
        Point now;
        if(!SetCursorPos(p.X,p.Y) || !GetCursorPos(out now) || now!=p)
            throw new InvalidOperationException("Could not reach the video button.");
        Target(f,p);
    }
    public void Watch(Frame f,Card c){
        var v=f.Scene;
        if(!v.Grid || v.Challenge || v.Phone || c.Mobile || c.Seconds<=0 || !v.Cards.Contains(c))
            throw new InvalidOperationException("No safe Watch button.");
        ClickVerified(f,c.X,c.Y,(int)(c.Width*.43),Math.Max(8,Math.Min(16,c.Width/15)));
    }
    public void Turn(Frame f,bool right){
        var v=f.Scene;
        Point button=right?v.Next:v.Previous;
        if(!v.Grid || button.IsEmpty || v.Challenge || v.Phone || v.HasPlayer || !v.Features.Any(c=>c.Tagged))
            throw new InvalidOperationException("Could not confirm the carousel arrow.");
        ClickVerified(f,button.X,button.Y,10,10);
        Park(f);
    }
    void ClickVerified(Frame f,int x0,int y0,int half,int h){
        var p=new Point(f.Area.X+x0,f.Area.Y+y0);
        Target(f,p);
        // Recheck the actual button pixels immediately before moving the cursor.
        var box=new Rectangle(p.X-half,p.Y-h,half*2,h*2);
        using(var live=Capture(box)){
            int changed=0;
            for(int y=0;y<live.Height;y++)for(int x=0;x<live.Width;x++){
                Color a=f.Image.GetPixel(x0-half+x,y0-h+y), b=live.GetPixel(x,y);
                if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)>45)changed++;
            }
            if(changed>live.Width*live.Height/120)throw new InvalidOperationException("The control changed. Wait for Discord to settle and retry.");
        }
        Move(f,p);
        Send(new Input{Flags=2},new Input{Flags=4});
    }
    public void Dismiss(Frame f) {
        if(!(f.Scene.Phone || f.Scene.Done) || f.Scene.Challenge || Bounds()!=f.Area)
            throw new InvalidOperationException("Unrecognized dialog. Close it manually.");
        Send(new Input{Type=1,Key=27},new Input{Type=1,Key=27,KeyFlags=2});
    }
    public void RevealTime(Frame f,int shift){
        if(f.Scene.HasPlayer && !f.Scene.Challenge && !f.Scene.Phone)
            Move(f,new Point(f.Area.Left+f.Area.Width/2+shift,f.Area.Top+f.Area.Height/2));
    }
    void Park(Frame f){
        Wait(130);
        Move(f,new Point(f.Area.Left+f.Area.Width*2/3,f.Area.Top+53));
    }
    public void Scroll(Frame f,bool up,int retry){
        if(!f.Scene.Grid || f.Scene.Phone || f.Scene.Challenge || f.Scene.HasPlayer)
            throw new InvalidOperationException("Open All Quests and restart.");
        int lines=System.Windows.Forms.SystemInformation.MouseWheelScrollLines;
        if(lines==0)throw new InvalidOperationException("Windows wheel scrolling is disabled. Enable scrolling and restart.");
        // Wheel over the quest pane. Retry away from hover previews and nested controls.
        double x=retry==0?.68:retry==1?.82:.53;
        var p=new Point(f.Area.Left+(int)(f.Area.Width*x), f.Area.Top+(int)(f.Area.Height*(retry==1?.42:.61)));
        Move(f,p);
        Wait(100);
        Target(f,p);
        Point current;
        if(!GetCursorPos(out current) || current!=p)throw new InvalidOperationException("Keep the mouse still while scrolling.");
        // Aim for about a third of a screen on descent so adjacent scans overlap.
        int units=lines<0 ? 30 : Math.Max(20,Math.Min(480,(int)(f.Area.Height*1.1/lines)));
        Send(new Input{Data=up?1200:-units,Flags=0x800});
        Park(f);
    }
}
}
