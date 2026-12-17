using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Text.RegularExpressions;
namespace QuestReel {
internal static class Shelf {
    static readonly Regex Progress=new Regex(@"(?<!\d)(\d{1,3})\s*(%|/\s*\d{1,3})\s*$");
    static readonly Regex Badge=new Regex(@"^(avatar decoration|orbs|profile effect|collectible|reward|nameplate|in.game (item|reward)|discord nitro|nitro|video quest)\b",RegexOptions.IgnoreCase);
    internal static string Clean(string s){return Regex.Replace(s.ToLowerInvariant(),@"[^a-z0-9]","");}
    // Match the filled circular glyph with a dark, right-facing triangle.
    // A percentage by itself is never enough to start a video.
    static bool VideoGlyph(Bitmap b,Line p) {
        int h=Math.Max(8,p.Height);
        for(int r=Math.Max(5,h/2);r<=Math.Min(28,h);r++){
            int d=(int)Math.Round(.65*r), m=Math.Max(1,r/4);
            for(int y=Math.Max(p.Y-h/3,r+1);y<=Math.Min(p.Y+h/3,b.Height-r-2);y++)
            for(int x=Math.Max(r+1,Math.Max(p.Left,p.Right-h*7));x<Math.Min(b.Width-r-1,p.Right-h);x++){
                var center=b.GetPixel(x,y).G;
                if(center>74 || b.GetPixel(x-d,y).G<center+58 || b.GetPixel(x+d,y).G<center+58)continue;
                if(b.GetPixel(x,y-d).G<center+58 || b.GetPixel(x,y+d).G<center+58)continue;
                if(b.GetPixel(x-r-1,y).G>80 || b.GetPixel(x+r+1,y).G>80 || b.GetPixel(x,y-r-1).G>80 || b.GetPixel(x,y+r+1).G>80)continue;
                int a=(int)Math.Round(.45*r);
                if(b.GetPixel(x-a,y-a).G<92 || b.GetPixel(x+a,y-a).G<92 ||
                   b.GetPixel(x+a,y+a).G<92 || b.GetPixel(x-a,y+a).G<92)continue;
                if(b.GetPixel(x-m,y-m).G<88 && b.GetPixel(x-m,y+m).G<88 &&
                   b.GetPixel(x+m,y-m).G>95 && b.GetPixel(x+m,y+m).G>95)return true;
            }
        }
        return false;
    }
    // A carousel button has a light horizontal shaft and two diagonal strokes on a dark square.
    static Point Arrow(Bitmap b, Featured card, int dir){
        int h=card.Size;
        int left=dir>0?card.Left+h*12:card.Left-h*4;
        int right=dir>0?card.Left+h*34:card.Left+h*6;
        for(int y=Math.Max(20,card.Y-h*21);y<Math.Min(b.Height-20,card.Y-h*6);y++)
        for(int x=Math.Max(20,left);x<Math.Min(b.Width-20,right);x++){
            if(b.GetPixel(x,y).G<186)continue;
            for(int r=Math.Max(5,h/3);r<=Math.Min(24,h+2);r++){
                if(x<=2*r || y<=2*r || x>=b.Width-2*r || y>=b.Height-2*r)continue;
                if(b.GetPixel(x-dir*r,y).G<115 || b.GetPixel(x+dir*r,y).G<115)continue;
                if(b.GetPixel(x+dir*(r+3),y).G>50 || b.GetPixel(x-dir*(r+3),y).G>50)continue;
                bool ok=true;
                for(int i=-r+1;i<r;i++)if(b.GetPixel(x+i,y).G<140){ok=false;break;}
                if(!ok)continue;
                foreach(int side in new[]{-1,1}){
                    if(b.GetPixel(x-dir*r,y+side*r).G>55 || b.GetPixel(x,y+side*(r+3)).G>55){ok=false;break;}
                    for(int i=2;i<r;i++){
                        int k=x+dir*(r-i),j=y+side*i;
                        if(Math.Max(b.GetPixel(k,j).G,Math.Max(b.GetPixel(k-1,j).G,b.GetPixel(k+1,j).G))<110){ok=false;break;}
                    }
                }
                if(ok)return new Point(x,y);
            }
        }
        return Point.Empty;
    }
    internal static void Detect(View v,Bitmap image) {
        var candidates=new List<Featured>();
        foreach(var l in v.Lines.OrderBy(t=>t.Left)){
            var match=Progress.Match(l.Text);
            if(!match.Success || match.Index<3 || l.Height<5)continue;
            int h=Math.Max(8,l.Height);
            string publisher=Regex.Replace(l.Text.Substring(0,match.Index).Trim(),@"\s+[0O©®●◉]$|^[0O©®●◉•e]\s+","").Trim();
            if(publisher.Length<2 || publisher.Contains(":") || l.Text.Contains(" / "))continue;
            var title=v.Lines.Where(a=>a.Y<l.Y-h && a.Y>l.Y-h*4 && a.Left>=l.Left-h*4 && a.Left<=l.Left+h &&
                a.Text.Length>2 && a.Height>=h*.65 && !Regex.IsMatch(a.Text,@"^(claim|watch|accept|resume|launch|play now|get tickets|buy now|shop now|sponsored)\b",RegexOptions.IgnoreCase))
                .OrderByDescending(a=>a.Y).FirstOrDefault();
            if(title==null || title.Right-title.Left>42*h)continue;
            var badge=v.Lines.FirstOrDefault(t=>t.Y<l.Y-10*h && t.Y>l.Y-44*h && Math.Abs(t.Left-title.Left)<h*2 && Badge.IsMatch(t.Text));
            bool percent=match.Groups[2].Value=="%";
            int value=int.Parse(match.Groups[1].Value);
            if(percent && value>100)continue;
            bool video=percent && VideoGlyph(image,l);
            bool complete=percent?value==100:value>=int.Parse(match.Groups[2].Value.Substring(1).Trim());
            bool mobile=v.Lines.Any(t=>t.Y<l.Y && t.Y>l.Y-h*29 && Math.Abs(t.Left-title.Left)<h*3 && Regex.IsMatch(t.Text,@"mobile only|watch on mobile|QR code",RegexOptions.IgnoreCase));
            string name=title.Text.TrimEnd('„','.','…',' ');
            candidates.Add(new Featured{Key="feature/"+Clean(publisher)+"/"+Clean(name),Title=name,
                Publisher=publisher,Progress=match.Value.Trim(),Video=video,Complete=complete,Mobile=mobile,Tagged=badge!=null,
                Kind=mobile?"Mobile":video?"Video":percent?"Quest":"Game",X=title.X,Y=title.Y,Left=title.Left,Size=h});
        }
        foreach(var c in candidates) {
            bool row=candidates.Any(o=>o!=c && Math.Abs(o.Y-c.Y)<c.Size && Math.Abs(o.Left-c.Left)>c.Size*10);
            if(!c.Tagged && !(v.Home && row))continue;
            if(!v.Grid && !row)continue;
            v.Features.Add(c);
        }
        if(v.Features.Count==0)return;
        v.Grid=true;
        v.Signature+="|"+string.Join("|",v.Features.Select(c=>c.Key+"@"+c.Y));
        var tagged=v.Features.Where(c=>c.Tagged).OrderBy(c=>c.Left).ToList();
        if(tagged.Count>0){
            v.Next=Arrow(image,tagged.Last(),1);
            v.Previous=Arrow(image,tagged.First(),-1);
        }
    }
    internal static bool Matches(Featured feature,Card c,IEnumerable<Featured> peers=null) {
        string name=Clean(feature.Title);
        string reward=Clean(c.Reward);
        if(name.EndsWith("orbs")){
            if(reward!=name)return false;
            var sponsor=Clean(feature.Publisher);
            if(sponsor.Length>1 && Clean(c.Publisher).Contains(sponsor))return true;
            // A cropped grid row may omit the sponsor but show the same campaign as a sibling reward.
            string campaign=Regex.Replace(Clean(c.Title),"quest$","");
            return peers!=null && campaign.Length>=7 && peers.Any(other=>other!=feature &&
                Clean(other.Publisher)==sponsor && Clean(other.Title).StartsWith(campaign));
        }
        if(name.Length<7 || reward.Length<7)return false;
        return reward.StartsWith(name) || name.StartsWith(reward);
    }
    static bool Similar(string a,string b) {
        if(a==b)return true;
        int tolerance=Math.Min(4,Math.Min(a.Length,b.Length)/6);
        if(tolerance==0 || Math.Abs(a.Length-b.Length)>tolerance)return false;
        var row=Enumerable.Range(0,b.Length+1).ToArray();
        for(int i=1;i<=a.Length;i++){
            int diagonal=row[0];row[0]=i;
            for(int j=1;j<=b.Length;j++){
                int prior=row[j];
                row[j]=Math.Min(diagonal+(a[i-1]==b[j-1]?0:1),Math.Min(row[j-1],prior)+1);
                diagonal=prior;
            }
        }
        return row[b.Length]<=tolerance;
    }
    internal static bool SameCard(Card a,Card b){
        if(a.Key==b.Key)return true;
        if(Math.Abs(a.X-b.X)>Math.Max(a.Width,b.Width)*.15)return false;
        string ta=Clean(a.Title),tb=Clean(b.Title);
        if(ta=="videoquest" || tb=="videoquest" || !Similar(ta,tb))return false;
        string ra=Clean(a.Reward),rb=Clean(b.Reward);
        if(ra=="" || rb=="" || ra==rb)return true;
        bool orbsA=ra.EndsWith("orbs"),orbsB=rb.EndsWith("orbs");
        if(orbsA!=orbsB)return false;
        if(orbsA)return ra.EndsWith(rb) || rb.EndsWith(ra);
        return Similar(ra,rb) || ra.StartsWith(rb) || rb.StartsWith(ra);
    }
}
}
