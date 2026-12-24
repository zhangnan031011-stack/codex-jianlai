using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JianLai {
    // Keep the supplied 1920 x 1080 painting intact. Only geometry, opacity and the light pass vary.
    internal static partial class ScrollScene {
        static readonly Brush[] gold=new Brush[25],blue=new Brush[25];
        static readonly Pen[] line=new Pen[25],ripple=new Pen[25];
        static ScrollScene(){
            for(int i=0;i<25;i++){
                gold[i]=Art.B("#FFE1A1",i/24.0);blue[i]=Art.B("#A2ECFE",i/24.0);
                line[i]=Art.P("#C2F9FF",.91,i/24.0);ripple[i]=Art.P("#FFDF90",1.14,i/24.0);
            }
        }
        static int Bucket(double amt){return Math.Max(0,Math.Min(24,(int)Math.Round(amt*24)));}
        internal static void Water(DrawingContext g,Preferences p,double w,double h,double sec,double phase){
            double scale=w/1600;
            double strength=Math.Min(1,Math.Sqrt(p.Density/65.0));
            double pulse=phase>=0&&phase<.33?Math.Sin(Math.PI*phase/.33):0;
            g.PushTransform(new ScaleTransform(scale,scale));
            // Short broken specular streaks hug the horizon. They do not move the source pixels.
            for(int j=0;j<40;j++){
                double u=ScenePainter.Frac(.61803398875*j+.055);
                double cx=84+1432*u+16*Math.Sin(.84*sec+j*2.127);
                double y=493+39*Math.Pow(ScenePainter.Frac(j*.397),2)+1.65*Math.Sin(j*1.735+1.8*sec);
                double v=.5+.5*Math.Cos(sec*(1.04+.027*j)+j*5.65);
                double r=(2+v*27)*(1-.62*Math.Abs(.5-u));
                double fade=p.SkinMode==1?.33+1.26*Math.Abs(.5-u):.84;
                int a=Bucket(Math.Pow(v,2)*strength*fade*.85);
                if(a>0)g.DrawLine(j%4==0?ripple[a]:line[a],new Point(cx-r,y),new Point(cx+r,y+.22*Math.Sin(sec+j)));
            }
            for(int i=0;i<3;i++){
                double u=ScenePainter.Frac(sec*.282+i*.3333);
                double a=Math.Sin(u*Math.PI)*strength*(.29+pulse*.37);
                int b=Bucket(a);
                g.DrawEllipse(null,i==0?ripple[b]:line[b],new Point(801,496+5.7*u),19+u*149,.94+u*7);
            }
            // Gold dust over the deep water follows the long curves in the image.
            for(int k=0;k<52;k++){
                double t=ScenePainter.Frac(sec*(.043+.003*(k%10))+k*.32727);
                double x=80+1440*ScenePainter.Frac(k*.8431)+11*Math.Sin(k*.32+sec*.65);
                double y=779-242*t+11*Math.Cos(k*3.31+sec*.49);
                double shine=(.58+.42*Math.Sin(k*1.91+sec*2.3))*Math.Sin(Math.PI*t);
                if(p.SkinMode==1&&Math.Abs(x-800)<442)shine*=.5;
                int b=Bucket(shine*.98*strength);
                double r=.6+1.16*shine;
                if(b>0)g.DrawEllipse(k%3!=0?gold[b]:blue[b],null,new Point(x,y),r,r*.96);
            }
            if(pulse>.002){
                ScenePainter.Glow(g,801,492,116,4.5,"#FFE6A3",.67*pulse*strength);
                ScenePainter.Glow(g,801,474,31,31,"#D6FAFF",.50*pulse*strength);
            }
            g.Pop();
        }
        // The faint central wash has a separate alpha cap. Clip the bright effects to the side strips.
        static readonly Brush paperFade=Art.Ready(new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.Transparent,.026),
            new GradientStop(Colors.White,.107),new GradientStop(Colors.White,.893),
            new GradientStop(Colors.Transparent,.974),new GradientStop(Colors.Transparent,1)
        },new Point(0,0),new Point(1,0)));
        internal static double MarginWidth(double w,double h){
            return Math.Floor(Math.Min(208,Math.Min(w*.14,h*.248)));
        }
        static readonly Brush leftFade=FadeSide(false),rightFade=FadeSide(true);
        static Brush FadeSide(bool right){
            var gradient=new LinearGradientBrush{StartPoint=new Point(right?1:0,0),EndPoint=new Point(right?0:1,0)};
            double[] positions={0,.14,.29,.5,.72,.88,1},alpha={.56,.44,.31,.163,.054,.009,0};
            for(int i=0;i<positions.Length;i++)gradient.GradientStops.Add(new GradientStop(
                Color.FromArgb((byte)(255*alpha[i]),255,255,255),positions[i]));
            return Art.Ready(gradient);
        }
        static readonly Brush titleFall=Art.Ready(new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.Transparent,.31),
            new GradientStop(Colors.White,.39),new GradientStop(Colors.White,1)
        },new Point(0,0),new Point(0,1)));
        static readonly Brush topFade=Art.Ready(new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.Transparent,.072),
            new GradientStop(Colors.White,.152),new GradientStop(Colors.White,.80),
            new GradientStop(Colors.Transparent,.927),new GradientStop(Colors.Transparent,1)
        },new Point(0,0),new Point(0,1)));
        internal static void Edges(DrawingContext g,BitmapSource image,double w,double h,double strength){
            double strip=MarginWidth(w,h);
            if(strip<=1)return;
            double fraction=strip/(h*16.0/9);
            for(int i=0;i<2;i++){
                var zone=new Rect(i==0?0:w-strip,0,strip,h);
                var texture=Art.Ready(new ImageBrush(image){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                    Viewbox=new Rect(i==0?0:1-fraction,0,fraction,1),Stretch=Stretch.Fill,
                    TileMode=TileMode.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Center});
                g.PushClip(new RectangleGeometry(zone));
                g.PushOpacity(strength);g.PushOpacityMask(topFade);g.PushOpacityMask(i==0?leftFade:rightFade);
                if(i==0)g.DrawRectangle(texture,null,zone);
                else{
                    // Fade the duplicate title, keeping the original fabric of the right-hand rod.
                    double rod=h*61.0/1080;
                    var trim=new Rect(w-rod,0,rod,h);
                    g.PushOpacityMask(titleFall);g.DrawRectangle(texture,null,zone);g.Pop();
                    g.PushClip(new RectangleGeometry(new Rect(trim.X,0,trim.Width,h*.39)));
                    g.DrawRectangle(texture,null,zone);g.Pop();
                }
                g.Pop();g.Pop();g.Pop();g.Pop();
            }
        }
        static void EdgeMotion(DrawingContext g,Preferences p,double w,double h,double sec,double phase){
            double width=MarginWidth(w,h),intensity=Math.Min(.94,Math.Sqrt(p.Density/90.0));
            if(width<1||intensity<=0)return;
            double pulse=phase>=0&&phase<1?Math.Sin(phase*Math.PI):0;
            double mist=p.MistLevel==1?.43:p.MistLevel==2?.7:p.MistLevel==3?1:0;
            var cloud=Art.Cloud(1);
            for(int side=0;side<2;side++){
                g.PushTransform(new MatrixTransform(side==0?1:-1,0,0,1,side==0?0:w,0));
                g.PushClip(new RectangleGeometry(new Rect(0,.095*h,width,.797*h)));
                // Keep all bright particles and blades outside the reading column.
                Weather.Snow(g,p,width,h,sec,false,side);
                if(mist>0){
                    double dx=Math.Sin(.39*sec+side*2);
                    g.PushOpacity(.25*intensity*mist);g.DrawImage(cloud,new Rect(-width*.65+dx*.36*width,h*(side==0?.315:.377),width*1.62,h*.115));g.Pop();
                    for(int j=0;j<2;j++){
                        int strand=j;
                        double n=ScenePainter.Frac(.17*sec+.57*strand+.26*side)*1.5;
                        double start=Math.Max(0,n-.49),end=Math.Min(1,n);
                        Func<double,Point> path=q=>new Point(width*(.17+.112*Math.Sin(q*10+side*3+strand*.43)+.036*Math.Sin(14*q+1.4*sec)),h*(.88-.77*q));
                        double strength=intensity*mist*(side==1?.96:.78);
                        string color=strand==0?"#FEDE98":"#A2F5F7";
                        Whorl(g,start,end,path,color,4.25,.24*strength);
                        Whorl(g,start,end,path,color,.84,.92*strength);
                        Point cap=path((start+end)*.5);
                        ScenePainter.Glow(g,cap.X,cap.Y,8.7,21.1,color,.4*strength*Math.Sin(Math.PI*(start+end)*.5));
                    }
                    for(int i=0;i<14;i++){
                        double t=ScenePainter.Frac(sec*(.038+.003*(i%5))+.72674*i+side*.317);
                        double x=(.045+.53*ScenePainter.Frac(.824*i+side*.182)+.043*Math.Sin(sec*.75+i*.83))*width;
                        double y=(.871-.753*t)*h;
                        double a=Math.Sin(t*Math.PI)*Math.Pow(1-x/width,2)*intensity*mist*(.77+.23*Math.Cos(sec+i*2.46));
                        double r=.74+.41*Math.Sin(t*Math.PI);
                        g.DrawEllipse((i%2==0?blue:gold)[Bucket(.7*a)],null,new Point(x,y),r,r);
                    }
                    for(int i=0;i<5;i++){
                        double y=(.548+i*.013+.002*Math.Cos(sec*1.6+i))*h;
                        double x=width*(.28+.092*Math.Sin(sec*.79+i*2.32+side));
                        double a=mist*intensity*(.10+.09*Math.Sin(1.45*sec+i));
                        g.DrawLine(line[Bucket(a)],new Point(x-width*.11,y),new Point(x+width*.11,y));
                    }
                }
                if(pulse>.001){
                    double q=ScenePainter.Ease(phase),head=.865-.708*q;
                    double x=Math.Min(.30*width,.031*h);
                    double y=h*head;
                    ScenePainter.Glow(g,x,y,Math.Min(width*.17,19),h*.085,"#FFDB8B",pulse*.34*intensity);
                    ScenePainter.Glow(g,x,y,1.38,h*.105,"#FFF4C3",pulse*.45*intensity);
                    for(int i=0;i<8;i++){
                        double u=i*.125;
                        double px=x+Math.Sin(i*2.72+sec*2.31)*u*.137*width;
                        double py=y+h*.127*u;
                        g.DrawEllipse(gold[Bucket((1-u)*intensity*pulse*.74)],null,new Point(px,py),1.04,1.3);
                    }
                }
                Flight.AtMargin(g,p,side,width,h,sec,phase);
                Weather.Snow(g,p,width,h,sec,true,side);
                g.Pop();g.Pop();
            }
        }
        // These coordinates follow the mountain cleft, inscriptions and waterline on the supplied scroll.
        static readonly Point[] runes={new Point(591,330),new Point(706,218),new Point(755,133),
            new Point(871,267),new Point(1004,312)};
        static readonly Point[] cleft={new Point(790,438),new Point(799,408),new Point(803,368),
            new Point(798,333),new Point(796,305),new Point(802,277),new Point(801,253),
            new Point(809,233),new Point(805,192),new Point(812,161),new Point(823,134),
            new Point(838,98),new Point(852,64)};
        static Point Ridge(double f){
            double v=ScenePainter.Unit(f)*(cleft.Length-1);
            int i=Math.Min(cleft.Length-2,(int)Math.Floor(v));return cleft[i]+(cleft[i+1]-cleft[i])*(v-i);
        }
        internal static void Whorl(DrawingContext g,double start,double end,Func<double,Point> curve,string color,double width,double opacity){
            if(opacity<=.002||width<=0||end<=start)return;
            const int steps=36;var geometry=new StreamGeometry();
            using(var c=geometry.Open()){
                for(int i=0;i<2*steps+2;i++){
                    int k=i<=steps?i:steps*2+1-i;
                    double u=k/(double)steps;
                    double t=start+(end-start)*u;
                    var v=curve(Math.Min(end,t+.001))-curve(Math.Max(start,t-.001));
                    if(v.LengthSquared>1e-9)v.Normalize();
                    double b=(i<=steps?1:-1)*width*Math.Pow(Math.Sin(Math.PI*u),.8)*(.5+u);
                    var a=curve(t)+new Vector(-v.Y,v.X)*b;
                    if(i==0)c.BeginFigure(a,true,true);else c.LineTo(a,true,true);
                }
            }
            g.DrawGeometry(Art.B(color,opacity),null,geometry);
        }
        static void Clouds(DrawingContext g,double sec,double amp){
            var cloud=Art.Cloud(1);
            for(int j=0;j<5;j++){
                double x=j==0?148:j==1?473:j==2?892:j==3?870:307;
                double y=j==0?355:j==1?183:j==2?279:j==3?367:326;
                double w=j==0?608:j==1?388:j==2?457:j==3?614:490;
                double h=j==0?88:j==1?72:j==2?72:j==3?97:67;
                double wind=(j%2==0?1:-1)*71*Math.Sin(sec*.244+.78*j)+9*Math.Cos(.59*sec+j);
                g.PushOpacity(ScenePainter.Unit(amp*(.52+.19*Math.Sin(j*1.44+sec*.79))));
                g.DrawImage(cloud,new Rect(x+wind,y+5*Math.Sin(j+sec*.68),w,h));g.Pop();
            }
            for(int k=0;k<66;k++){
                double a=ScenePainter.Frac(k*.287+sec*(.07+.017*(k%4)));
                double x=186+1240*ScenePainter.Frac(k*.8371)+16*Math.Sin(k*.518+sec*.652);
                double y=438-306*a+6*Math.Sin(sec*1.2+k);
                double f=Math.Sin(a*Math.PI)*(.57+.43*Math.Sin(k*1.87+sec*2.2));
                double r=.45+1.4*f;
                g.DrawEllipse((k%4==0?gold:blue)[Bucket(amp*f*.96)],null,new Point(x,y),r,r);
            }
        }
        static void DividePeak(DrawingContext g,double t,double sec,double amp){
            if(t<0||t>=1)return;
            double gather=ScenePainter.Ease(t/.195)*(1-ScenePainter.Ease((t-.24)/.26));
            double burst=ScenePainter.Ease((t-.19)/.14)*(1-ScenePainter.Ease((t-.405)/.26));
            double pulse=ScenePainter.Ease((t-.28)/.14)*(1-ScenePainter.Ease((t-.675)/.325));
            // Three fine threads are drawn toward the raised sword. Their tip stays on the painted hilt.
            if(gather>.001){
                for(int n=0;n<3;n++){
                    int m=n;double side=n==1?-1:1;
                    Func<double,Point> curve=q=>new Point(790+side*(1-q)*(177+274*Math.Cos((1-q)*2.65+m*.13)),
                        438+(1-q)*(55+75*Math.Sin((1-q)*3.7+m*.22))-(m==2?14*(1-q):0));
                    double end=ScenePainter.Ease(t/.29),start=ScenePainter.Ease((t-.118)/.30);
                    Whorl(g,start,end,curve,n==2?"#F9C765":"#83D9EF",4.8,gather*.32*amp);
                    Whorl(g,start,end,curve,n==2?"#FFF091":"#FCFFFF",1.12,gather*amp);
                }
                ScenePainter.Glow(g,790,437,57,33,"#FDEBC0",amp*gather*.83);
                ScenePainter.Glow(g,790,437,107,2.4,"#FFFEDD",amp*gather*.97);
            }
            if(burst>.001){
                double head=ScenePainter.Ease((t-.212)/.24),tail=ScenePainter.Ease((t-.398)/.264);
                var point=Ridge(head);
                Whorl(g,tail,head,Ridge,"#4DDDFD",17,amp*burst*.26);
                Whorl(g,tail,head,Ridge,"#95E9FA",6,amp*burst*.65);
                Whorl(g,tail,head,Ridge,"#FFFEED",2.43,amp*burst);
                ScenePainter.Glow(g,point.X,point.Y,61,91,"#7ADFFF",burst*.57*amp);
                ScenePainter.Glow(g,point.X,point.Y,92,2.1,"#FFEDB0",burst*amp);
                ScenePainter.Glow(g,point.X,point.Y,4.0,58,"#FFFFFF",burst*amp);
                for(int i=0;i<35;i++){
                    double a=ScenePainter.Frac(i*.21+7*t);var origin=Ridge(head*(1-.41*a));
                    double x=origin.X+Math.Cos(i*8.53)*a*(15+24*a),y=origin.Y-22*a+18*a*a;
                    g.DrawEllipse(gold[Bucket(amp*burst*(1-a))],null,new Point(x,y),1.65-.7*a,1.3-.4*a);
                }
            }
            for(int i=0;i<runes.Length;i++){
                var r=runes[i];double a=ScenePainter.Unit(1-5.1*Math.Abs(t-.44-.06*Math.Abs(i-2)));
                if(a>0){
                    ScenePainter.Glow(g,r.X,r.Y,15,59,"#FFBF50",a*.55*amp);
                    ScenePainter.Glow(g,r.X,r.Y+(t-.48)*193,23,2.6,"#FFE19A",a*amp*.94);
                }
            }
            if(pulse<=.001)return;
            // The reflected thrust breaks into thin moving lines on the surface, then disperses outwards.
            for(int n=0;n<3;n++){
                double u=ScenePainter.Unit((t-.25-.092*n)/.52);
                if(u<=0||u>=1)continue;
                double r=31+654*(1-Math.Pow(1-u,1.6));
                double power=Math.Sin(Math.PI*Math.Pow(u,.74))*amp;
                for(int sign=-1;sign<=1;sign+=2){
                    double x=800+sign*r,y=497+6*Math.Cos(2*u+n)+n*7;
                    ScenePainter.Glow(g,x,y,143,4.3,n==0?"#FFF4B9":"#91E8F6",power*.92);
                    ScenePainter.Glow(g,x,y,42,1.32,"#FBFFFF",power);
                }
                g.DrawEllipse(null,ripple[Bucket(power*.57)],new Point(800,494+u*13),r,.6+u*22);
            }
            for(int n=0;n<2;n++){
                double dir=n==0?1:-1;
                Func<double,Point> arc=q=>new Point(800+dir*638*q,499+q*(236+124*Math.Sin(6.2*q+dir*.33+sec*.3)));
                double head=ScenePainter.Ease((t-.34)/.485),tail=ScenePainter.Ease((t-.62)/.38);
                Whorl(g,tail,head,arc,"#FFCD68",4.6,pulse*.29*amp);
                Whorl(g,tail,head,arc,"#FFE1A3",1.27,pulse*.88*amp);
            }
            double down=ScenePainter.Ease((t-.35)/.39);
            ScenePainter.Glow(g,810+12*Math.Sin(4.7*down),500+down*268,74,81,"#76EDFF",pulse*.39*amp);
        }
    }
}
