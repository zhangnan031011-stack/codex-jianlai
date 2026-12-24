using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace JianLai {
    // Pinhole camera looking down the positive Z axis. Hull facets bank along the flight path.
    internal static partial class Flight {
        const double F=1150;
        static Point3D InSpace(double x,double y,double z){return new Point3D((x-800)*(z+F)/F,(y-450)*(z+F)/F,z);}
        static Point Screen(Point3D q){double m=F/(q.Z+F);return new Point(800+q.X*m,450+q.Y*m);}
        static Point3D Route(double t,int element){
            double lane=element==0?0:((element+1)/2)*(element%2==0?1:-1);
            double i=1-t;
            double x=i*i*i*780+3*i*i*t*1210+3*i*t*t*1960+t*t*t*(-330);
            double y=i*i*i*505+3*i*i*t*355+3*i*t*t*(-210)+t*t*t*(640+lane*50);
            x+=lane*(28+72*Math.Sin(t*Math.PI));y+=lane*(11+28*Math.Sin(t*Math.PI));
            double z=3820*Math.Pow(Math.Max(0,1-t),3)-310*Math.Sin(Math.PI*t)+Math.Abs(lane)*165;
            return InSpace(x,y,z);
        }
        static void Trail(DrawingContext g,double t,int element,string glow,double size,double seconds){
            const int steps=27;
            var track=new Point[steps+1];
            for(int i=0;i<=steps;i++){
                double k=i/(double)steps;
                double u=Math.Max(-.01,t-(.28+.08*t)*k);
                Point a=Screen(Route(u,element));
                a.Y+=Math.Sin(u*32+seconds*7+element)*k*k*5;
                track[i]=a;
            }
            for(int layer=0;layer<3;layer++){
                var trace=new StreamGeometry();
                using(var p=trace.Open()){
                    for(int i=0;i<=steps*2+1;i++){
                        int ix=i<=steps?i:steps*2+1-i;
                        double k=ix/(double)steps;
                        double w=(1-k)*(layer==0?12:layer==1?4:1.12)*size;
                        var v=track[Math.Max(ix-1,0)]-track[Math.Min(ix+1,steps)];
                        if(v.LengthSquared>.00001)v.Normalize();
                        var a=track[ix]+new Vector(v.Y,-v.X)*(i>steps?w:-w);
                        if(i==0)p.BeginFigure(a,true,true);else p.LineTo(a,true,false);
                    }
                }
                g.DrawGeometry(Art.B(layer==2?"#FFFCDA":glow,layer==0?.085:layer==1?.27:.90),null,trace);
            }
            if(element==0){
                for(int j=0;j<16;j++){
                    double k=(j+.2)/16;Point at=track[(int)(steps*k)];
                    at.X+=Math.Cos(7.17*j+seconds*9)*k*22;at.Y+=Math.Sin(3.7*j+seconds*5)*k*41;
                    g.DrawEllipse(Art.B("#FFDF8A",.92-.84*k),null,at,1.2,.9);
                }
            }
        }
        internal static void Draw(DrawingContext g,double phase,double seconds,Scene s) {
            if(phase<.052||phase>.555)return;
            for(int n=6;n>=0;n--){
                double t=(phase-.052-.0185*n)/.343;
                if(t<.005||t>1)continue;
                var o=Route(t,n);var f=Route(t+.001,n)-Route(t-.001,n);f.Normalize();
                double size=n==0?1:.45+.10*(n%3);
                double distance=F/(F+o.Z);
                double amount=Math.Min(1,Math.Max(0,t*6))*Math.Min(1,(1.01-t)*5.5)*(n==0?1:.76);
                g.PushOpacity(amount);
                string gold=s.Light?"#A6301B":"#FFCF72";
                Trail(g,t,n,gold,size*distance,seconds);
                Blade(g,o,f,t,n,size,seconds,s);
                g.Pop();
            }
        }
        // Shared by the opening sequence and the intermittent sword in the desktop painting.
        static void Blade(DrawingContext g,Point3D o,Vector3D f,double t,int n,double size,double seconds,Scene s){
            var u=Vector3D.CrossProduct(new Vector3D(0,0,1),f);u.Normalize();
            var v=Vector3D.CrossProduct(f,u);
            double bank=Math.Sin(t*8+n*.79)*.84;
            var side=u*Math.Cos(bank)+v*Math.Sin(bank);
            var normal=Vector3D.CrossProduct(f,side);
            double distance=F/(F+o.Z);
            Func<double,double,double,Point> at=(x,y,z)=>Screen(o+f*(size*x)+side*(size*y)+normal*(size*z));
            Func<double,double,Point> p=(x,y)=>at(x,y,0);
            Point tip=p(137,0),basePt=p(0,0),axis=at(40,0,-3.7),middle=at(118,0,-1.7);
            var edge=Art.P(s.Light?"#433837":"#FFE6A0",Math.Max(.45,1.12*size*distance),.86);
            Point a=p(0,6.3),b=p(0,-6.3),c=p(111,3.9),d=p(111,-3.9);
            g.DrawGeometry(Art.B(bank>0?"#8CB7B8":"#C6D5D2"),edge,Art.Polygon(a,c,tip,middle,axis,basePt));
            g.DrawGeometry(Art.B("#FFFADE"),edge,Art.Polygon(b,d,tip,middle,axis,basePt));
            g.DrawLine(Art.P("#FFFFFF",Math.Max(.45,distance*size),1),axis,tip);
            g.DrawGeometry(Art.B("#78512B"),edge,Art.Polygon(p(-7,-13),p(4,-16),p(0,-9),p(4,0),p(0,9),p(4,16),p(-7,13),p(-12,0)));
            g.DrawGeometry(Art.B("#2D4944"),edge,Art.Polygon(p(-8,3.8),p(-8,-3.8),p(-39,-3.4),p(-39,3.4)));
            for(int j=0;j<5;j++)g.DrawLine(edge,p(-12-j*5,-3),p(-14-j*5,3));
            g.DrawGeometry(Art.B("#E5A849"),edge,Art.Polygon(p(-36,-6),p(-42,-6),p(-46,0),p(-42,6),p(-36,6)));
            for(int j=0;j<2;j++){
                var ribbon=new StreamGeometry();
                using(var r=ribbon.Open()){
                    r.BeginFigure(p(-43,0),false,false);
                    for(int k=1;k<=15;k++){
                        double h=k/15.0;
                        r.LineTo(p(-43-h*(54+14*j),h*(4+4*j+8*Math.Sin(9*h-13*seconds+n+j*.5))),true,true);
                    }
                }
                g.DrawGeometry(null,Art.P(j==0?"#C53A26":"#E5744A",Math.Max(.54,distance*size*(j==0?2.8:1.3)),.97),ribbon);
            }
            if(!s.Light){
                ScenePainter.Glow(g,tip.X,tip.Y,30*size*distance,15*size*distance,"#FFE9A1",.64);
                ScenePainter.Glow(g,tip.X,tip.Y,51*size*distance,1.65*size*distance,"#FFFFEA",.94);
            }
        }
    }
}
