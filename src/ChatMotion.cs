using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace JianLai {
    // The still painting and the moving particles have separate retained drawing surfaces.
    // Time only advances while this surface is visible. Switching applications never builds up missed frames.
    internal sealed class ChatMotion:FrameworkElement {
        readonly DispatcherTimer clock=new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch elapsed=new Stopwatch();
        readonly Random timing;
        readonly bool sample;
        Preferences choice;
        int rate=-1,scene=-1,route;
        double next,begin=-20,span;
        internal int FrameCount{get;private set;}
        internal int Flights{get;private set;}
        internal bool Playing{get{return clock.IsEnabled;}}
        internal double Next{get{return next;}}
        internal double Seconds{get{return elapsed.Elapsed.TotalSeconds;}}
        internal ChatMotion(bool preview){
            sample=preview;timing=new Random(Guid.NewGuid().GetHashCode());
            ClipToBounds=true;IsHitTestVisible=false;Focusable=false;
            clock.Interval=TimeSpan.FromMilliseconds(33);
            clock.Tick+=Tick;
            IsVisibleChanged+=(s,e)=>Sync();
            Loaded+=(s,e)=>Sync();
            Unloaded+=(s,e)=>Suspend();
        }
        bool allowed=true;
        internal void SetActive(bool value){if(allowed!=value){allowed=value;Sync();}}
        bool VisibleScene {get{return allowed&&IsLoaded&&IsVisible&&choice!=null&&choice.SkinMode>0&&choice.Density>0;}}
        internal void Refresh(Preferences p){
            int art=p.UseScroll?-2:p.Index;
            bool reset=rate!=p.EventRate||scene!=art||choice==null||choice.SkinMode==0||choice.Density<=0;
            choice=p;rate=p.EventRate;scene=art;
            if(reset){
                begin=-20;route=-1;span=2.18;
                next=rate==0?Double.PositiveInfinity:Seconds+(sample?.72:p.UseScroll?.48:1.55);
            }
            Sync();InvalidateVisual();
        }
        internal void Suspend(){clock.Stop();elapsed.Stop();}
        void Sync(){
            if(!VisibleScene||(choice.AirLevel==0&&rate==0&&Seconds>=begin+span)){Suspend();return;}
            if(!elapsed.IsRunning)elapsed.Start();
            if(!clock.IsEnabled){clock.Interval=TimeSpan.FromMilliseconds(32);clock.Start();}
        }
        void StartSword(double now){
            route=(route+1)%4;
            begin=now;span=choice.UseScroll?3.48:route==0?2.28:route==1?2.10:route==2?2.34:2.04;
            double u=timing.NextDouble();
            double gap=rate==2?6.0+4*u:13.0+10*u;
            next=rate==0?Double.PositiveInfinity:begin+(sample?Math.Min(8,gap):gap);
            Flights++;
        }
        internal void TrySword(){
            if(choice==null||choice.SkinMode==0||choice.Density<=0)return;
            StartSword(Seconds);Sync();InvalidateVisual();
        }
        void Tick(object sender,EventArgs e){
            if(!VisibleScene){Suspend();return;}
            double now=Seconds;
            if(now>=next)StartSword(now);
            bool sword=now<begin+span;
            if(!sword&&rate==0&&choice.AirLevel==0){Suspend();InvalidateVisual();return;}
            // Idle between swords if snow is disabled. Faster updates are reserved for a moving blade.
            bool margin=choice.UseScroll&&choice.SkinMode==1;
            int ms=sword?(margin?30:21):choice.AirLevel==0?Math.Max(20,Math.Min(600,(int)((next-now)*1000))):margin?40:34;
            if(Math.Abs(clock.Interval.TotalMilliseconds-ms)>1)clock.Interval=TimeSpan.FromMilliseconds(ms);
            if(sword||choice.AirLevel>0||now<begin+span+.68)InvalidateVisual();
        }
        protected override void OnRender(DrawingContext g){
            if(choice==null||ActualWidth<10||ActualHeight<10||choice.SkinMode==0||choice.Density==0)return;
            double sec=Seconds,progress=span>0?(sec-begin)/span:2;
            if(sample){
                g.PushTransform(new ScaleTransform(ActualWidth/1280,ActualHeight/720));
                Weather.Paint(g,choice,1280,720,sec,progress,route);g.Pop();
            }else Weather.Paint(g,choice,ActualWidth,ActualHeight,sec,progress,route);
            FrameCount++;
        }
    }

    internal static class Weather {
        const double Tau=6.283185307179586;
        struct Flake {
            internal double X,Y,Radius,Fall,Near,Swing,Spin,Offset,Breeze;
            internal bool Ice;
        }
        const int Max=520;
        static readonly Flake[] field=new Flake[Max];
        const int Levels=24;
        static readonly Brush[,] points=new Brush[2,Levels+1];
        static readonly Pen[,] crystal=new Pen[2,Levels+1];
        static readonly Pen[] frost=new Pen[Levels+1];
        static readonly Geometry branches=CrystalShape();
        static Geometry CrystalShape(){
            var ice=new StreamGeometry();
            using(var pen=ice.Open()){
                for(int i=0;i<6;i++){
                    double angle=i*Tau/6;
                    var n=new Vector(Math.Cos(angle),Math.Sin(angle));var p=new Vector(n.Y,-n.X);
                    var c=new Point();
                    pen.BeginFigure(c,false,false);pen.LineTo(c+n,true,true);
                    pen.BeginFigure(c+n*.8+p*.22,false,false);pen.LineTo(c+n*.57,true,true);pen.LineTo(c+n*.8-p*.22,true,true);
                }
            }
            return Art.Ready(ice);
        }
        static Weather(){
            // Independent phases and depth-dependent terminal speed avoid a synchronized reset.
            var rng=new Random(742903);
            for(int i=0;i<Max;i++){
                double z=rng.NextDouble(),z2=z*z;
                field[i]=new Flake{
                    X=rng.NextDouble(),Y=rng.NextDouble(),Near=z,
                    Radius=.77+2.55*z2+rng.NextDouble()*.69,
                    Fall=(24+57*z2)*(1+rng.NextDouble()*.35),
                    Swing=7+14*z+13*rng.NextDouble(),
                    Offset=Tau*rng.NextDouble(),Spin=(.58+1.24*rng.NextDouble())*(i%2==0?1:-1),
                    Breeze=.65+.8*rng.NextDouble(),Ice=z>.69&&i%4==1
                };
            }
            for(int l=0;l<2;l++)for(int i=0;i<=Levels;i++){
                var dot=new RadialGradientBrush();
                dot.GradientStops.Add(new GradientStop(Colors.White,0));
                dot.GradientStops.Add(new GradientStop(Art.ColorOf(l==0?"#FAF6FFFD":"#FFFFFFFF"),.28));
                dot.GradientStops.Add(new GradientStop(Art.ColorOf(l==0?"#9DE8FDFF":"#FFF1F8FF"),l==0?.45:.33));
                dot.GradientStops.Add(new GradientStop(Art.ColorOf(l==0?"#3FB6E7F9":"#B36B869B"),l==0?.60:.50));
                if(l==1)dot.GradientStops.Add(new GradientStop(Art.ColorOf("#57475D72"),.68));
                dot.GradientStops.Add(new GradientStop(Art.ColorOf(l==0?"#00D2E7EF":"#00283B53"),1));
                dot.Opacity=i/(double)Levels;points[l,i]=Art.Ready(dot);
                crystal[l,i]=Art.P(l==0?"#F8FFFF":"#FFFFFF",.174,i/(double)Levels);
                if(l==1)frost[i]=Art.P("#3E5972",.34,.56*i/Levels);
            }
        }
        static double Wrap(double x){return x-Math.Floor(x);}
        static double Clamp(double a){return a<0?0:a>1?1:a;}
        static double Rise(double v){v=Clamp(v);return v*v*(3-2*v);}
        internal static int Amount(int level,double w,double h){
            if(level==0)return 0;
            return Math.Min(Max,(int)Math.Round((level==1?87:level==2?181:303)*Math.Max(.52,Math.Pow(w*h/1024000,.68))));
        }
        internal static void Snow(DrawingContext g,Preferences p,double w,double h,double sec,bool foreground,int bank=-1){
            bool edge=bank>=0;
            int count=Amount(p.AirLevel,w,h),l=p.Scene.Light?1:0;
            if(edge)count=Math.Min(Max/2,(int)Math.Round(count*.57));
            if(l==1)count=Math.Min(Max,(int)(count*1.20));
            if(count==0)return;
            double scale=Math.Max(.82,Math.Min(1.5,Math.Sqrt(w*h/1050000)));
            double tone=Math.Min(1,Math.Sqrt(p.Density/57.0));
            // Integral of wind with two long gusts, with a smaller tumble per individual flake.
            double breeze=-16.5*sec+24*Math.Sin(.61*sec)+13*Math.Sin(.23*sec+1.5);
            for(int i=0;i<count;i++){
                var a=field[i+(bank==1?Max/2:0)];double z=a.Near;
                if((z>.80)!=foreground)continue;
                double angle=sec*a.Spin+a.Offset;
                double fall=a.Fall*sec+Math.Sin(angle*.84)*4;
                double u=Wrap(a.X+(breeze*(.48+.83*z)*a.Breeze+Math.Sin(angle)*a.Swing+Math.Cos(.43*angle)*7)*scale/(w+28));
                double v=Wrap(a.Y+fall*scale/(h+28));
                if(edge){
                    // Keep the drift slow across the narrow borders, with each side seeded independently.
                    u=Wrap(a.X+(Math.Sin(angle)*a.Swing+Math.Cos(.43*angle)*7-3.5*sec*a.Breeze)*(bank==0?1:-1)/(w+28));
                }
                double x=u*(w+28)-14,y=v*(h+28)-14;
                double dx=(u-.485)/.447,dy=(v-.49)/.64;
                double focus=p.SkinMode==1?.18+.82*Rise((dx*dx+dy*dy-.105)/.84):.85+.15*Rise(dx*dx+dy*dy);
                // A soft top/bottom fade protects the title bar and input area without hard cutouts.
                double endFade=Rise((v-.02)/.09)*(.22+.78*Rise((1.02-v)/.16));
                if(edge){
                    focus=(1-.91*Rise((u-.22)/.73))*(bank==0?.83:1);
                    endFade=Rise((v-.096)/.105)*Rise((.902-v)/.112);
                }
                double brightness=(.53+.42*z)*(.86+.14*Math.Cos(angle*1.8));
                int opacity=(int)(.5+Levels*Clamp(focus*endFade*brightness*tone*(l==1?1.32:1.12)));
                if(opacity<1||x< -10||y< -10||x>w+10||y>h+10)continue;
                double r=a.Radius*scale*(l==1?1.44:1.11)*(edge?1.25:1);
                if(a.Ice){
                    double radius=r*1.72,flat=.64+.34*Math.Cos(angle*1.25);
                    var matrix=Matrix.Identity;matrix.Scale(radius,radius*flat);matrix.Rotate(angle*26);
                    matrix.Translate(x,y);
                    g.DrawEllipse(points[l,Math.Max(1,(int)(opacity*.76))],null,new Point(x,y),1.22*r,1.22*r);
                    g.PushTransform(new MatrixTransform(matrix));
                    if(l==1)g.DrawGeometry(null,frost[opacity],branches);
                    g.DrawGeometry(null,crystal[l,opacity],branches);
                    g.Pop();
                }else{
                    double flat=.87+.115*Math.Sin(angle*1.9);
                    g.DrawEllipse(points[l,opacity],null,new Point(x,y),r*flat,r*1.08);
                }
            }
        }
        internal static void Paint(DrawingContext g,Preferences p,double w,double h,double sec,double progress,int route){
            if(p.SkinMode==0||p.Density<=0||w<10||h<10)return;
            if(p.UseScroll){ScrollScene.Motion(g,p,w,h,sec,progress);return;}
            Snow(g,p,w,h,sec,false);
            if(progress>=0&&progress<=1&&route>=0)Flight.Chat(g,p,w,h,sec,progress,route);
            Snow(g,p,w,h,sec,true);
        }
    }

    internal static partial class Flight {
        static double Bezier(double a,double b,double c,double d,double t){
            double q=1-t;
            return a*q*q*q+3*b*q*q*t+3*c*q*t*t+d*t*t*t;
        }
        static Point3D SkyPath(double u,int route,double width,double height){
            double x,y;
            switch(route){
                case 0:
                    x=Bezier(.89,.78,.19,-.29,u);y=Bezier(.61,.065,.067,.254,u);break;
                case 1:
                    x=Bezier(-.14,.25,.72,1.29,u);y=Bezier(.31,.105,.088,.54,u);break;
                case 2:
                    x=Bezier(.076,.22,.84,1.25,u);y=Bezier(.64,.14,.15,.081,u);break;
                default:
                    x=Bezier(1.12,.71,.34,-.28,u);y=Bezier(.40,.13,.067,.36,u);break;
            }
            double z=680*(1-u)*(1-u)-254*Math.Sin(Math.PI*u)+84*u;
            return InSpace(800+(x-.5)*width,450+(y-.5)*height,z);
        }
        static void Wake(DrawingContext g,double t,int route,double w,double h,double seconds,bool light,double strength){
            const int count=29;
            var pts=new Point[count];
            double past=Math.Max(0,Math.Min(t,.315));
            if(past<.001)return;
            for(int i=0;i<count;i++){
                double q=i/(count-1.0);
                var pt=Screen(SkyPath(t-past*q,route,w,h));
                pt.Y+=Math.Sin(18*q+seconds*5)*q*q*2.6;
                pts[i]=pt;
            }
            for(int band=0;band<4;band++){
                string color=band==3?"#FFFFF3":light?(band==0?"#9C5132":band==1?"#AE4233":"#DF9C4F")
                    :(band==0?"#7BF2E4":band==1?"#7AF7DD":"#FFDA8B");
                double width=band==0?11:band==1?4:band==2?1.95:.76;
                var shape=new StreamGeometry();
                using(var line=shape.Open())for(int j=0;j<count*2;j++){
                    int i=j<count?j:count*2-1-j;
                    Vector tangent=pts[Math.Max(0,i-1)]-pts[Math.Min(count-1,i+1)];
                    if(tangent.LengthSquared>.000001)tangent.Normalize();
                    double q=i/(count-1.0);
                    double dist=width*strength*(1-q)*(j<count?-1:1);
                    Point pt=pts[i]+new Vector(tangent.Y,-tangent.X)*dist;
                    if(j==0)line.BeginFigure(pt,true,true);else line.LineTo(pt,true,false);
                }
                g.DrawGeometry(Art.B(color,band==0?.085:band==1?.23:band==2?.73:.97),null,shape);
            }
            // Particles shed at fixed points along the path, then drift down under gravity.
            int front=(int)(t*63);
            for(int k=0;k<19;k++){
                int n=front-k;if(n<0)continue;double hit=n/63.0,age=(t-hit)*3.33;
                if(age>=1)continue;
                var pt=Screen(SkyPath(hit,route,w,h));
                pt.X+=Math.Cos(n*47.91)*age*17;
                pt.Y+=Math.Sin(n*31.23)*age*18+age*age*13;
                g.DrawEllipse(Art.B(light?"#9B422A":"#FFE6A1",.79*(1-age)),null,pt,1.35-age,.94-age*.65);
            }
        }
        static Point3D ScrollPath(double t,double w,double h,int bank){
            double sway=bank==0?.112:.49;
            double x=w*((bank==0?.067:.097)+sway*Math.Sin(Math.PI*t)*(.78+.29*Math.Cos(4.97*t+bank*2))+.038*Math.Sin(t*7.3));
            double y=(.886-.804*t)*h;
            double z=340*(1-t)*(1-t)-144*Math.Sin(t*Math.PI);
            return InSpace(x,y,z);
        }
        internal static void AtMargin(DrawingContext g,Preferences p,int bank,double w,double h,double seconds,double phase){
            // The right-hand sword leaves the water first, followed by a companion behind the left roller.
            double u=(phase-(bank==1?0:.25))/.75;
            if(u<=0||u>=1)return;
            double t=.57*u+.43*ScenePainter.Ease(u);
            double power=(bank==0?.60:.95)*Math.Min(1,Math.Sqrt(p.Density/60.0))*
                         ScenePainter.Ease(u/.16)*ScenePainter.Ease((1-u)/.21);
            if(power<.003)return;
            var point=ScrollPath(t,w,h,bank);
            var v=ScrollPath(t+.001,w,h,bank)-ScrollPath(t-.001,w,h,bank);v.Normalize();
            double scale=Math.Max(.20,Math.Min(.61,Math.Min(h/1450,w/267)))*(bank==1?1:.79);
            string fire=bank==1?"#FFE19B":"#92EDFF";
            g.PushOpacity(power);
            double reach=Math.Min(.30,t);
            for(int n=0;n<3;n++){
                int sign=n==0?0:n==1?1:-1;
                Func<double,Point> wake=f=>{
                    Point q=Screen(ScrollPath(t-reach*(1-f),w,h,bank));
                    q.X+=Math.Sin((1-f)*7-seconds*4.75+bank)*w*.057*(1-f)+sign*w*.058*(1-f)*Math.Sin(f*5.6+seconds*2.2);
                    return q;
                };
                if(n==0)ScrollScene.Whorl(g,0,1,wake,fire,13*scale,.26);
                ScrollScene.Whorl(g,0,1,wake,n==2?"#E2FFFF":fire,n==0?1.68:.68,n==0?.91:.65);
            }
            for(int i=0;i<21;i++){
                double age=(i+ScenePainter.Frac(t*75))/21;
                var a=Screen(ScrollPath(t-age*reach,w,h,bank));
                a.X+=Math.Sin(8.18*Math.Floor(t*75-i)+seconds*2)*w*.145*age;
                a.Y+=9*age*age;
                double r=1.55-1.09*age;
                g.DrawEllipse(Art.B(i%3==0?"#FCFFFD":fire,.88*(1-age)),null,a,r,r*1.28);
            }
            var tip=Screen(point+v*(137*scale));
            var basePt=Screen(point);
            ScenePainter.Glow(g,basePt.X,basePt.Y,24*scale,84*scale,fire,.49);
            ScenePainter.Glow(g,tip.X,tip.Y,15,53,fire,.50);
            ScenePainter.Glow(g,tip.X,tip.Y,1.4,43,"#F7FFFF",.94);
            Blade(g,point,v,t,bank,scale,seconds,p.Scene);
            double sparkle=ScenePainter.Unit(1-Math.Abs(t-.32)*7.5);
            if(sparkle>0){
                ScenePainter.Glow(g,tip.X,h*.55,w*.72,5,fire,sparkle*.90);
                ScenePainter.Glow(g,tip.X,h*.55,22,24,"#D2FCFF",sparkle*.70);
            }
            g.Pop();
        }
        internal static void Chat(DrawingContext g,Preferences p,double w,double h,double seconds,double t,int route){
            double scale=Math.Max(.5,Math.Min(1.44,Math.Min(w/1250,h/740)));
            double width=w/scale,height=h/scale;
            double alpha=ScenePainter.Ease(t/.105)*ScenePainter.Ease((1-t)/.18)*Math.Min(1,Math.Sqrt(p.Density/52.0));
            if(alpha<=.001)return;
            g.PushTransform(new MatrixTransform(scale,0,0,scale,w*.5-800*scale,h*.5-450*scale));
            var o=SkyPath(t,route,width,height);
            var f=SkyPath(t+.001,route,width,height)-SkyPath(t-.001,route,width,height);f.Normalize();
            double size=(route%2==0?.87:.81)*(.65+.35*ScenePainter.Ease(t*4));
            double factor=F/(F+o.Z)*size;
            g.PushOpacity(alpha*.94);
            Wake(g,t,route,width,height,seconds,p.Scene.Light,factor);
            Blade(g,o,f,t,route,size,seconds,p.Scene);
            var tip=Screen(o+f*(137*size));
            if(p.Scene.Light){
                ScenePainter.Glow(g,tip.X,tip.Y,22*factor,11*factor,"#EBAC61",.64);
                ScenePainter.Glow(g,tip.X,tip.Y,33*factor,2.7*factor,"#FFFCE6",.97);
            }
            double glint=Math.Max(0,1-8*Math.Abs(t-.48));
            if(glint>0)ScenePainter.Glow(g,tip.X,tip.Y,1.75,23*glint,"#FFFFE9",glint);
            g.Pop();g.Pop();
        }
    }
}
