using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JianLai {
    internal sealed partial class ScenePainter {
        public const int W=1600,H=900;
        static readonly Rect Full=new Rect(0,0,W,H);
        static readonly Dictionary<string,RadialGradientBrush> lights=new Dictionary<string,RadialGradientBrush>();
        readonly Inscription title;
        readonly BitmapSource image,cloud;
        readonly bool custom,light;
        public readonly Scene Scene;
        public readonly int Index;
        readonly string stroke,veil;
        readonly Preferences scroll;
        readonly Brush shade,overTitle;
        public static double Unit(double a){return Math.Max(0,Math.Min(1,a));}
        public static double Ease(double a){a=Unit(a);return a*a*(3-2*a);}
        public static double Frac(double a){return a-Math.Floor(a);}
        public ScenePainter(Preferences prefs,BitmapSource background,bool isCustom){
            Scene=prefs.Scene;Index=prefs.Index;light=Scene.Light;image=background;custom=isCustom;
            if(prefs.UseScroll){scroll=prefs.Clone();scroll.SkinMode=2;scroll.Density=85;return;}
            title=new Inscription(Scene);
            stroke=Scene.Mark;veil=light?"#F2ECE3":"#06181D";
            shade=Art.Gradient(90,light?"#00FFF4E0":"#0001090E",light?"#CCFAF2E8":"#C9020B10");
            overTitle=Art.Gradient(0,light?"#F5F7F1E7":"#EC031416",light?"#CFF6F0E6":"#BB021519",light?"#00FDF6EE":"#000B1820");
            cloud=Art.Cloud(Index);
            SetupAir();
        }
        public static ScenePainter From(Preferences p){
            bool missing;var b=Art.Background(p,out missing);
            return new ScenePainter(p,b,!missing&&!String.IsNullOrEmpty(p.Style.Picture));
        }
        public static void Glow(DrawingContext g,double x,double y,double rx,double ry,string col,double op){
            if(op<=.001||rx<=0||ry<=0)return;
            RadialGradientBrush brush;
            if(!lights.TryGetValue(col,out brush)){
                var c=Art.ColorOf(col);var b=new RadialGradientBrush();
                b.GradientStops.Add(new GradientStop(c,0));
                c.A=90;b.GradientStops.Add(new GradientStop(c,.34));c.A=0;b.GradientStops.Add(new GradientStop(c,1));
                brush=Art.Ready(b);lights[col]=brush;
            }
            g.PushOpacity(Unit(op));g.DrawEllipse(brush,null,new Point(x,y),rx,ry);g.Pop();
        }
        static StreamGeometry Bloom(double x,double y,double radius,double ratio,double t){
            var shape=new StreamGeometry();
            using(var p=shape.Open()){
                for(int j=0;j<420;j++){
                    double a=j*Math.PI/210;
                    double r=radius*(1+.076*Math.Sin(7*a+t*3)+.026*Math.Cos(21*a-t*5)+.018*Math.Cos(41*a)+.006*Math.Sin(109*a+4*t)+.009*Math.Sin(69*a));
                    var v=new Point(x+Math.Cos(a)*r,y+Math.Sin(a)*ratio*r);
                    if(j==0)p.BeginFigure(v,true,true);else p.LineTo(v,true,true);
                }
            }
            return shape;
        }
        void Reveal(DrawingContext g,double t){
            if(t>=.34){Art.Cover(g,image,Full);return;}
            g.DrawRectangle(Art.B(veil),null,Full);
            double fade=Ease(t/.33),r=55+1550*Math.Pow(t/.34,1.37);
            g.PushOpacity(.10+.90*fade);Art.Cover(g,image,Full);g.Pop();
            double x=custom?1010:Index==1?957:1058,y=custom?340:218;
            for(int k=3;k>=0;k--){
                g.PushClip(Bloom(x,y,r*(1+k*.105),.80+.05*k,t));
                g.PushOpacity(k==0?.99:.29);Art.Cover(g,image,Full);g.Pop();g.Pop();
            }
        }
        void Frame(DrawingContext g,double t,bool still){
            double a=still?1:Ease((t-.18)/.26);if(a<=0)return;
            g.PushOpacity(a);
            var accent=Art.P(stroke,1.35,.75);
            foreach(int x in new int[]{1,-1})foreach(int y in new int[]{1,-1}){
                double l=x>0?30:1570,b=y>0?30:870;
                g.DrawLine(accent,new Point(l,b),new Point(l+x*55*a,b));
                g.DrawLine(accent,new Point(l,b),new Point(l,b+y*55*a));
                g.DrawLine(accent,new Point(l+7*x,b+7*y),new Point(l+25*x,b+7*y));
                g.DrawLine(accent,new Point(l+7*x,b+7*y),new Point(l+7*x,b+25*y));
                Art.Diamond(g,Art.B(stroke,.87),l+7*x,b+7*y,3.8,3.8);
            }
            g.DrawRectangle(shade,null,new Rect(0,788,W,112));
            g.Pop();
            double words=still?1:Ease((t-.53)/.19);
            var ink=light?"#382B28":"#FFEDCD";
            if(words>0){
                g.PushOpacity(words);
                int count=Scene.Name.Length;
                for(int i=0;i<count;i++)Art.Label(g,Scene.Name[i].ToString(),1434-(count-i-1)*28,829,"KaiTi",24,Art.B(ink),false);
                Art.Diamond(g,Art.B(stroke),1460,829,3.4,3.4);
                for(int i=0;i<2;i++)Art.Label(g,Scene.Season[i].ToString(),1488+28*i,829,"KaiTi",24,Art.B(ink),false);
                g.Pop();
            }
            if(!still){
                double e=Ease(t/.135),f=Ease((t-.055)/.92);
                g.PushOpacity(e*.88);g.DrawLine(Art.P(stroke,1.05,.38),new Point(81,862),new Point(1519,862));
                var tip=81+1438*f;
                g.DrawLine(Art.P(stroke,1.65,.89),new Point(81,862),new Point(tip,862));
                Art.Diamond(g,Art.B(stroke),tip,862,11,3.9);
                if(!light)Glow(g,tip,862,48,6,"#FDE4AF",.96);
                g.Pop();
            }
        }
        internal void DrawViewport(DrawingContext g,double w,double h,double phase,bool still){
            if(scroll!=null){ScrollScene.Unroll(g,scroll,image,w,h,still?.842:Unit(phase),still);return;}
            g.PushTransform(new ScaleTransform(w/W,h/H));Draw(g,phase,still);g.Pop();
        }
        internal void Draw(DrawingContext g,double t,bool still){
            t=still?.842:Unit(t); double seconds=4.8*t;
            if(scroll!=null){ScrollScene.Unroll(g,scroll,image,W,H,t,still);return;}
            g.PushClip(new RectangleGeometry(Full));
            Reveal(g,t);
            double amt=Ease(t/.22);
            if(amt>0){
                g.PushOpacity(amt);
                if(!custom)Atmosphere(g,seconds);
                else g.DrawRectangle(overTitle,null,new Rect(0,0,880,900));
                Air(g,seconds,false);
                g.Pop();
            }
            if(!still)Flight.Draw(g,t,seconds,Scene);
            title.Paint(g,t,still);
            if(amt>0){g.PushOpacity(amt); Air(g,seconds,true);g.Pop();}
            Frame(g,t,still);
            if(!still&&t>.955)g.DrawRectangle(Art.B(veil,.80*Ease((t-.955)/.045)),null,Full);
            g.Pop();
        }
        internal BitmapSource Still(int width,double phase,bool preview){
            int height=(int)Math.Round(width*9/16.0);
            return Art.Raster(width,height,g=>{g.PushTransform(new ScaleTransform(width/(double)W,height/(double)H));Draw(g,phase,preview);g.Pop();});
        }
    }
}
