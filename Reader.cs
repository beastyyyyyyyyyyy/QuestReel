using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace QuestReel {
internal class Line {
    public string Text;
    public int X,Y,Left,Right,Height;
}
internal class Card {
    public string Title,Key,Label,Publisher="",Reward="";
    public int X,Y,Seconds,Width;
    public bool Mobile;
}
internal class Featured {
    public string Key,Title,Progress,Kind,Publisher;
    public int X,Y,Left,Size;
    public bool Video,Complete,Mobile,Tagged;
}
internal class View {
    public List<Line> Lines=new List<Line>();
    public List<Card> Cards=new List<Card>();
    public List<Featured> Features=new List<Featured>();
    public Point Next,Previous;
    public int Width,Height;
    public bool Grid,Phone,Challenge,Home,Done,HasPlayer,Unlocked;
    public bool AllTab,ClaimedTab;
    public int Position=-1, Duration=-1;
    public Line Reward;
    public string Signature;
    public bool Has(string pattern) {
        return Lines.Any(l=>Regex.IsMatch(l.Text,pattern,RegexOptions.IgnoreCase));
    }
    public bool Center(string pattern) {
        return Lines.Any(l=>l.X>Width*.18 && l.X<Width*.84 && l.Y>Height*.1 && l.Y<Height*.96 &&
             Regex.IsMatch(l.Text,pattern,RegexOptions.IgnoreCase));
    }
}
internal static class Reader {
    static readonly Regex Timed=new Regex(@"^(Watch|Resume)\s+([1-9][0-9]{0,2})\s*([sm])\s*[+*]?$", RegexOptions.IgnoreCase);
    static readonly Regex Mobile=new Regex(@"^(Watch on mobile|Continue on mobile|Watch on phone)$",RegexOptions.IgnoreCase);
    static readonly Regex Quest=new Regex(@"\bquest\b", RegexOptions.IgnoreCase);
    static OcrEngine engine;
    internal static bool Blue(Color c){
        return c.B>160 && c.B-c.R>75 && c.B-c.G>60 && c.R>40 && c.G>46 && Math.Abs(c.G-c.R)<45;
    }
    // Locate a continuous Discord primary button around the text on this frame.
    static int Button(Bitmap b,Line l) {
        int h=Math.Max(8,l.Height), left=0,right=0;
        int xl=l.Left-h, xr=l.Right+h;
        if(xl<0 || xr>=b.Width || l.Y<h || l.Y+h>=b.Height)return 0;
        if(!Blue(b.GetPixel(xl,l.Y)) || !Blue(b.GetPixel(xr,l.Y)))return 0;
        for(int x=xl;x>=0 && Blue(b.GetPixel(x,l.Y));x--)left++;
        for(int x=xr;x<b.Width && Blue(b.GetPixel(x,l.Y));x++)right++;
        int w=xr-xl+left+right;
        if(w<80 || w>640 || Math.Abs(left-right)>w*.17 || left<2 || right<2)return 0;
        if(!Blue(b.GetPixel(xl,l.Y-h*2/3)) || !Blue(b.GetPixel(xr,l.Y+h*2/3)))return 0;
        return w;
    }
    internal static View Read(Bitmap image, int offset=0) {
        if(engine==null)engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
        if(engine==null)throw new InvalidOperationException("Install English text recognition under Windows language options, then retry.");
        View v=new View{Width=image.Width,Height=image.Height};
        int w=image.Width-offset;
        double scale=Math.Min(2.0,(double)OcrEngine.MaxImageDimension/Math.Max(w,image.Height));
        using(Bitmap b=new Bitmap((int)(w*scale),(int)(image.Height*scale))){
            using(Graphics g=Graphics.FromImage(b))g.DrawImage(image,new Rectangle(0,0,b.Width,b.Height),offset,0,w,image.Height,GraphicsUnit.Pixel);
            var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            byte[] bytes=new byte[d.Stride*b.Height];
            try {Marshal.Copy(d.Scan0,bytes,0,bytes.Length);} finally{b.UnlockBits(d);}
            using(var s=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,b.Width,b.Height,BitmapAlphaMode.Ignore)){
                var result=engine.RecognizeAsync(s).AsTask().GetAwaiter().GetResult();
                foreach(var line in result.Lines){
                    if(line.Words.Count==0)continue;
                    var a=line.Words.First().BoundingRect;
                    var z=line.Words.Last().BoundingRect;
                    v.Lines.Add(new Line{Text=Regex.Replace(line.Text.Trim(),@"\s+"," "),
                        Left=offset+(int)(a.X/scale),Right=offset+(int)(z.Right/scale),
                        X=offset+(int)((a.X+z.Right)/2/scale),Y=(int)((a.Y+a.Height/2)/scale),Height=(int)(a.Height/scale)});
                }
            }
        }
        Classify(v,image);
        return v;
    }
    internal static void Classify(View v,Bitmap image) {
        v.Challenge=v.Has(@"captcha|verify (that )?you('|’)?(re| are) (a )?human|are you (a )?human|human verification|prove you('|’)?(re| are) human|security check|verify your (identity|account)|daily (quest )?(cap|limit) reached");
        v.Phone=v.Center(@"continue on your phone|scan (this |the |a )?QR\s*code|scan .*to continue the quest on your mobile");
        // OCR sometimes groups the two navigation tabs, includes their icon,
        // or reads a lower-case L as an upper-case I.
        var tabs=v.Lines.Where(l=>l.Y<v.Height*.2 && l.X>v.Width*.04);
        v.AllTab=tabs.Any(t=>Regex.IsMatch(t.Text,@"\bA[li1|]{2}\s*Quests\b",RegexOptions.IgnoreCase));
        v.ClaimedTab=tabs.Any(t=>Regex.IsMatch(t.Text,@"\bC[li1|]aimed\s*Quests\b",RegexOptions.IgnoreCase));
        v.Home=v.AllTab || v.ClaimedTab || v.Has(@"^(All Quests|Claimed Quests|Available Quests)$");
        v.Grid=v.Home || (v.Has("Promoted by") && v.Has(@"(watch the video|claim .*orbs|\baccept quest\b)"));
        v.Signature=String.Join("|",v.Lines.Where(l=>Regex.IsMatch(l.Text,@"(promoted by|quest$|^watch |^claim |^ends |^resume |^accept quest|^launch quest|^sponsored$|^avatar decoration|^orbs$|^available quests$|[0-9]%$|[0-9]/[0-9]+$)",RegexOptions.IgnoreCase)).OrderBy(l=>l.Y).ThenBy(l=>l.X).Select(l=>l.Text+"@"+l.Y));
        if(v.Signature.Length==0){
            // Loading and banner sections can move even when only the fixed header is legible.
            int hash=17;
            for(int y=v.Height/5;y<v.Height;y+=41)
                for(int x=v.Width/3;x<v.Width;x+=67)
                    hash=unchecked(hash*31+image.GetPixel(x,y).G/32);
            v.Signature="view"+hash;
        }
        if(v.Phone || v.Challenge)return;
        foreach(var l in v.Lines.Where(a=>a.Y>v.Height*.46 && a.X>v.Width*.48)){
            if(!Regex.IsMatch(l.Text,@"^.{0,3}Claim Reward$",RegexOptions.IgnoreCase))continue;
            int h=Math.Max(8,l.Height);
            var timer=v.Lines.FirstOrDefault(a=>a.X<l.X && a.Y<l.Y-2*h && a.Y>l.Y-12*h &&
                Regex.IsMatch(a.Text,@"\d{1,2}:\d\d\s*/\s*\d{1,2}:\d\d"));
            bool caption=v.Lines.Any(a=>a.X<l.X-v.Width*.20 && Math.Abs(a.Y-l.Y)<h*2.7 && Quest.IsMatch(a.Text));
            if(timer==null && (!caption || v.Lines.Any(a=>Math.Abs(a.Y-l.Y)<h*1.6 && a.X<l.X-h*6 &&
                Regex.IsMatch(a.Text,@"^(Watch |Resume |Accept Quest|Launch Quest|Claim Reward)",RegexOptions.IgnoreCase))))continue;
            v.Reward=l;
            v.HasPlayer=true;
            if(timer!=null){
                var m=Regex.Match(timer.Text,@"(\d{1,2}):(\d\d)\s*/\s*(\d{1,2}):(\d\d)");
                v.Position=int.Parse(m.Groups[1].Value)*60+int.Parse(m.Groups[2].Value);
                v.Duration=int.Parse(m.Groups[3].Value)*60+int.Parse(m.Groups[4].Value);
            }
            int right=l.Right+Math.Max(4,h/2);
            if(right<image.Width){
                var bg=image.GetPixel(right,l.Y);
                v.Unlocked=Blue(bg) || (bg.G>115 && bg.G>bg.R+40 && bg.G>bg.B+15);
            }
            v.Done=v.Duration>0 ? v.Position==v.Duration : v.Unlocked;
            break;
        }
        if(v.HasPlayer)return;
        Shelf.Detect(v,image);
        if(!v.Grid)return;
        foreach(Line l in v.Lines.OrderBy(l=>l.Y/6).ThenBy(l=>l.X)){
            var match=Timed.Match(l.Text);
            bool mobile=Mobile.IsMatch(l.Text);
            if(!match.Success && !mobile)continue;
            int width=Button(image,l);
            if(width==0)continue;
            var local=v.Lines.Where(a=>a.X>l.X-width*1.6 && a.X<l.X+width*.58 &&
                a.Y>l.Y-width*1.15 && a.Y<l.Y-width*.11).OrderBy(a=>a.Y).ToList();
            var title=local.LastOrDefault(a=>Quest.IsMatch(a.Text) && !Regex.IsMatch(a.Text,@"^(accept|launch|start|claim|play|watch)\b",RegexOptions.IgnoreCase));
            var prize=local.FirstOrDefault(a=>Regex.IsMatch(a.Text,@"\bclaim\s+",RegexOptions.IgnoreCase));
            var watch=local.Any(a=>Regex.IsMatch(a.Text,@"watch (the |a )?video",RegexOptions.IgnoreCase));
            if(title==null && (!watch || prize==null))continue;
            if(!watch && prize==null && !mobile)continue;
            if(match.Success && match.Groups[1].Value.Equals("Resume",StringComparison.OrdinalIgnoreCase) && !watch)continue;
            mobile=mobile || local.Any(a=>Regex.IsMatch(a.Text,@"QR\s*code|mobile.only|on (your )?(mobile|phone)",RegexOptions.IgnoreCase));
            string name=title==null?"Video quest":title.Text;
            if(title!=null) {
                var prev=local.LastOrDefault(a=>a.Y<title.Y && title.Y-a.Y<width*.105 && a.Text==a.Text.ToUpperInvariant() && a.Text.Length>5);
                if(prev!=null)name=prev.Text+" "+Regex.Replace(name,@"^[^A-Z]+","");
            }
            // Ignore a cropped top row already seen fully on the preceding screen.
            if(title==null && l.Y<width*1.16)continue;
            string reward=prize==null?"":prize.Text;
            if(Regex.IsMatch(reward,@"\borbs\b",RegexOptions.IgnoreCase))
                reward=Regex.Replace(reward,@"\borbs\b.*$","orbs",RegexOptions.IgnoreCase);
            var promo=String.Join(" ",local.Where(a=>a.Y<l.Y-width*.68 && a.Y>l.Y-width*1.13 && !Regex.IsMatch(a.Text,@"^Ends ")).OrderBy(a=>a.Left).Select(a=>a.Text));
            string plain=Regex.Replace(reward,@"^.*?\bclaim\s+(?:an?\s+)?","",RegexOptions.IgnoreCase);
            var orb=Regex.Match(string.Join(" ",local.Select(a=>a.Text)),@"(?:win|earn|get|unlock)\s+(\d[\d,]*)\s*orbs",RegexOptions.IgnoreCase);
            if(!orb.Success)orb=Regex.Match(plain,@"(\d[\d,]*)\s*orbs",RegexOptions.IgnoreCase);
            if(orb.Success)plain=orb.Groups[1].Value.TrimStart('0').Replace(",","")+" Orbs";
            else if(prize!=null && !Regex.IsMatch(reward,@"\borbs\b",RegexOptions.IgnoreCase)){
                var second=local.FirstOrDefault(a=>a.Y>prize.Y && a.Y-prize.Y<width*.14 && Math.Abs(a.Left-prize.Left)<width*.13 && !Regex.IsMatch(a.Text,@"^(watch|play|stream)\b",RegexOptions.IgnoreCase));
                if(second!=null)plain+=" "+second.Text;
            }
            string key=Shelf.Clean(name)+"/"+Shelf.Clean(plain);
            v.Cards.Add(new Card{Title=name,Key=key,Label=l.Text,Publisher=promo,Reward=plain,X=l.X,Y=l.Y,Width=width,Mobile=mobile,Seconds=match.Success?Int32.Parse(match.Groups[2].Value)*(match.Groups[3].Value.ToLower()=="m"?60:1):0});
        }
    }
}
}
