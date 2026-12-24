using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JianLai {
    internal static class Art {
        static readonly Dictionary<string,BitmapSource> cache=new Dictionary<string,BitmapSource>();
        static readonly Dictionary<string,SolidColorBrush> paints=new Dictionary<string,SolidColorBrush>();
        public static readonly CultureInfo Lang=CultureInfo.GetCultureInfo("zh-CN");
        public static T Ready<T>(T b) where T:Freezable{if(b.CanFreeze)b.Freeze();return b;}
        public static BitmapSource Stock(string name){
            BitmapSource value;
            if(!cache.TryGetValue(name,out value)){
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
                    if(stream==null)throw new FileNotFoundException("缺少画卷 "+name);
                    value=ReadImage(stream,0);
                }cache[name]=value;
            }
            return value;
        }
        static BitmapSource ReadImage(Stream stream,int limit) {
            var b=new BitmapImage();
            b.BeginInit(); b.CacheOption=BitmapCacheOption.OnLoad; b.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
            b.StreamSource=stream;
            if(limit>0)b.DecodePixelWidth=limit;
            b.EndInit();return Ready(b);
        }
        public static BitmapSource Local(string path) {
            if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path)||path.StartsWith(@"\\")||!new[]{".png",".jpg",".jpeg",".bmp"}.Contains(Path.GetExtension(path).ToLowerInvariant()))
                throw new IOException("请选择本机的 PNG、JPG 或 BMP 图片。");
            using(var s=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                if(s.Length>64L*1024*1024)throw new IOException("请选择小于 64 MB 的图片。");
                var frame=BitmapFrame.Create(s,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
                int w=frame.PixelWidth,h=frame.PixelHeight;
                if(w<100||h<100||(long)w*h>80000000||h>5L*w||w>10L*h)throw new IOException("请换一张尺寸合适的图片，推荐横向 16∶9。");
                s.Position=0;
                return ReadImage(s,w>2304?2304:0);
            }
        }
        public static BitmapSource Background(Preferences p,out bool missing) {
            missing=false;
            if(p.UseScroll)return Stock("scroll");
            if(!String.IsNullOrWhiteSpace(p.Style.Picture)){
                try{return Local(p.Style.Picture);}catch{missing=true;}
            }
            return Stock(p.Scene.Id);
        }
        public static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
        public static SolidColorBrush B(string hex){
            SolidColorBrush result;
            if(!paints.TryGetValue(hex,out result)){
                result=Ready(new SolidColorBrush(ColorOf(hex)));
                if(paints.Count<512)paints[hex]=result;
            }return result;
        }
        public static SolidColorBrush B(string hex,double opacity){
            Color c=B(hex).Color;c.A=(byte)(Math.Max(0,Math.Min(1,opacity))*c.A);return Ready(new SolidColorBrush(c));
        }
        public static LinearGradientBrush Gradient(double deg,params string[] colors){
            var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(Math.Cos(deg*Math.PI/180),Math.Sin(deg*Math.PI/180))};
            for(int i=0;i<colors.Length;i++)b.GradientStops.Add(new GradientStop(ColorOf(colors[i]),i/(colors.Length-1.0)));
            return Ready(b);
        }
        public static Pen P(string hex,double width,double op){
            var p=new Pen(B(hex,op),width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};return Ready(p);
        }
        public static FormattedText Text(string s,string family,double size,Brush brush,bool bold){
            return new FormattedText(s,Lang,FlowDirection.LeftToRight,new Typeface(new FontFamily(family),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),size,brush,1.0);
        }
        static readonly Dictionary<string,FormattedText> glyphs=new Dictionary<string,FormattedText>();
        public static void Label(DrawingContext g,string s,double x,double y,string family,double size,Brush brush,bool bold){
            var key=s+"|"+family+"|"+size.ToString(CultureInfo.InvariantCulture)+"|"+brush.ToString()+"|"+bold;
            FormattedText t;
            if(!glyphs.TryGetValue(key,out t)){
                t=Text(s,family,size,brush,bold);if(glyphs.Count<240)glyphs[key]=t;
            }
            g.DrawText(t,new Point(x-t.Width*.5,y-t.Height*.5));
        }
        public static Geometry Polygon(params Point[] pts) {
            var ge=new StreamGeometry();using(var c=ge.Open()){c.BeginFigure(pts[0],true,true);for(int i=1;i<pts.Length;i++)c.LineTo(pts[i],true,false);}return Ready(ge);
        }
        public static void Diamond(DrawingContext dc,Brush b,double x,double y,double w,double h){
            dc.DrawGeometry(b,null,Polygon(new Point(x-w,y),new Point(x,y-h),new Point(x+w,y),new Point(x,y+h)));
        }
        public static void Cover(DrawingContext g,BitmapSource src,Rect rect){
            var k=Math.Max(rect.Width/src.PixelWidth,rect.Height/src.PixelHeight);var w=src.PixelWidth*k;var h=src.PixelHeight*k;
            g.PushClip(new RectangleGeometry(rect));
            g.DrawImage(src,new Rect(rect.X+(rect.Width-w)/2,rect.Y+(rect.Height-h)/2,w,h));
            g.Pop();
        }
        public static BitmapSource Raster(int w,int h,Action<DrawingContext> draw){
            var visual=new DrawingVisual();
            using(var g=visual.RenderOpen())draw(g);
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);return Ready(bitmap);
        }
        public static BitmapSource Title(bool light){
            string key=light?"charcoal":"gold";
            BitmapSource value;
            if(!cache.TryGetValue(key,out value)){
                if(Assembly.GetExecutingAssembly().GetManifestResourceInfo(key+".png")!=null)return Stock(key);
                var mask=Ready(new ImageBrush(Stock("title")){Stretch=Stretch.Fill});
                Brush grad=light?Gradient(86,"#161F23","#292729","#0C191C"):Gradient(86,"#FFFBE9","#F7DFAB","#FFFAE4","#E0BA74");
                value=Raster(640,1280,dc=>{dc.PushOpacityMask(mask);dc.DrawRectangle(grad,null,new Rect(0,0,640,1280));dc.Pop();});
                cache[key]=value;
            }
            return value;
        }
        public static void SaveImage(BitmapSource img,string path){
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(img)); using(var f=File.Create(path))enc.Save(f);
        }
        // A small alpha-only noise field for the moving cloud layers, independent of the painting.
        static double Fade(double t){return t*t*(3-2*t);}
        static double Noise(double x,double y,double[,] field) {
            int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
            double f=Fade(x-i),g=Fade(y-j);
            return (1-g)*((1-f)*field[i&127,j&127]+f*field[(i+1)&127,j&127])+g*((1-f)*field[i&127,(j+1)&127]+f*field[(i+1)&127,(j+1)&127]);
        }
        public static BitmapSource Cloud(int theme) {
            string key="cloud"+theme;
            BitmapSource img;
            if(cache.TryGetValue(key,out img))return img;
            const int w=448,h=112; byte[] data=new byte[w*h*4];
            var rng=new Random(7513);var field=new double[128,128];
            for(int x=0;x<128;x++)for(int y=0;y<128;y++)field[x,y]=rng.NextDouble();
            Color tint=ColorOf(theme==1?"#FFFFFF":"#B6E5E0");
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                double xp=x/(double)w,yp=y/(double)h,f=0,scale=1;
                double a=4*xp,b=3*yp+.55*Math.Sin(xp*9);
                for(int k=0;k<5;k++){f+=Noise(a,b,field)*scale;a*=2.16;b*=2.03;scale*=.55;}
                double edge=Math.Max(0,1-Math.Pow(xp*2-1,2)-Math.Pow(yp*2-1,2));
                byte alpha=(byte)(255*Math.Min(1,Math.Max(0,(f-.60)))*edge*edge);
                int i=(y*w+x)*4;data[i]=tint.B;data[i+1]=tint.G;data[i+2]=tint.R;data[i+3]=alpha;
            }
            img=Ready(BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4));cache[key]=img;
            return img;
        }
    }
}
