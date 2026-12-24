using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace JianLai {
    internal static partial class ScrollScene {
        [ThreadStatic] static ScrollActors players;
        static readonly Rect artboard=new Rect(0,0,1920,1080);
        static readonly Brush cloudsky=Art.Gradient(90,"#B9CAE2","#E8FCFF","#C4F3FF","#FFFBEB");
        static readonly Brush dawn=Art.Gradient(90,"#0F303A","#215869","#66979A","#133D4E","#0A2634","#06202D");
        static readonly Brush jacket=Art.Gradient(0,"#9D00131F","#2B17363E","#34EEEDD5","#00FFFFFF","#89132D39","#CE02131C");
        static readonly Brush castLeft=Art.Gradient(0,"#C7010D16","#4F031721","#00001421");
        static readonly Brush castRight=Art.Gradient(0,"#00001421","#4F031721","#C7010D16");
        static readonly Brush softX=Art.Gradient(0,"#00FFFFFF","#4DFFFFFF","#EEFFFFFF","#FFFFFFFF","#FFFFFFFF","#FFFFFFFF");
        static readonly Brush softY=Art.Gradient(90,"#FFFFFFFF","#FFFFFFFF","#FFFFFFFF","#FFFFFFFF","#FFFFFFFF","#A5FFFFFF","#00FFFFFF");
        static readonly Geometry leftRock=Crevice(true),rightRock=Crevice(false);
        static Geometry Crevice(bool left){
            double x=left?-36:1960;
            return Art.Polygon(new Point(x,-50),new Point(955,-50),new Point(959,119),
                new Point(953,153),new Point(963,185),new Point(973,223),
                new Point(961,258),new Point(950,294),new Point(960,314),
                new Point(969,352),new Point(967,395),new Point(957,435),
                new Point(954,479),new Point(961,558),new Point(961,605),new Point(x,605));
        }
        static ScrollActors Cast(BitmapSource image){
            if(players==null)players=new ScrollActors(image);
            return players;
        }
        static double Beat(double phase,double rise,double top,double a,double b){
            return ScenePainter.Ease((phase-rise)/(top-rise))*ScenePainter.Ease((b-phase)/(b-a));
        }
        static void Mountains(DrawingContext g,ScrollActors art,double sec,double phase,double air,double width){
            double split=Beat(phase,.234,.462,.563,1.0);
            if(split<.003)return;
            double force=Beat(phase,.215,.292,.374,.63);
            double retreat=Math.Min(1,(1784-width)/50);
            double open=(1.73*split+.090*air*(1+Math.Cos(sec*1.25)))*Math.Max(.34,retreat);
            double quake=force*Math.Cos(phase*84)*1.36;
            g.PushClip(new RectangleGeometry(new Rect(0,70,1920,504)));
            g.PushOpacity(ScenePainter.Ease(split*2));g.DrawRectangle(cloudsky,null,new Rect(0,70,1920,504));g.Pop();
            for(int side=0;side<2;side++){
                double dir=side==0?-1:1;
                var m=Matrix.Identity;
                m.RotateAt(dir*open,960,573);
                m.Translate(dir*(.19+split*2.94)+quake,.41*quake*dir);
                g.PushTransform(new MatrixTransform(m));
                g.PushClip(side==0?leftRock:rightRock);
                g.DrawImage(art.Plate,artboard);
                g.Pop();g.Pop();
            }
            if(split>.003){
                ScenePainter.Glow(g,960,263,64*split,461,"#9BECFF",.71*split);
                ScenePainter.Glow(g,960,301,26*split,413,"#FFFEED",.91*split);
                for(int i=0;i<47;i++){
                    double u=ScenePainter.Frac(phase*1.33+.692*i),dir=i%2==0?1:-1;
                    double x=962+dir*(16+159*u)*(.31+.69*ScenePainter.Frac(i*.233));
                    double y=455-309*ScenePainter.Frac(i*.791)-153*u+151*u*u;
                    double a=split*Math.Sin(Math.PI*u);
                    if(a<.04)continue;
                    if(i%3==0)g.DrawLine(line[Bucket(a)],new Point(x,y),new Point(x+dir*(2+3*u),y+2*u));
                    else Art.Diamond(g,gold[Bucket(a)],x,y,1+1.4*u,1.4+1.65*u);
                }
            }
            g.Pop();
        }
        static void Reflection(DrawingContext g,DrawingGroup actor,double sec,double phase,double air){
            double wave=Beat(phase,.23,.39,.56,.89);
            g.PushOpacity(.65);
            for(int i=0;i<11;i++){
                double y=590+i*5.5;
                double dx=(air*.86+1.08*wave)*(Math.Sin(i*1.8+sec*4.8)+.42*Math.Cos(sec*6.4-i*2.05))*(.3+.11*i);
                g.PushClip(new RectangleGeometry(new Rect(900,y,130,5.93)));
                g.PushTransform(new MatrixTransform(1,0,0,-.765,dx,590*1.765+.57*Math.Cos(i+sec*3)*air));
                g.DrawDrawing(actor);g.Pop();g.Pop();
            }
            g.Pop();
        }
        static Point StreamPath(double u,int side,double time){
            double x=side==0?50+768*u:1201+703*u;
            double y=side==0?692+41*Math.Sin(5.72*u+.34)-83*ScenePainter.Ease((u-.48)*17)+172*ScenePainter.Ease((u-.84)*9)
                :610+180*u-59*Math.Sin(6.89*u+.41)+15*Math.Sin(19*u);
            y+=5*Math.Cos(u*17+time*2+side);
            return new Point(x,y);
        }
        static void Current(DrawingContext g,double sec,double phase,double air,bool gentle){
            double burst=Beat(phase,.23,.375,.58,.94);
            double strength=Math.Min(1,air+.64*burst);
            if(strength<.001)return;
            // Long gravity waves and shorter capillary ripples travel at different velocities.
            int count=gentle?23:48;
            for(int i=0;i<count;i++){
                double u=ScenePainter.Frac(.88314*i+sec*(.136+.026*(i%3)));
                double x=120+1680*ScenePainter.Frac(.619*i+.27)+28*Math.Cos(sec*1.44+i);
                double y=591+96*u*u+3.18*Math.Cos(x*.043+sec*2.3);
                double r=(8+32*u)*(.88+.12*Math.Cos(sec*2.91+i));
                double op=(.55+.39*Math.Cos(i+4.36*sec))*Math.Sin(u*Math.PI)*strength;
                g.DrawLine((i%3==0?ripple:line)[Bucket(op)],new Point(x-r,y),new Point(x+r,y+.69*Math.Sin(4*sec+i)));
            }
            for(int side=0;side<2;side++){
                int index=side;
                Func<double,Point> curve=u=>StreamPath(u,index,sec);
                double u0=ScenePainter.Frac(.218*sec+.41*side)*1.5;
                double a=Math.Max(0,u0-.48),b=Math.Min(1,u0);
                Whorl(g,a,b,curve,"#E0B157",4,.19*strength);
                Whorl(g,a,b,curve,"#FFDD90",1.09,.87*strength);
                if(b<1){
                    Point q=curve(b);double intensity=Math.Sin(Math.PI*b);
                    ScenePainter.Glow(g,q.X,q.Y,29,16,"#FFD57C",intensity*.68*strength);
                    ScenePainter.Glow(g,q.X,q.Y,9,2.65,"#FFFFED",intensity*.91*strength);
                }
            }
            for(int k=0;k<4;k++){
                double a=ScenePainter.Frac(.39*sec+.25*k);
                double x=963+3.4*Math.Cos(k+sec*1.76);
                g.DrawEllipse(null,(k%2==0?line:ripple)[Bucket(.59*strength*Math.Sin(a*Math.PI))],
                    new Point(x,591+a*12),13+a*317,1+a*12);
            }
            if(burst>0){
                double t=ScenePainter.Unit((phase-.239)/.537);
                for(int i=0;i<(gentle?27:59);i++){
                    double u=ScenePainter.Unit((t-.12*ScenePainter.Frac(i*.767))*1.63);
                    double x=961+(i%2==0?1:-1)*(22+u*(33+240*ScenePainter.Frac(i*.2383)));
                    double y=592-4*u*(1-u)*(17+79*ScenePainter.Frac(i*.6835));
                    double f=burst*Math.Sin(u*Math.PI);
                    g.DrawEllipse((i%3==0?gold:blue)[Bucket(f)],null,new Point(x,y),.7+1.37*f,.85+2.15*f);
                }
            }
        }
        static void ArcStrike(DrawingContext g,double phase,double amp){
            double attack=Beat(phase,.164,.226,.344,.484);
            if(attack<.001)return;
            double head=ScenePainter.Ease((phase-.16)/.207),tail=ScenePainter.Ease((phase-.251)/.236);
            for(int k=0;k<3;k++){
                int j=k;
                Func<double,Point> curve=t=>{
                    double phi=.28-(2.92+j*.124)*t;
                    double r=61+118*t-41*t*t+j*10;
                    return new Point(952+Math.Cos(phi)*r,528+Math.Sin(phi)*r*.83);
                };
                Whorl(g,tail,head,curve,j==1?"#FFC854":"#6CC6F6",9.2,attack*amp*.23);
                Whorl(g,tail,head,curve,j==1?"#FFE294":"#EAFFFF",j==0?2.18:.98,attack*amp);
                var a=curve(head);
                ScenePainter.Glow(g,a.X,a.Y,29,27,"#C8F8FF",attack*amp*.66);
            }
        }
        // Preserve the original right-side title on cropped displays. Feather the sky where
        // the title meets the camera view so the roller, mountains and letters keep their proportions.
        static void Seal(DrawingContext g,BitmapSource image,double right,double top,double zoom){
            double x=right-1851;
            if(Math.Abs(x)<4)return;
            g.PushTransform(new TranslateTransform(x,top-108));
            var zone=new Rect(1510,107,344,335);
            g.PushClip(new RectangleGeometry(zone));g.PushOpacityMask(softX);g.PushOpacityMask(softY);
            g.DrawRectangle(Region(image,1510,107,344,335),null,zone);
            g.Pop();g.Pop();g.Pop();g.Pop();
        }
        static ImageBrush Region(BitmapSource image,double x,double y,double w,double h){
            return Art.Ready(new ImageBrush(image){
                ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                Viewbox=new Rect(x/1920,y/1080,w/1920,h/1080),
                Stretch=Stretch.Fill,TileMode=TileMode.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top});
        }
        static void World(DrawingContext g,Preferences p,BitmapSource image,Rect target,double sec,double phase,bool intro,bool still,bool cropped){
            if(target.Width<1||target.Height<1)return;
            var artist=Cast(image);
            bool quiet=!intro&&p.SkinMode==1;
            double air=still?0:intro?1:p.MistLevel==0?0:p.MistLevel==1?.54:p.MistLevel==2?.82:1;
            double surge=Beat(phase,.21,.32,.38,.79);
            double zoom=intro&&!still?.06*(1-ScenePainter.Ease(sec/2.07))+.012*surge:0;
            double height=853/(1+zoom);
            double width=Math.Min(1762/(1+zoom),target.Width/target.Height*height);
            double pan=intro&&!still?Math.Sin(sec*1.68)*2*(1-ScenePainter.Ease(sec/3.6)):0;
            double x=960-width*.5+pan,y=539-height*.5+zoom*185;
            double sx=target.Width/width,sy=target.Height/height;
            g.PushClip(new RectangleGeometry(target));
            g.PushTransform(new MatrixTransform(sx,0,0,sy,target.X-x*sx,target.Y-y*sy));
            g.DrawImage(artist.Plate,artboard);
            if(!still){
                Mountains(g,artist,sec,phase,air,width);
                artist.Deep(g,sec,phase,air);
                if(air>.001){
                    g.PushTransform(new ScaleTransform(1.2,1.2));
                    Clouds(g,sec,air*(quiet?.77:1));
                    Water(g,p,1600,900,sec,phase);
                    g.Pop();
                }
            }
            var warrior=artist.Warrior(sec,phase,air);
            Reflection(g,warrior,sec,phase,air);
            if(!still){
                Current(g,sec,phase,air,quiet);
                g.PushTransform(new ScaleTransform(1.2,1.2));DividePeak(g,phase,sec,1);g.Pop();
                ArcStrike(g,phase,1);
            }
            g.DrawDrawing(warrior);
            if(cropped)Seal(g,image,x+width,y,zoom);
            g.Pop();g.Pop();
        }
        static readonly Brush endsFade=Art.Ready(new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.White,.057),
            new GradientStop(Colors.White,.919),new GradientStop(Colors.Transparent,1)
        },new Point(0,0),new Point(0,1)));
        static void CenterArt(DrawingContext g,Preferences p,BitmapSource image,double w,double h,double sec,double phase,bool still){
            if(p.CenterTint<=0||p.Density<=0)return;
            double opacity=.01*Math.Min(p.Density,Math.Min(12,p.CenterTint));
            double b=Math.Min(h*.053,w*.051);
            Rect frame=new Rect(b,.099*h,w-b*2,.797*h);
            g.PushOpacity(opacity);g.PushOpacityMask(endsFade);g.PushOpacityMask(paperFade);
            World(g,p,image,frame,sec,phase,false,still,true);
            g.Pop();g.Pop();g.Pop();
        }
        internal static void Print(DrawingContext g,Preferences p,BitmapSource image,double w,double h){
            if(p.SkinMode==1){
                if(p.CenterStill)CenterArt(g,p,image,w,h,0,-1,true);
                Edges(g,image,w,h,Math.Min(.85,p.Density*.01));
            }
        }
        internal static void Motion(DrawingContext g,Preferences p,double w,double h,double sec,double phase){
            var image=Art.Stock("scroll");
            bool still=p.AirLevel==0&&!(phase>=0&&phase<1);
            if(p.SkinMode==1){
                if(!p.CenterStill)CenterArt(g,p,image,w,h,sec,phase,still);
                EdgeMotion(g,p,w,h,sec,phase);
            }else{
                g.PushOpacity(Math.Min(.85,p.Density*.01));
                World(g,p,image,new Rect(0,0,w,h),sec,phase,false,still,true);
                g.Pop();
                if(p.AirLevel>0){
                    Weather.Snow(g,p,w,h,sec,false);Weather.Snow(g,p,w,h,sec,true);
                }
            }
        }
        static void Haze(DrawingContext g,BitmapSource image,double w,double h,double t,double sec){
            Rect all=new Rect(0,0,w,h);g.DrawRectangle(dawn,null,all);
            g.PushOpacity(.12+.14*t);g.DrawRectangle(Region(image,315,118,1290,848),null,all);g.Pop();
            ScenePainter.Glow(g,w*.49,h*.46,w*.59,h*.63,"#3F959F",.69);
            var cloud=Art.Cloud(0);
            for(int i=0;i<6;i++){
                double y=.18+.104*i;
                double x=(i%2==0?.017:.47)+.103*Math.Cos(sec*.81+i*.58);
                g.PushOpacity(.52+.18*Math.Sin(i+sec));
                g.DrawImage(cloud,new Rect((x-.09)*w,h*y,w*.69,h*.181));g.Pop();
            }
            double k=Math.Min(1.8,h/875);
            for(int i=0;i<161;i++){
                double x=w*ScenePainter.Frac(.83538*i+sec*.006*Math.Sin(i));
                double y=h*ScenePainter.Frac(i*.28346-sec*(.046+.0061*(i%6)));
                double a=.5+.48*Math.Sin(sec*3.25+2.73*i);
                g.DrawEllipse((i%4==0?gold:blue)[Bucket(a)],null,new Point(x,y),k*(.43+a),k*(.57+a));
            }
        }
        static void Rod(DrawingContext g,BitmapSource image,double x,double b,double h,bool right,double travel){
            double width=b+1.35;
            Rect box=new Rect(x,-1,width,h+2);
            double shadow=.42-.285*travel;
            g.PushOpacity(.64-.19*travel);
            g.DrawRectangle(right?castRight:castLeft,null,new Rect(right?x-b*shadow:x+b-1,0,b*shadow+1,h));g.Pop();
            // Cylindrical shading and a moving specular highlight show the unwinding paper.
            g.DrawRectangle(Region(image,right?1859:1,111,60,851),null,box);
            g.DrawRectangle(jacket,null,box);
            double spin=travel*Math.PI*7;
            double sheen=.52+(right?1:-1)*.34*Math.Sin(spin);
            ScenePainter.Glow(g,x+width*sheen,h*.45,width*.24,h*1.16,"#FFEAB2",.22+.12*Math.Cos(spin));
            var goldRule=Art.P("#DFC98C",Math.Max(.82,width/57),.71);
            g.DrawLine(goldRule,new Point(right?x:x+b,0),new Point(right?x:x+b,h));
            g.DrawLine(line[8],new Point(x+.16*b,0),new Point(x+.16*b,h));
        }
        internal static void Unroll(DrawingContext g,Preferences p,BitmapSource image,double w,double h,double progress,bool still){
            if(w<1||h<1)return;
            double sec=progress*4.8;
            double t=still?1:ScenePainter.Ease((progress-.018)/.391);
            double b=Math.Max(3,Math.Min(h*.062,w*.057));
            double half=(w*.5-b)*t;
            var bounds=new Rect(0,0,w,h);
            g.PushClip(new RectangleGeometry(bounds));
            if(t<1)Haze(g,image,w,h,t,sec);
            if(half>.02){
                var opened=new Rect(w*.5-half-1,0,2*half+2,h);
                g.PushClip(new RectangleGeometry(opened));
                var painting=new Rect(b-2,0,w-2*b+4,h);
                World(g,p,image,painting,sec,still?-1:(sec-.92)/3.62,true,still,true);
                g.Pop();
            }
            Rod(g,image,w*.5-half-b-.4,b,h,false,t);
            Rod(g,image,w*.5+half-.56,b,h,true,t);
            if(!still&&progress>.946)g.DrawRectangle(Art.B("#0C2023",.84*ScenePainter.Ease((progress-.946)/.054)),null,bounds);
            g.Pop();
        }
    }
}
