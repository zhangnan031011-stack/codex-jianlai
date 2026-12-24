using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace JianLai {
    // Coordinates are in the user's 1920 x 1080 painting. The paint is never modified on disk.
    // Stock texture, jointed swordsman, water reflection and submerged cloth are separate draw calls.
    internal sealed class ScrollActors {
        public readonly BitmapSource Plate;
        public readonly BitmapSource Source;
        readonly Silk silk;
        readonly static Pen foot=Art.P("#344654",1.05,.72);
        readonly static Brush sleeve=Art.Gradient(90,"#EFF6F9","#6D8596","#162533");
        readonly static Brush cloth=Art.Gradient(0,"#0F1622","#32414D","#141A23","#060A15");
        readonly static Brush heel=Art.Gradient(90,"#19344B","#555E67");
        readonly static Brush steel=Art.Gradient(90,"#2B415B","#E8FFFF","#6697AC");
        readonly static Brush hair=Art.B("#12131E");
        readonly static Brush flesh=Art.B("#A67B6D");
        readonly static Pen thin=Art.P("#1E2730",.73,.97);
        readonly static Pen sheen=Art.P("#F5EBCA",.94,.86);
        readonly static Pen belt=Art.P("#69452E",1.3,1);
        static double Sat(double t){return ScenePainter.Unit(t);}
        static double Smooth(double t){return ScenePainter.Ease(t);}
        static double Pulse(double x,double rise,double high,double low,double end){
            return Smooth((x-rise)/(high-rise))*Smooth((end-x)/(end-low));
        }
        static Point At(double x,double y){return new Point(x,y);}
        static Point Lerp(Point a,Point b,double u){return a+(b-a)*u;}
        static Vector Perp(Vector p){return new Vector(-p.Y,p.X);}
        static Vector Polar(double a){return new Vector(Math.Cos(a),Math.Sin(a));}
        static Vector Unit(Vector a){if(a.LengthSquared<.00001)return new Vector(1,0);a.Normalize();return a;}
        static void Curve(DrawingContext g,Pen pen,Point a,Point b,Point c,Point d){
            var path=new StreamGeometry();using(var w=path.Open()){w.BeginFigure(a,false,false);w.BezierTo(b,c,d,true,true);}
            g.DrawGeometry(null,pen,path);
        }
        static void Shape(DrawingContext dc,Brush b,Pen edge,params Point[] nodes){
            // Short offsets along the bristle direction keep the robe edge closer to the original ink.
            var outline=new StreamGeometry();
            using(var path=outline.Open()){
                path.BeginFigure(nodes[0],true,true);
                for(int i=0;i<nodes.Length;i++){
                    Point a=nodes[i],z=nodes[(i+1)%nodes.Length];
                    int n=Math.Max(1,(int)((z-a).Length/1.21));
                    Vector normal=Perp(Unit(z-a));
                    for(int j=1;j<n;j++)path.LineTo(Lerp(a,z,j/(double)n)+normal*(.31*Math.Cos(j*27.8+i*2.93)),true,true);
                    path.LineTo(z,true,true);
                }
            }
            dc.DrawGeometry(b,edge,outline);
        }
        static int Mix(int a,int b,double t){
            int i=(int)(256*Sat(t)),k=256-i;
            int rgb=((((a&0xFF00FF)*k+(b&0xFF00FF)*i)>>8)&0xFF00FF)|((((a&0xFF00)*k+(b&0xFF00)*i)>>8)&0xFF00);
            return unchecked((int)0xFF000000)|rgb;
        }
        public ScrollActors(BitmapSource image){
            Source=image;
            var raw=image.Format==PixelFormats.Bgra32?image:new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
            var pixels=new int[1920*1080];raw.CopyPixels(pixels,7680,0);
            // Reconstruct the short strip of illuminated mist and water directly behind the moving actor.
            // Extend paint from its two banks into the occluded region. The lower figure stays in the cloth UVs.
            for(int y=506;y<651;y++){
                double fade=Smooth((y-506)/11.0)*Smooth((651-y)/7.0);
                int left=y<553?937:y<591?926:933,right=y<591?1003:994;
                for(int x=left;x<=right;x++){
                    int j=y*1920+x;
                    double blend=fade*Smooth((x-left)/7.0)*Smooth((right-x)/8.0);
                    double u=(x-left)/(double)(right-left);
                    int l=pixels[y*1920+left-1-(int)(11*u)],r=pixels[y*1920+right+1+(int)(8*(1-u))];
                    int water=Mix(l,r,u);
                    if(y<591)water=Mix(water,unchecked((int)0xfff2faff),.22);
                    pixels[j]=Mix(pixels[j],water,blend);
                }
            }
            // Smooth the interpolated fog vertically with a feathered footprint, leaving the thin horizon sharp.
            var fog=(int[])pixels.Clone();
            for(int y=511;y<649;y++)for(int x=930;x<1001;x++){
                int k=y*1920+x,top=y>=591?591:506,bottom=y>=591?649:588;
                if(y>=584&&y<=596)continue;
                double f=Smooth((x-930)/14.0)*Smooth((1001-x)/13.0)*Smooth((y-511)/9.0)*Smooth((649-y)/13.0);
                int color=fog[k];
                for(int j=1;j<=7;j++){
                    int a=fog[1920*Math.Max(top,y-j)+x-j],b=fog[1920*Math.Min(bottom,y+j)+x+j];
                    color=Mix(color,Mix(a,b,.5),.19);
                }
                pixels[k]=Mix(fog[k],color,f);
            }
            Plate=Art.Ready(BitmapSource.Create(1920,1080,96,96,PixelFormats.Bgra32,null,pixels,7680));
            silk=new Silk(pixels);
        }
        // Two bones of fixed length form a bent elbow. Both wrists stay on the same moving hilt.
        static Point Joint(Point shoulder,Point wrist,double l1,double l2,double direction){
            Vector d=wrist-shoulder;double r=Math.Max(.01,d.Length);d/=r;
            double axial=Math.Min(l1,(r*r+l1*l1-l2*l2)/(2*r));
            return shoulder+d*axial+Perp(d)*(direction*Math.Sqrt(Math.Max(0,l1*l1-axial*axial)));
        }
        static void Arm(DrawingContext g,Point sh,Point hand,bool near){
            Point e=Joint(sh,hand,9.3,9.7,near?-1:1);
            Vector a=Perp(Unit(e-sh)),b=Perp(Unit(hand-e));
            Vector c=Unit(a+b);
            Shape(g,near?sleeve:cloth,thin,sh+a*3.6,e+c*4.3,hand+b*1.86,hand-b*2.15,e-c*3.4,sh-a*3.1);
            g.DrawLine(Art.P("#4D626A",1.08,.94),e+b*.6,hand+b*.36);
            g.DrawLine(Art.P("#C7D7DC",.74,.97),sh-a*1.7,e-c*1.8);
            g.DrawLine(Art.P("#303038",1.23,1),hand+b*2,hand-b*2);
            g.DrawEllipse(flesh,thin,hand,1.7,1.86);
        }
        static void Leg(DrawingContext g,Point hip,Point ankle,bool left){
            Point knee=Joint(hip,ankle,20.7,19.9,left?1:-1);
            Vector a=Perp(Unit(knee-hip)),b=Perp(Unit(ankle-knee)),m=Unit(a+b);
            Shape(g,left?heel:cloth,thin,hip+a*6,knee+m*5.3,ankle+b*1.4,ankle-b*1.6,knee-m*3.8,hip-a*5);
            double dir=left?-1:1;
            Shape(g,left?heel:hair,null,ankle+AtVec(-dir*1.7,-4),ankle+AtVec(dir*1.9,-3),ankle+AtVec(5.3*dir,.6),ankle+AtVec(5*dir,1.56),ankle+AtVec(-1.9*dir,1.56));
            g.DrawLine(foot,knee+b*2.3,ankle+b*1.1);
        }
        static Vector AtVec(double a,double b){return new Vector(a,b);}
        static Point Fist(Point waist,double windup,double cut,double recovery,double breath){
            return waist+AtVec(-11.6+6.5*windup-4.2*cut+4.1*recovery,-25.6-5.8*windup+12.3*cut-1.5*breath);
        }
        internal DrawingGroup Warrior(double sec,double phase,double live){
            double windup=Pulse(phase,0,.18,.194,.326),cut=Pulse(phase,.183,.32,.435,.86);
            double recovery=Pulse(phase,.354,.48,.55,.94);
            double breath=Math.Sin(sec*2.47)*live,move=Math.Sin(sec*1.81+.73)*live;
            Point waist=At(964+1.1*move-3.9*cut+windup,550-.84*breath-3*windup+4.3*cut-1.45*recovery);
            var fist=Fist(waist,windup,cut,recovery,breath);
            double angle=-.635+.13*move+.82*windup-1.97*cut+.15*recovery;
            Vector aim=Polar(angle),across=Perp(aim);
            double tilt=-.16-.34*cut+.18*windup+.032*breath;
            Vector up=Polar(-Math.PI*.5+tilt),right=Perp(up);
            Point shoulder=waist+up*15.75,head=shoulder+up*4.6;
            var actor=new DrawingGroup();
            using(var g=actor.Open()){
                double gust=4.6*cut+1.8*windup;
                double clock=sec*live;
                Leg(g,waist+AtVec(-3,3),At(943.4,589.1),true);
                Leg(g,waist+AtVec(4,3),At(986,589.1),false);
                for(int i=0;i<3;i++){
                    int j=i;
                    Func<double,Point> scarf=u=>waist+AtVec((26+3*j+gust)*u,(j*3-7)*u+(3+u*3)*Math.Sin(u*(7+j*.43)-clock*5.9+j*.45)*u-gust*u);
                    ScrollScene.Whorl(g,0,1,scarf,j==0?"#203D50":j==1?"#50322E":"#8DA9AE",j==0?.9:.5,.94);
                }
                Point rear=waist+AtVec(11.3+gust,16.8+2*move);
                Shape(g,cloth,thin,waist+AtVec(-6,0),waist+AtVec(5,-1),rear+AtVec(14,2.0*breath),rear+AtVec(10,2),rear+AtVec(17,6.4*breath+7),
                    rear+AtVec(4,4),waist+AtVec(4,23),waist+AtVec(2,14),waist+AtVec(-3,25.6),waist+AtVec(-4.3,18),
                    waist+AtVec(-16+2*move,22),waist+AtVec(-9.4,12));
                for(int n=0;n<6;n++){
                    Point bottom=waist+AtVec(-12+n*6+gust,15+2.65*Math.Cos(n*5+clock*3));
                    g.DrawLine(n%2==0?foot:thin,waist+AtVec(-5+n*1.85,1),bottom);
                }
                for(int j=0;j<7;j++){
                    int q=j;
                    ScrollScene.Whorl(g,0,1,s=>waist+AtVec((q%2==0?22:-14)*s+gust*s+2*Math.Sin(q+s*6)-3,
                        (12+q*2)*s-2.8*Math.Sin(s*5+clock*4+q)*s),q%3==0?"#273641":"#101924",.64+q*.125,.92);
                }
                Arm(g,shoulder-right*4,fist+aim*1.3,false);
                Shape(g,sleeve,thin,waist-right*5.9,shoulder-right*6.2,shoulder+up*2.7,shoulder+right*5.2,waist+right*5.5);
                g.DrawLine(foot,shoulder-right*4,waist+right*4.2);
                g.DrawLine(Art.P("#180F12",3.42,.99),waist-right*6.5,waist+right*6.42);g.DrawLine(belt,waist-right*5,waist+right*5);
                for(int n=0;n<6;n++){
                    int i=n;
                    Func<double,Point> q=t=>head+up*4+AtVec(t*(10+i*.87+gust),t*(-1.82+.69*i+3.1*Math.Sin(5.2*t-clock*5.6+.28*i)-gust*.67));
                    ScrollScene.Whorl(g,0,1,q,i%2==0?"#161826":"#383236",.66,.97);
                }
                g.DrawEllipse(flesh,thin,head-right*.7,3,3.73);
                g.DrawEllipse(hair,null,head+up*1.23,3.7,3.56);
                g.DrawEllipse(hair,null,head+up*4.85+right*1.45,2.47,2.01);
                g.DrawLine(thin,head-right*3+up*1.25,head-right*4.7-up*1.9);
                g.DrawLine(belt,head+up*3.8-right*.84,head+up*3.85+right*3);
                Point guard=fist+aim*3.6,tip=fist+aim*47;
                Shape(g,steel,Art.P("#316274",.48,.80),guard+across*1.28,tip-aim*5+across*.68,tip,tip-aim*5-across*.68,guard-across*1.35);
                g.DrawLine(sheen,guard,tip);
                g.DrawLine(Art.P("#493339",1.98,1),guard,fist-aim*10);
                g.DrawLine(Art.P("#835834",1.46,1),guard+across*3,guard-across*3);
                Arm(g,shoulder+right*3.6,fist-aim*2.3,true);
                ScenePainter.Glow(g,tip.X,tip.Y,8+cut*15,3+cut*15,"#E5FFFF",.84);
            }
            return actor;
        }
        internal void Deep(DrawingContext g,double sec,double phase,double air){silk.Draw(g,sec,phase,air);}
        // A fixed-point UV grid skins only the underwater cloth and hair. The shell is stationary
        // at its edges. Material nodes follow the neck, hand and sash with separate wave propagation
        // speeds. The camera sees the projected positions, including small changes of cloth depth.
        sealed class Silk {
            const int X=708,Y=598,W=474,H=372,S=6,NX=W/S+1,NY=H/S+1;
            struct Weight {
                internal double hem,head,body,hair,hand,fall,flow,edge,x,y,depth;
            }
            readonly int[] raw,frame=new int[W*H];
            readonly Weight[] weights=new Weight[NX*NY];
            readonly int[] uvsX=new int[NX*NY],uvsY=new int[NX*NY];
            readonly WriteableBitmap sheet=new WriteableBitmap(W,H,96,96,PixelFormats.Bgra32,null);
            static double Oval(double x,double y,double dx,double dy){
                double t=(x*x)/(dx*dx)+(y*y)/(dy*dy);
                return t<.3?1:1-Smooth((t-.3)/.7);
            }
            static Weight Bind(double x,double y){
                Weight p=new Weight();
                p.x=x;p.y=y;
                p.edge=Smooth((x-X)/47)*Smooth((X+W-1-x)/34)*Smooth((y-Y)/34)*Smooth((Y+H-1-y)/27);
                p.fall=Sat((835-y)/218);
                p.flow=Sat((976-x)/196.0);
                p.hem=Oval(x-(1008-p.fall*68),y-711,106+98*p.fall,174);
                p.head=Oval(x-988,y-910,46,51);
                p.body=Oval(x-997,y-867,74,117);
                p.hair=Oval(x-862,(y-845)-.57*(x-866),163,100)*Smooth((975-x)/25);
                p.hand=Oval(x-1018,y-822,39,48);
                p.depth=Math.Sin((x-956)*.069+p.fall*2.6);
                return p;
            }
            public Silk(int[] plate){
                raw=plate;
                for(int iy=0;iy<NY;iy++)for(int ix=0;ix<NX;ix++)weights[iy*NX+ix]=Bind(X+S*ix,Y+S*iy);
            }
            double sec,air,surge,roll,nod,reach;
            Vector Move(Weight p){
                double t=sec,wind=1+surge*.70;
                double a=(.62*air+.38*air*Math.Cos(t*1.3)+surge)*p.edge;
                double sway=roll*(p.body*.73+p.head*.27)+p.hand*reach;
                double turn=nod*(p.head+.18*p.body);
                double dx=sway-(p.y-885)*turn;
                double dy=(p.x-983)*turn+(p.body+.2*p.head)*(2.5*Math.Cos(t*1.83)*air+2.8*surge)-p.hand*(4*surge+1.6*air*Math.Sin(t*2.1));
                if(p.hair>.001){
                    double f=p.flow,angle=t*3.68-7.7*f+(p.y-857)*.018;
                    double drag=air*(Math.Sin(angle)*.72+Math.Cos(angle*.58)*.28);
                    dx+=p.hair*((1-f)*roll*.40+f*(5.2*drag-surge*7.4));
                    dy+=p.hair*(p.flow*(17*drag*wind-13.8*surge)+3*air*Math.Cos(.52*angle));
                }
                if(p.hem>.001){
                    double d=p.fall,phi=t*2.97-7*d+p.x*.04;
                    double ripple=Math.Sin(phi)*air;
                    double dist=(air*d*5.7+surge*7.2)*p.hem;
                    double z=dist*(.50*Math.Cos(phi)+.28*p.depth);
                    dx+=dist*(.8*ripple+.27*p.depth-.55*surge)+d*roll*p.hem*.45;
                    dy+=p.hem*(3.3*ripple+4.8*surge*Math.Sin(4.2*d))+(p.y-838)*z/540;
                }
                return new Vector(dx*p.edge+.49*a*p.depth,dy*p.edge);
            }
            Point Knot(double x,double y){return At(x,y)+Move(Bind(x,y));}
            static int Sample(int[] data,int x,int y){
                int j=(y>>8)*1920+(x>>8),a=x&255,b=y&255;
                int k=256-a,l=256-b;
                int A=data[j],B=data[j+1],C=data[j+1920],D=data[j+1921];
                int q=(((A&0xFF00FF)*k+(B&0xFF00FF)*a)>>8)&0xFF00FF;
                int r=(((C&0xFF00FF)*k+(D&0xFF00FF)*a)>>8)&0xFF00FF;
                int g=(((A&0xFF00)*k+(B&0xFF00)*a)>>8)&0xFF00;
                int h=(((C&0xFF00)*k+(D&0xFF00)*a)>>8)&0xFF00;
                return unchecked((int)0xFF000000)|(((q*l+r*b)>>8)&0xFF00FF)|(((g*l+h*b)>>8)&0xFF00);
            }
            void Simulate(){
                for(int i=0;i<weights.Length;i++){
                    Weight p=weights[i];
                    if(p.edge<=0||p.body+p.head+p.hair+p.hand+p.hem<.001){uvsX[i]=uvsY[i]=0;continue;}
                    Vector offset=Move(p);
                    uvsX[i]=(int)Math.Round(-256*offset.X);uvsY[i]=(int)Math.Round(-256*offset.Y);
                }
                // Bilinear interpolation in each material cell avoids cracks between neighbouring quads.
                for(int y=0;y<H;y++){
                    int m=(y/S)*NX,j=y%S;
                    int at=y*W;
                    int ox=(uvsX[m]*(S-j)+uvsX[m+NX]*j)/S,oy=(uvsY[m]*(S-j)+uvsY[m+NX]*j)/S;
                    for(int x=0;x<W;x+=S){
                        m++;
                        int nx=(uvsX[m]*(S-j)+uvsX[m+NX]*j)/S,ny=(uvsY[m]*(S-j)+uvsY[m+NX]*j)/S;
                        int offset=(Y+y)*1920+X+x;
                        if((ox|oy|nx|ny)==0){for(int i=0;i<S;i++)frame[at++]=raw[offset+i];}
                        else for(int i=0;i<S;i++){
                            int a=((X+x+i)<<8)+(ox*(S-i)+nx*i)/S,b=((Y+y)<<8)+(oy*(S-i)+ny*i)/S;
                            frame[at++]=Sample(raw,a,b);
                        }
                        ox=nx;oy=ny;
                    }
                }
                sheet.WritePixels(new Int32Rect(0,0,W,H),frame,W*4,0);
            }
            static readonly Pen[] hairline={
                Art.P("#F4FFFF",1.14,.89),Art.P("#B9D7F0",.81,.82),Art.P("#D9FFFB",.74,.62),Art.P("#3B678C",.85,.84)};
            public void Draw(DrawingContext g,double time,double phase,double strength){
                air=strength;sec=time;
                surge=Pulse(phase,.275,.51,.575,.98);
                roll=air*(4.6*Math.Sin(time*1.94)+1.7*Math.Sin(time*2.76))+6.7*surge;
                nod=.102*air*Math.Sin(time*1.79+.21)+surge*.117;
                reach=3.17*air*Math.Sin(time*2.83+.57)+9.3*surge;
                if(strength<.001&&surge<.001)return;
                Simulate();g.DrawImage(sheet,new Rect(X,Y,W,H));
                // Silk hairs start at the moving temple. A staggered gust propagates down each strand.
                for(int i=0;i<12;i++){
                    double c=1.23*i,t=time*3.36-.18*i;
                    double curl=(6.3+i*.72)*(Math.Sin(t-3.7)*air-.82*surge);
                    Point a=Knot(978+(i%4),900+.44*i);
                    Point b=Knot(952-7*Math.Sin(c),850+28*Math.Sin(c)+3*air*Math.Cos(t));
                    Point d=Knot(837+44*Math.Sin(c*.42),806+34*Math.Cos(c*.92))+AtVec(-surge*17,curl);
                    Point mid=Knot(816+43*Math.Sin(c),873+48*Math.Cos(c))-AtVec(0,8*air*Math.Cos(t-2));
                    Curve(g,hairline[i%4],a,b,mid,d);
                }
                for(int i=0;i<5;i++){
                    double j=i*.75;
                    Point hem=Knot(856+23*i,665+27*Math.Sin(j*3));
                    Curve(g,hairline[1+i%2],Knot(998+i*2,814),Knot(966+7*i,768),
                        Knot(968+6*Math.Cos(j)-21*i,673+10*Math.Sin(j)),hem);
                }
                // The lower hand responds to the strike after the ripple reaches the silk.
                if(surge>.01){
                    Point h=Knot(1017,818);
                    ScenePainter.Glow(g,h.X,h.Y,73,44,"#72E6FE",surge*.66);
                    ScenePainter.Glow(g,h.X,h.Y,50,1.88,"#FFFFFF",surge*.97);
                    ScenePainter.Glow(g,h.X,h.Y,2.1,32,"#FFF1C1",surge*.84);
                }
            }
        }
    }
}
