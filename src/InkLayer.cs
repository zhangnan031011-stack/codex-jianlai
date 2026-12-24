using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Automation;

namespace JianLai {
    // An independent, read-only painting. It has no reference to chat contents.
    internal static class InkPainting {
        static readonly Brush focus=BuildFocus();
        static Brush BuildFocus(){
            var r=new RadialGradientBrush{
                Center=new Point(.435,.558),GradientOrigin=new Point(.435,.558),RadiusX=.445,RadiusY=.712
            };
            foreach(var a in new[]{new[]{0,.12},new[]{.43,.19},new[]{.59,.34},new[]{.72,.61},new[]{.86,.87},new[]{1,1.0}})
                r.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a[1]*255),255,255,255),a[0]));
            return Art.Ready(r);
        }
        static readonly Brush vertical=Art.Ready(new LinearGradientBrush(
            new GradientStopCollection{
                new GradientStop(Color.FromArgb(7,255,255,255),0),
                new GradientStop(Color.FromArgb(110,255,255,255),.048),
                new GradientStop(Colors.White,.122),
                new GradientStop(Colors.White,.865),
                new GradientStop(Color.FromArgb(172,255,255,255),1)
            },new Point(0,0),new Point(0,1)));
        internal static void Draw(DrawingContext g,Preferences p,BitmapSource picture,double w,double h){
            if(p==null||p.SkinMode==0||p.Density<=0||picture==null||w<10||h<10)return;
            if(p.UseScroll){ScrollScene.Print(g,p,picture,w,h);return;}
            double strength=Math.Min(.85,Math.Max(0,p.Density*.01));
            var box=new Rect(0,0,w,h);
            g.PushClip(new RectangleGeometry(box));
            g.PushOpacity(strength);
            g.PushOpacityMask(vertical);
            if(p.SkinMode==1)g.PushOpacityMask(focus);
            // For narrow windows retain the subject on the right, without stretching the artwork.
            double k=Math.Max(w/picture.PixelWidth,h/picture.PixelHeight);
            double iw=picture.PixelWidth*k,ih=picture.PixelHeight*k;
            double align=String.IsNullOrEmpty(p.Style.Picture)?.685:.5;
            g.DrawImage(picture,new Rect((w-iw)*align,(h-ih)*.40,iw,ih));
            if(p.SkinMode==1)g.Pop();
            g.Pop();g.Pop();
            if(p.Calligraphy&&w>=540&&h>=380){
                double m=Math.Min(w/1230,h/760);
                double q=Math.Max(.56,Math.Min(1.34,m));
                double x=w-105*q,y=Math.Max(72,91*q);
                g.PushOpacity(Math.Min(.89,strength*1.40));
                g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(q,q));
                // A small two-tone mark, deliberately clear of titlebar, scroll bar and composer.
                bool pale=p.Scene.Light;
                var ink=Art.Title(pale);
                g.PushOpacity(.32);g.DrawImage(Art.Title(!pale),new Rect(1.1,1.5,61,122));g.Pop();
                g.DrawImage(ink,new Rect(0,0,61,122));
                g.PushTransform(new RotateTransform(-6,29,142));
                g.DrawRoundedRectangle(Art.B("#B23828"),null,new Rect(18,132,23,24),2,2);
                g.DrawRoundedRectangle(null,Art.P("#FFE5B9",.85,.88),new Rect(19.8,133.8,19.4,20.4),1,1);
                Art.Label(g,"剑",29.5,144,"KaiTi",17,Art.B("#FFF3D4"),true);
                g.Pop();g.Pop();g.Pop();g.Pop();
            }
            g.Pop();
        }
    }
    internal sealed class InkSheet:FrameworkElement {
        public Preferences Choice; public BitmapSource Picture; public bool Sample;
        public bool Painted{get;private set;}
        public void Refresh(Preferences p,BitmapSource image){Choice=p;Picture=image;Painted=false;InvalidateVisual();}
        protected override void OnRender(DrawingContext dc){
            if(Choice==null||Picture==null||ActualWidth<=0||ActualHeight<=0)return;
            if(Sample){
                dc.PushTransform(new ScaleTransform(ActualWidth/1280,ActualHeight/720));
                SampleWindow(dc,Choice);
                InkPainting.Draw(dc,Choice,Picture,1280,720);dc.Pop();
            }else InkPainting.Draw(dc,Choice,Picture,ActualWidth,ActualHeight);
            Painted=ActualWidth>=10&&ActualHeight>=10&&Choice.SkinMode>0&&Choice.Density>0;
        }
        static void Txt(DrawingContext g,string s,double x,double y,double size,Brush b,string family="Microsoft YaHei UI",bool bold=false){
            g.DrawText(Art.Text(s,family,size,b,bold),new Point(x,y));
        }
        // A fixed, fictional example for the visual control. No capture of the user's desktop.
        internal static void SampleWindow(DrawingContext g,Preferences p){
            var style=p.Style;var scene=p.Scene;
            var fg=Art.B(style.Ink);var accent=Art.B(style.Accent);var dim=Art.B(style.Ink,.66);
            var edge=Art.P(style.Ink,1.25,.15);
            g.DrawRectangle(Art.B(style.Surface),null,new Rect(0,0,1280,720));
            g.DrawRectangle(Art.B(scene.Light?"#766148":"#000000",scene.Light?.072:.235),null,new Rect(0,0,259,720));
            g.DrawLine(edge,new Point(259,0),new Point(259,720));
            Txt(g,"\uE700",25,27,21,dim,"Segoe MDL2 Assets");
            Txt(g,"Codex",66,17,28,fg,"Segoe UI",true);
            Txt(g,"\uE710",29,98,22,fg,"Segoe MDL2 Assets");Txt(g,"新对话",69,92,22,fg);
            Txt(g,"\uE721",29,150,22,fg,"Segoe MDL2 Assets");Txt(g,"搜索",69,144,22,fg);
            Txt(g,"\uE8A5",29,202,22,fg,"Segoe MDL2 Assets");Txt(g,"文件",69,196,22,fg);
            Txt(g,"最近对话",27,279,19,dim);
            g.DrawRoundedRectangle(Art.B(style.Ink,.09),null,new Rect(15,324,228,53),11,11);
            Txt(g,"剑来 · 主题工坊",30,334,21,fg);
            Txt(g,"飞剑动画",30,398,21,dim);Txt(g,"配色方案",30,452,21,dim);
            Txt(g,"\uE713",30,658,23,dim,"Segoe MDL2 Assets");Txt(g,"设置",69,652,21,dim);
            Txt(g,"剑来 · 主题工坊",293,22,23,fg,"Microsoft YaHei UI",true);
            Txt(g,"—       □       ×",1098,19,24,dim,"Segoe UI");
            g.DrawRoundedRectangle(Art.B(style.Ink,.10),null,new Rect(681,123,368,65),24,24);
            Txt(g,"把这幅山水留在聊天窗口里。",709,137,23,fg);
            Txt(g,p.ArtName,383,244,30,fg,"Microsoft YaHei UI",true);
            Txt(g,p.UseScroll?"一剑开山，水映千峰。":scene.Motto+"。",383,306,24,fg);
            g.DrawRoundedRectangle(Art.B(style.Ink,.055),edge,new Rect(380,373,636,74),12,12);
            Txt(g,"const",404,397,23,Art.B(scene.Skill),"Consolas");
            Txt(g,"scene =",488,397,23,fg,"Consolas");Txt(g,"'"+p.ArtName+"'",599,393,23,accent);
            g.DrawRoundedRectangle(Art.B(style.Ink,.058),edge,new Rect(361,552,741,128),32,32);
            Txt(g,"发消息给 Codex",393,580,23,dim);Txt(g,"+",390,623,29,fg);
            g.DrawEllipse(accent,null,new Point(1057,642),23,23);
            Txt(g,"\uE74A",1046,631,22,Art.B(style.Surface),"Segoe MDL2 Assets");
        }
    }

    internal sealed class DensityControl:FrameworkElement {
        public int Value=48;
        public Action<int> Change;
        public DensityControl(){
            Focusable=true;Cursor=Cursors.Hand;Height=37;Width=212;
            AutomationProperties.SetName(this,"山水浓度，左右方向键微调");
        }
        protected override void OnRender(DrawingContext g){
            g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,ActualWidth,ActualHeight));
            double pos=10+(ActualWidth-20)*Value/85.0,y=ActualHeight/2;
            g.DrawRoundedRectangle(Art.B("#415456"),null,new Rect(10,y-2,ActualWidth-20,4),2,2);
            if(pos>10)g.DrawRoundedRectangle(Art.B(UI.Gold),null,new Rect(10,y-2,pos-10,4),2,2);
            if(IsKeyboardFocused)g.DrawEllipse(null,Art.P("#F4CF88",1,.7),new Point(pos,y),12,12);
            g.DrawEllipse(Art.B(UI.Gold),Art.P(UI.Side,1,.85),new Point(pos,y),8,8);
        }
        public void Set(int n,bool tell){
            Value=Math.Max(0,Math.Min(85,n));InvalidateVisual();
            ToolTip=Value+"%  ·  0–85%";
            if(tell&&Change!=null)Change(Value);
        }
        void Track(MouseEventArgs e){Set((int)Math.Round(85*(e.GetPosition(this).X-10)/(ActualWidth-20)),true);}
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){Focus();CaptureMouse();Track(e);e.Handled=true;}
        protected override void OnMouseMove(MouseEventArgs e){if(IsMouseCaptured)Track(e);}
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){if(IsMouseCaptured){Track(e);ReleaseMouseCapture();e.Handled=true;}}
        protected override void OnKeyDown(KeyEventArgs e){
            int step=(Keyboard.Modifiers&ModifierKeys.Shift)!=0?5:1;
            switch(e.Key){case Key.Home:Set(0,true);break;case Key.End:Set(85,true);break;
                case Key.Right:case Key.Up:Set(Value+step,true);break;case Key.Down:case Key.Left:Set(Value-step,true);break;default:return;}
            e.Handled=true;
        }
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e){InvalidateVisual();}
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e){InvalidateVisual();}
    }
}
