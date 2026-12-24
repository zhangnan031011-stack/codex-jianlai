using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace JianLai {
    // Fixed design units in a DPI-aware Viewbox. Labels are live text and buttons are focusable.
    internal static class UI {
        internal const string Surface="#0D191C",Side="#122024",Line="#334549",Gold="#E7C78B",White="#F2EEE1",Text="#DFE7DF",Muted="#A6B8B7",Faint="#90A7A6",Hover="#2B4242";
        internal const string Face="Microsoft YaHei UI";
        public static T Put<T>(Canvas panel,T item,double x,double y) where T:UIElement{
            Canvas.SetLeft(item,x);Canvas.SetTop(item,y);panel.Children.Add(item);return item;
        }
        public static Border Box(Canvas c,double x,double y,double w,double h,string fill,string border,double radius){
            return Put(c,new Border{Width=w,Height=h,CornerRadius=new CornerRadius(radius),BorderThickness=new Thickness(border==null?0:1),BorderBrush=border==null?null:Art.B(border),Background=fill==null?null:Art.B(fill)},x,y);
        }
        public static TextBlock Label(Canvas c,string content,double x,double y,double size,string color,bool bold){
            return Put(c,new TextBlock{
                Text=content,FontSize=size,Foreground=Art.B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                FontFamily=new FontFamily(Face),VerticalAlignment=VerticalAlignment.Center
            },x,y);
        }
        public static TextBlock Icon(Canvas c,string symbol,double x,double y,double size,string color){
            TextBlock t=Label(c,symbol,x,y,size,color,false);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
        }
        public static void Rule(Canvas c,double x,double y,double w){Box(c,x,y,w,1,Line,null,0);}
        static ControlTemplate MakeButton(){
            var template=new ControlTemplate(typeof(Button));
            var border=new FrameworkElementFactory(typeof(Border));border.Name="edge";
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(5));
            border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            var body=new FrameworkElementFactory(typeof(ContentPresenter));
            body.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            body.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            body.SetValue(ContentPresenter.RecognizesAccessKeyProperty,false);
            border.AppendChild(body);template.VisualTree=border;
            var hover=new Trigger{Property=UIElement.IsMouseOverProperty, Value=true};
            hover.Setters.Add(new Setter(Border.BorderBrushProperty,Art.B(Gold),"edge"));
            hover.Setters.Add(new Setter(Border.OpacityProperty,.86,"edge"));template.Triggers.Add(hover);
            var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};
            focus.Setters.Add(new Setter(Border.BorderBrushProperty,Art.B("#FFF6C8"),"edge"));template.Triggers.Add(focus);
            var press=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};
            press.Setters.Add(new Setter(Border.OpacityProperty,.64,"edge"));template.Triggers.Add(press);
            var off=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
            off.Setters.Add(new Setter(Border.OpacityProperty,.48,"edge"));template.Triggers.Add(off);
            return template;
        }
        static ControlTemplate button;
        public static Button Button(string label,double w,double h,string fg,string bg,string edge,Action click){
            if(button==null)button=MakeButton();
            var b=new Button{
                Width=w,Height=h,Foreground=Art.B(fg),Background=Art.B(bg),BorderBrush=Art.B(edge),
                BorderThickness=new Thickness(1),Template=button,FontSize=14,FontFamily=new FontFamily(Face),
                Cursor=Cursors.Hand,Content=label,Focusable=true
            };
            AutomationProperties.SetName(b,label);
            b.Click+=(o,e)=>{e.Handled=true;if(click!=null)click();};return b;
        }
        public static Button Bare(Canvas c,string label,double x,double y,double w,Action click){
            var b=Button(label,w,32,Muted,"#00000000","#00000000",click);b.FontSize=13;return Put(c,b,x,y);
        }
        public static Button Symbol(Canvas c,string glyph,string text,double x,Action click){
            var b=Bare(c,glyph,x,15,36,click);b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=13;b.ToolTip=text;AutomationProperties.SetName(b,text);return b;
        }
        public static string CodeName(string id){
            switch(id){
                case "github":return "GitHub";
                case "night-owl":return "Night Owl";
                case "tokyo-night":return "Tokyo Night";
                case "rose-pine":return "Rosé Pine";
                case "nord":return "Nord";
                default:return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(id);
            }
        }
        public static bool IsSourceButton(object source){
            DependencyObject item=source as DependencyObject;
            while(item!=null){if(item is ButtonBase|| item is TextBox ||item is ComboBox)return true;
                if(!(item is Visual))break;item=VisualTreeHelper.GetParent(item);}
            return false;
        }
        public static string ChooseColor(Window owner,string name,string old){
            var dlg=new Window{Title="选择"+name,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Owner=owner,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=354,Height=281,ShowInTaskbar=false,Background=Art.B(Surface)};
            var c=new Canvas{Width=352,Height=279,Background=Art.B(Side)};
            dlg.Content=new Border{BorderBrush=Art.B(Line),BorderThickness=new Thickness(1),Child=c};
            Label(c,name,23,18,18,White,true);
            Label(c,"输入色值或选择一个颜色",23,53,12,Muted,false);
            var chip=Box(c,23,82,35,35,old,Line,5);
            var entry=Put(c,new TextBox{Width=151,Height=35,FontSize=16,MaxLength=7,VerticalContentAlignment=VerticalAlignment.Center,
                Padding=new Thickness(10,0,0,0),CharacterCasing=CharacterCasing.Upper,Text=old,
                FontFamily=new FontFamily("Consolas"),Foreground=Art.B(White),CaretBrush=Art.B(White),Background=Art.B(Surface),
                BorderThickness=new Thickness(1),BorderBrush=Art.B(Line)},67,82);
            AutomationProperties.SetName(entry,"六位十六进制色值");
            var more=Button("更多颜色…",101,35,White,Side,Line,()=>{
                using(var picker=new System.Windows.Forms.ColorDialog()){
                    picker.FullOpen=true;picker.Color=System.Drawing.ColorTranslator.FromHtml(CustomStyle.ColorValid(entry.Text)?entry.Text:old);
                    if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK)entry.Text=String.Format("#{0:X2}{1:X2}{2:X2}",picker.Color.R,picker.Color.G,picker.Color.B);
                }
            });
            Put(c,more,228,82);
            string[] presets={"#68D9BD","#88B5D6","#FFB870","#BE5345","#A6332F","#BB9BE2","#438473","#287B8C","#0C2023","#141E32","#251B20","#161718","#E3F1EB","#FFF0DA","#F5F1E9","#FFFFFF"};
            for(int i=0;i<presets.Length;i++){
                var col=presets[i];var b=Button("",30,26,White,col,Line,()=>{entry.Text=col;});
                b.ToolTip=col;AutomationProperties.SetName(b,col);Put(c,b,23+(i%8)*39.45,134+(i/8)*34);
            }
            var cancel=Button("取消",78,35,Text,Side,Line,()=>dlg.DialogResult=false);
            cancel.IsCancel=true;Put(c,cancel,153,222);
            var apply=Button("确定",88,35,Surface,Gold,Gold,()=>dlg.DialogResult=true);
            apply.IsDefault=true;Put(c,apply,241,222);
            entry.TextChanged+=(s,e)=>{string v=entry.Text.Trim();if(v.Length==6)v="#"+v;bool valid=CustomStyle.ColorValid(v);apply.IsEnabled=valid;chip.Background=valid?Art.B(v):Art.B(Surface);};
            dlg.Loaded+=(s,e)=>{entry.Focus();entry.SelectAll();};
            if(dlg.ShowDialog()!=true)return old;
            string result=entry.Text.Trim();return result.Length==6?"#"+result:result;
        }
    }
}
