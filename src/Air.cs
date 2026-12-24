using System;
using System.Windows;
using System.Windows.Media;

namespace JianLai {
    internal sealed partial class ScenePainter {
        struct Speck {
            internal double X,Y,Velocity,Phase,Radius,Depth;
        }
        Speck[] particles;
        static readonly Geometry petal=Art.Ready(Geometry.Parse("M -9,0 C -5,-6 3,-7 11,0 Q 3,5 -1,4 Q -5,4 -9,0 Z"));
        void SetupAir(){
            Random rnd=new Random(97011);
            particles=new Speck[Index==1?235:114];
            for(int i=0;i<particles.Length;i++)
                particles[i]=new Speck{X=rnd.NextDouble()*1720,Y=rnd.NextDouble()*980,Phase=6.2832*rnd.NextDouble(),Radius=.7+rnd.NextDouble()*1.9,Depth=.16+.84*rnd.NextDouble(),Velocity=.72+.75*rnd.NextDouble()};
        }
        void Fog(DrawingContext g,double x,double y,double w,double h,double opacity,double drift){
            g.PushOpacity(opacity);g.DrawImage(cloud,new Rect(x+drift,y,w,h));g.Pop();
        }
        void Atmosphere(DrawingContext g,double s){
            if(Index==0){
                Glow(g,1068,205,233,228,"#FFF3C6",.19+.075*Math.Sin(s*2.2));
                Glow(g,882,266,47,21,"#FFC164",.39+.23*Math.Sin(3*s));
                Glow(g,783,496,95,142,"#DDFCF8",.13);
                Fog(g,410,277,759,159,.35,30*s);
                Fog(g,660,339,669,141,.49,-44*s);
                Fog(g,200,590,920,213,.46,35*s);
                Fog(g,137,676,733,155,.60,-22*s);
                Fog(g,508,724,660,186,.45,36*s);
                Fog(g,-275,719,813,227,.21,55*s);
                for(int i=0;i<29;i++){
                    double v=Frac(i*.247+(.58+.02*(i%5))*s);
                    bool right=i%2==0;
                    double x=(right?900:780)+Math.Sin(i*6.015)*4+(right?26:2)*v*v;
                    double y=(right?297:380)+107*v;
                    g.DrawLine(Art.P("#F0FFFF",1+Math.Sin(i)*.3,.26*Math.Sin(v*Math.PI)),new Point(x,y),new Point(x+v*(right?3:0),y+7));
                }
                double gl=Unit(1-Math.Abs(s-3.64)*3);
                if(gl>0){
                    double step=(s-3.3)*1.48;
                    Glow(g,1151-47*step,550+97*step,71,2.6,"#FFF7DF",gl);
                    Glow(g,1151-47*step,550+97*step,23,20,"#FFF7DF",gl);
                }
            }else if(Index==1){
                Fog(g,364,290,835,185,.68,24*s);
                Fog(g,285,490,1087,181,.63,-46*s);
                Fog(g,550,660,840,159,.60,-65*s);
                Fog(g,948,683,896,197,.72,41*s);
                for(int i=0;i<2;i++){
                    double t=Unit((s-1.75-i*1.7)*1.5);
                    Glow(g,1412-63*t,532+192*t,40,4,"#FFFFFF",.9*Math.Sin(t*Math.PI));
                }
            }
        }
        void Air(DrawingContext g,double s,bool front){
            bool snow=Index==1;
            for(int i=0;i<particles.Length;i++){
                var a=particles[i];double z=a.Depth;
                if((z>.82)!=front)continue;
                double v=a.Velocity*z;
                double t=a.Phase+s*v*1.55;
                bool big=i%11==0;
                double x=Frac((a.X+s*v*(snow?-127:68)+Math.Sin(t*1.1)*(big?48:20))/1720)*1720-60;
                double y=Frac((a.Y+s*v*(snow?138:big?93:-57)+Math.Cos(t*1.8)*(big?32:21))/970)*970-35;
                double op=(snow?.75:.71+.27*Math.Cos(t*2.8))*(x<504?.46:1)*(.42+.54*z);
                double r=a.Radius*z;
                if(big){
                    double scale=.3+z*1.12;
                    g.PushOpacity(op);
                    g.PushTransform(new TranslateTransform(x,y));
                    g.PushTransform(new RotateTransform(42*Math.Cos(t)+a.Phase*40+s*v*52));
                    g.PushTransform(new ScaleTransform(scale,scale*(.19+.81*Math.Abs(Math.Cos(t*1.2)))));
                    g.DrawGeometry(Art.B(snow?"#B64339":i%2==0?"#D8AF67":"#C9422F"),null,petal);
                    g.DrawLine(Art.P("#FFE0A1",.7,.60),new Point(-8,1),new Point(6,-1));
                    g.Pop();g.Pop();g.Pop();g.Pop();
                }else{
                    if(!snow&&r>1.1)Glow(g,x,y,r*5,r*5,"#FFBD55",op*.47);
                    if(snow&&r>1.36)Glow(g,x,y,r*3,r*2.8,"#FFFFFF",op*.69);
                    g.DrawEllipse(Art.B(snow?"#FEFFFF":"#FFF0AB",op),null,new Point(x,y),r,r*(snow?1.1:.86));
                }
            }
        }
    }
}
