using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JianLai {
    // Each center line follows one brush movement on a 400 x 800 calligraphy sheet.
    internal sealed class Inscription {
        sealed class Stroke {
            internal readonly Point[] Pt;internal readonly double Width,Length;
            internal readonly Geometry Complete;
            public Stroke(double width,params double[] nodes) {
                Pt=new Point[nodes.Length/2];
                for(int i=0;i<Pt.Length;i++) {
                    Pt[i]=new Point(nodes[2*i],nodes[2*i+1]);
                    if(i!=0)Length+=(Pt[i]-Pt[i-1]).Length;
                }
                Width=width;Point tip; Complete=Write(1,out tip);
            }
            public Geometry Write(double amount,out Point tip){
                var geometry=new StreamGeometry();
                double left=amount*Length;tip=Pt[0];
                using(var p=geometry.Open()){
                    p.BeginFigure(tip,false,false);
                    for(int i=1;i<Pt.Length&&left>0;i++){
                        Vector v=Pt[i]-Pt[i-1];
                        tip=Pt[i-1]+v*Math.Min(left/v.Length,1);p.LineTo(tip,true,false);left-=v.Length;
                    }
                }
                var pen=new Pen(Brushes.Black,Width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
                return Art.Ready(geometry.GetWidenedPathGeometry(pen));
            }
        }
        readonly Stroke[] strokes={
            new Stroke(65,165,34,203,66,145,144,69,236,12,301),
            new Stroke(55,172,100,237,106,255,128,204,158),
            new Stroke(46,115,212,180,168,209,166),
            new Stroke(44,129,224,122,273,140,256),
            new Stroke(50,172,258,174,219,193,194,221,218,190,267),
            new Stroke(66,242,207,219,255,176,294,92,364,74,330,255,249),
            new Stroke(57,262,164,272,228,279,179,307,79),
            new Stroke(69,315,39,351,36,365,77,341,150,341,279,337,333,275,466),
            new Stroke(67,132,399,173,390,205,410,188,435),
            new Stroke(65,114,480,225,452,272,445,204,494),
            new Stroke(51,104,522,121,566),
            new Stroke(60,251,478,271,500,218,559),
            new Stroke(73,5,661,90,626,195,572,285,548,332,578),
            new Stroke(78,190,448,180,551,177,676,198,759,169,688),
            new Stroke(58,176,590,101,686,8,760),
            new Stroke(78,211,608,289,675,356,684,402,710)
        };
        readonly BitmapSource art;readonly bool light;
        readonly Scene scene;
        readonly double duration;
        readonly string mark;
        public Inscription(Scene s){
            scene=s;light=s.Light;mark=s.Mark;
            art=Art.Title(light);
            foreach(var t in strokes)duration+=Math.Sqrt(t.Length);
        }
        static double Clamp(double t){return Math.Max(0,Math.Min(1,t));}
        public void Paint(DrawingContext g,double time,bool still){
            double progress=still?1:Clamp((time-.197)/.470);
            if(progress<=0)return;
            g.PushTransform(new TranslateTransform(178,109));
            g.PushTransform(new ScaleTransform(.742,.742));
            var sheet=new Rect(0,0,400,800);
            if(progress<1){
                var group=new GeometryGroup{FillRule=FillRule.Nonzero};
                double left=duration*progress;Point tip=new Point();
                foreach(var s in strokes){
                    double portion=Math.Sqrt(s.Length);
                    if(left<=0)break;
                    if(left>=portion){group.Children.Add(s.Complete);tip=s.Pt[s.Pt.Length-1];}
                    else group.Children.Add(s.Write(left/portion,out tip));
                    left-=portion;
                }
                g.PushClip(group);g.DrawImage(art,sheet);g.Pop();
                double blend=Clamp((progress-.91)/.09);
                if(blend>0){g.PushOpacity(blend);g.DrawImage(art,sheet);g.Pop();}
                g.PushOpacity((1-blend)*.68);
                ScenePainter.Glow(g,tip.X,tip.Y,light?32:60,light?20:47,light?"#813020":"#FFDF9B",.72);
                ScenePainter.Glow(g,tip.X,tip.Y,87,2.1,light?"#A34033":"#FFFBEC",.88);g.Pop();
            }
            else g.DrawImage(art,sheet);
            g.Pop();g.Pop();
            double stamp=still?1:Clamp((time-.672)*14);
            double ink=still?1:Clamp((time-.42)/.29);
            if(ink>0){
                string motto=scene.Motto;
                for(int i=0;i<motto.Length;i++){
                    double f=Clamp((ink-i*.083)*3.5);if(f<=0)continue;
                    g.PushOpacity(f*.92);
                    Art.Label(g,motto[i].ToString(),125,243+i*37+(1-f)*10,"KaiTi",26,Art.B(light?"#3F3732":"#F2DCAD"),false);
                    g.Pop();
                }
                g.PushOpacity(ink*.74);
                g.DrawLine(Art.P(mark,1.1,.95),new Point(125,172),new Point(125,209));
                Art.Diamond(g,Art.B(mark),125,209,3.4,5.8);
                g.Pop();
            }
            if(stamp>0){
                g.PushOpacity(stamp);
                g.PushTransform(new TranslateTransform(451,578));
                g.PushTransform(new RotateTransform(-4));
                double z=1+.66*Math.Pow(1-stamp,2);
                g.PushTransform(new ScaleTransform(z,z));
                g.DrawRoundedRectangle(Art.B("#B93729"),null,new Rect(-20,-37,40,74),4,4);
                g.DrawRoundedRectangle(null,Art.P("#FFE2B3",1.2,.9),new Rect(-16.8,-33.6,33.6,67.2),2.5,2.5);
                Art.Label(g,"问",0,-15.5,"KaiTi",29,Art.B("#FFE9C4"),true);
                Art.Label(g,"剑",0,15.5,"KaiTi",29,Art.B("#FFE9C4"),true);
                g.Pop();g.Pop();g.Pop();g.Pop();
            }
            double logo=still?1:Clamp((time-.582)*6.6);
            if(logo>0){
                g.PushOpacity(logo);
                var paint=Art.B(light?"#342E29":"#FFF2D5");
                for(int i=0;i<5;i++)Art.Label(g,"CODEX"[i].ToString(),325+(i-2)*(33+7*(1-logo)),758,"Georgia",23,paint,false);
                for(int k=-1;k<2;k+=2){
                    g.DrawLine(Art.P(mark,1.15,.8),new Point(325+k*94,758),new Point(325+k*(94+58*logo),758));
                    Art.Diamond(g,Art.B(mark),325+k*94,758,4.8,2.5);
                }
                g.Pop();
            }
        }
    }
}
