using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace JianLai {
    internal sealed class Studio:Window {
        const double W=1120,H=716,RX=770,RW=318;
        readonly Canvas page=new Canvas{Width=W,Height=H,Background=Art.B(UI.Surface)};
        readonly Canvas swatches=new Canvas{Width=RW,Height=75};
        readonly CanvasArt poster=new CanvasArt{Width=672,Height=378,Still=true};
        readonly InkSheet sample=new InkSheet{Width=672,Height=378,Sample=true,IsHitTestVisible=false};
        readonly ChatMotion weather=new ChatMotion(true){Width=672,Height=378};
        readonly Button[] snowChoices=new Button[4],swordChoices=new Button[3];
        readonly DensityControl strength=new DensityControl();
        readonly Button[] modes=new Button[3];
        readonly Button chatTab,startTab,lettering,myScroll,trial;
        readonly TextBlock snowLabel,swordLabel;
        readonly TextBlock percent;
        BitmapSource selectedImage;
        bool opening,missingImage,layerEdited;
        readonly Button[] tiles=new Button[Scene.All.Length],times=new Button[4];
        readonly TextBlock caption,notice,mode;
        readonly Button code,custom,apply,run,preview;
        readonly TextBlock foot;
        readonly Popup popup=new Popup{AllowsTransparency=true,StaysOpen=false,Placement=PlacementMode.Bottom};
        public Preferences Draft;
        bool busy;
        internal bool LaunchAfter;
        public Studio(Preferences p){
            Draft=p.Clone();
            Title="剑来 · Codex 主题工坊";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=Art.B(UI.Surface);FontFamily=new FontFamily(UI.Face);
            var work=SystemParameters.WorkArea;double scale=Math.Min(1,Math.Min((work.Width-32)/W,(work.Height-32)/H));
            Width=W*scale;Height=H*scale;
            Content=new Viewbox{Child=page,Stretch=Stretch.Uniform};
            SnapsToDevicePixels=true;UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            UI.Box(page,738,64,382,652,UI.Side,null,0);
            UI.Box(page,737,64,1,652,UI.Line,null,0);
            UI.Rule(page,0,63,W);
            BitmapFrame studioIcon;
            using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("studio.ico"))
                studioIcon=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames.OrderByDescending(f=>f.PixelWidth).First();
            Icon=studioIcon;
            var emblem=UI.Put(page,new Image{Source=studioIcon,Width=34,Height=34},28,15);
            RenderOptions.SetBitmapScalingMode(emblem,BitmapScalingMode.HighQuality);
            var heading=UI.Label(page,"剑来",72,14,27,UI.Gold,true);heading.FontFamily=new FontFamily("KaiTi");
            UI.Box(page,143,21,1,22,"#51605A",null,0);
            UI.Label(page,"Codex 主题工坊",161,19,17,UI.White,true);
            var links=UI.Bare(page,"创建桌面入口",773,16,115,CreateLinks);links.ToolTip="创建或修复 Codex · 剑来 与 剑来 · 主题工坊 两个快捷方式";
            UI.Bare(page,"还原外观",895,16,85,Restore);
            UI.Box(page,997,22,1,19,UI.Line,null,0);
            UI.Symbol(page,"\uE921","最小化",1010,()=>WindowState=WindowState.Minimized);
            UI.Symbol(page,"\uE8BB","关闭",1060,Close);
            chatTab=UI.Bare(page,"聊天示意",32,89,92,()=>Tab(false));
            startTab=UI.Bare(page,"启动画面",130,89,92,()=>Tab(true));
            UI.Box(page,240,98,1,17,"#405653",null,0);
            caption=UI.Label(page,"",258,94,15,UI.Gold,false);
            myScroll=UI.Bare(page,"我的卷轴",378,89,92,()=>{
                Draft.UseScroll=!Draft.UseScroll;
                if(Draft.UseScroll&&Draft.SkinMode==2)Draft.SkinMode=1;
                RefreshArt();RefreshColors();Edited();
            });
            myScroll.ToolTip="切换到你提供的水墨长卷。原来的两套画卷和配色会保留。";
            custom=UI.Bare(page,"自选图片",475,90,88,ChoosePicture);custom.ToolTip="选择本地 PNG、JPG 或 BMP 图片";
            preview=UI.Button("预览开场",124,36,UI.Gold,"#192B2D","#6C6248",Preview);
            var play=new StackPanel{Orientation=Orientation.Horizontal};
            play.Children.Add(new TextBlock{Text="\uE768",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=14,VerticalAlignment=VerticalAlignment.Center});
            play.Children.Add(new TextBlock{Text="预览开场",Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            preview.Content=play;UI.Put(page,preview,580,87);
            UI.Put(page,poster,32,139);poster.ClipToBounds=true;poster.Cursor=Cursors.Hand;poster.ToolTip="预览开场动画";
            poster.MouseLeftButtonUp+=delegate{if(!busy)Preview();};
            UI.Put(page,sample,32,139);
            UI.Put(page,weather,32,139);
            UI.Box(page,32,139,672,378,null,"#4064615B",1).IsHitTestVisible=false;
            for(int i=0;i<tiles.Length;i++){
                var k=i;
                tiles[k]=UI.Button(Scene.All[k].Caption,196,117,UI.White,UI.Side,UI.Line,()=>Choose(k));
                tiles[k].BorderThickness=new Thickness(2);
                UI.Put(page,tiles[k],32+i*208,536);
            }
            UI.Box(page,454,536,1,117,UI.Line,null,0);
            UI.Label(page,"聊天动效",474,536,16,UI.White,true);
            trial=UI.Bare(page,"试剑",643,531,61,()=>{
                if(Draft.Density==0||Draft.SkinMode==0){Note("开启聊天山水并调高浓度，即可预览飞剑。",UI.Gold);return;}
                Tab(false);weather.TrySword();
            });
            trial.Foreground=Art.B(UI.Gold);trial.ToolTip="立即预览一柄飞剑。在 Codex 里按 Ctrl + Alt + F7 试剑。";
            trial.Content="试剑  ↗";
            snowLabel=UI.Label(page,"飘雪",474,577,14,UI.Text,false);
            swordLabel=UI.Label(page,"飞剑",474,619,14,UI.Text,false);
            string[] amounts={"关","小","中","大"};
            for(int i=0;i<snowChoices.Length;i++){
                int a=i;
                var b=UI.Button(amounts[i],42,32,UI.Text,UI.Surface,UI.Line,()=>{
                    if(Draft.UseScroll)Draft.MistLevel=a;else Draft.SnowLevel=a;
                    ChangeLayer();
                });
                b.FontSize=13;AutomationProperties.SetName(b,"飘雪 "+amounts[i]);
                b.ToolTip=i==0?"停止飘雪":amounts[i]+"雪";
                snowChoices[i]=UI.Put(page,b,521+47*i,571);
            }
            string[] rates={"关","偶尔","频繁"};
            for(int i=0;i<swordChoices.Length;i++){
                int a=i;
                var b=UI.Button(rates[i],i==0?42:65,32,UI.Text,UI.Surface,UI.Line,()=>{
                    if(Draft.UseScroll)Draft.QiRate=a;else Draft.SwordRate=a;
                    ChangeLayer();
                    if(a!=0)weather.TrySword();
                });
                b.FontSize=13;AutomationProperties.SetName(b,"飞剑 "+rates[i]);
                b.ToolTip=i==0?"关闭自动飞剑，仍可手动试剑":i==1?"前台每隔 13–23 秒掠过一柄":"前台每隔 6–10 秒掠过一柄";
                swordChoices[i]=UI.Put(page,b,i==0?521:i==1?568:639,613);
            }
            UI.Icon(page,"\uE946",34,677,14,UI.Faint);
            foot=UI.Label(page,"开场时单击画面或按 Esc 跳过，按 F2 打开主题工坊。",56,674,13,UI.Muted,false);
            UI.Bare(page,"重置本卷",621,667,86,ResetOne);
            UI.Label(page,"聊天山水",RX,91,18,UI.White,true);
            lettering=UI.Bare(page,"题字",RX+211,88,107,()=>{if(Draft.UseScroll){OpenTints();return;}Draft.Calligraphy=!Draft.Calligraphy;ChangeLayer();});
            lettering.ToolTip="在画面右上方显示或隐藏「剑来」题字";
            string[] layerNames={"关闭","正文留白","整窗山水"};
            for(int n=0;n<3;n++){
                int j=n;
                modes[j]=UI.Button(layerNames[j],102,35,UI.Text,UI.Surface,UI.Line,()=>{
                    Draft.SkinMode=j;if(j!=0&&Draft.Density==0)Draft.Density=48;ChangeLayer();
                });
                UI.Put(page,modes[j],RX+108*j,132);
            }
            UI.Label(page,"浓淡",RX,190,14,UI.Text,false);
            UI.Put(page,strength,RX+45,182);
            percent=UI.Label(page,"",RX+263,189,15,UI.Gold,true);
            percent.TextAlignment=TextAlignment.Right;percent.Width=53;
            strength.Change=value=>{
                Draft.Density=value;if(value>0&&Draft.SkinMode==0)Draft.SkinMode=1;ChangeLayer();
            };
            UI.Rule(page,RX,238,RW);
            UI.Label(page,"Codex 配色",RX,259,17,UI.White,true);
            mode=UI.Label(page,"",RX+111,262,14,UI.Muted,false);
            var share=UI.Bare(page,"复制主题码",RX+231,255,92,CopyTheme);share.Foreground=Art.B(UI.Gold);
            share.ToolTip="复制当前配色，可在 Codex 外观设置的同色模式下导入";
            UI.Put(page,swatches,RX,301);
            UI.Label(page,"代码高亮",RX,390,14,UI.Text,false);
            code=UI.Button("代码高亮",183,36,UI.Text,UI.Surface,UI.Line,OpenCodes);
            UI.Put(page,code,RX+135,381);popup.PlacementTarget=code;
            UI.Rule(page,RX,435,RW);
            UI.Label(page,"开场时长",RX,453,17,UI.White,true);
            string[] choices={"关闭","2.6 秒","4.8 秒","7.2 秒"};
            for(int i=0;i<4;i++){
                int n=i;times[n]=UI.Button(choices[n],75,36,UI.Text,UI.Surface,UI.Line,()=>{
                    Draft.Duration=Preferences.Times[n];Times();Edited();
                });
                UI.Put(page,times[n],RX+i*81,491);
            }
            notice=UI.Label(page,"",RX,543,13,UI.Muted,false);notice.Width=RW;notice.TextWrapping=TextWrapping.Wrap;notice.LineHeight=20;
            apply=UI.Button("应用主题",121,44,UI.White,UI.Side,"#627470",()=>Save(false));
            run=UI.Button("应用并启动 Codex",185,44,"#142225",UI.Gold,UI.Gold,()=>Save(true));
            run.FontWeight=FontWeights.SemiBold;
            UI.Put(page,apply,RX,609);UI.Put(page,run,RX+133,609);
            var only=UI.Bare(page,"只应用画面和开场",RX+80,667,158,SaveArt);
            only.ToolTip="保存聊天山水、动效、图片和动画时长，保留 Codex 现有配色";
            var outline=UI.Box(page,0,0,W,H,null,"#465653",0);outline.IsHitTestVisible=false;
            page.MouseLeftButtonDown+=(s,e)=>{if(!busy&&e.GetPosition(page).Y<63&&!UI.IsSourceButton(e.OriginalSource)&&e.LeftButton==MouseButtonState.Pressed)DragMove();};
            PreviewKeyDown+=(s,e)=>{
                if(busy)return;
                if(e.Key==Key.Escape){if(popup.IsOpen)popup.IsOpen=false;else Close();e.Handled=true;}
                else if(e.Key==Key.F5){e.Handled=true;Preview();}
                else if(e.Key==Key.S&&(Keyboard.Modifiers&ModifierKeys.Control)!=0){e.Handled=true;Save(false);}
            };
            Closing+=(s,e)=>{if(busy)e.Cancel=true;popup.IsOpen=false;};
            Closed+=(s,e)=>weather.Suspend();
            StateChanged+=(s,e)=>weather.SetActive(WindowState!=WindowState.Minimized&&IsActive);
            Deactivated+=(s,e)=>weather.SetActive(false);
            Activated+=delegate{
                weather.SetActive(true);
                if(!layerEdited&&!busy&&File.Exists(Store.PreferenceFile)){
                    var saved=Preferences.Load();Draft.Density=saved.Density;LayerControls();
                }
            };
            RefreshArt();RefreshColors();Times();DefaultNote();Tab(false);
        }
        void Note(string text,string color){notice.Text=text;notice.Foreground=Art.B(color);notice.ToolTip=text;}
        void DefaultNote(){Note(Draft.UseScroll?"两侧风雪和飞剑，中间人物与山水可动。点「中间」可静止或调淡，Ctrl + Alt + F7 试剑。":"聊天时按 Ctrl + Alt + F7 试剑。切到其他应用时，飘雪和飞剑会暂停，山水自动隐藏。",UI.Muted);}
        void Edited(){Note("正在预览。点「应用主题」保存，或只应用画面和开场，保留现有配色。",UI.Muted);}
        void Tab(bool intro){
            opening=intro;
            poster.Visibility=intro?Visibility.Visible:Visibility.Hidden;
            sample.Visibility=intro?Visibility.Hidden:Visibility.Visible;
            weather.Visibility=sample.Visibility;
            for(int i=0;i<2;i++){
                var b=i==0?chatTab:startTab;bool on=i==(intro?1:0);
                b.Background=Art.B(on?"#28302A":"#00000000");b.BorderBrush=Art.B(on?"#675E46":"#00000000");
                b.Foreground=Art.B(on?UI.Gold:UI.Muted);b.FontSize=14;
            }
            foot.Text=missingImage?"自选图片已移走，暂用原画。":intro?"单击画面预览，开场时按 Esc 跳过。":"在 Codex 中按 Ctrl + Alt + F9 / F10 调浓淡，Ctrl + Alt + F8 暂时隐藏。";
        }
        void ChangeLayer(){
            layerEdited=true;LayerControls();if(opening)Tab(false);
            if(Draft.Density>=60&&Draft.SkinMode==2)Note("整窗高浓度可能盖住文字。需要阅读时可切到「"+(Draft.UseScroll?"两侧渐隐":"正文留白")+"」。",UI.Gold);
            else Edited();
        }
        void LayerControls(){
            modes[1].Content=Draft.UseScroll?"两侧渐隐":"正文留白";
            snowLabel.Text=Draft.UseScroll?"风雪":"飘雪";
            swordLabel.Text=Draft.UseScroll&&Draft.SkinMode==2?"剑气":"飞剑";
            trial.Content=Draft.UseScroll&&Draft.SkinMode==2?"试看  ↗":"试剑  ↗";
            trial.ToolTip=Draft.UseScroll?"两侧渐隐时，飞剑沿卷边掠过。整窗山水时，剑气沿山峰劈开。":"立即预览一柄飞剑。在 Codex 里按 Ctrl + Alt + F7 试剑。";
            for(int i=0;i<snowChoices.Length;i++){
                var b=snowChoices[i];b.Content=(Draft.UseScroll?new[]{"关","淡","中","浓"}:new[]{"关","小","中","大"})[i];
                b.ToolTip=Draft.UseScroll?(i==0?"暂停风雪、云雾和水波":"风雪、云雾和水波 · "+b.Content):snowLabel.Text+" "+b.Content;AutomationProperties.SetName(b,b.ToolTip.ToString());
            }
            for(int i=0;i<swordChoices.Length;i++){
                var b=swordChoices[i];
                b.ToolTip=i==0?"关闭自动"+swordLabel.Text:i==1?"前台每隔 13–23 秒出现一次":"前台每隔 6–10 秒出现一次";
                AutomationProperties.SetName(b,swordLabel.Text+" "+b.Content);
            }
            for(int i=0;i<modes.Length;i++){
                var b=modes[i];bool current=Draft.SkinMode==i;
                b.Background=Art.B(current?"#302F27":UI.Surface);
                b.BorderBrush=Art.B(current?UI.Gold:UI.Line);b.Foreground=Art.B(current?UI.Gold:UI.Muted);
                AutomationProperties.SetName(b,"聊天山水 "+b.Content.ToString());
            }
            lettering.Content=Draft.UseScroll?"中间 "+Draft.CenterTint+"%  ▾":Draft.Calligraphy?"✓  显示题字":"    显示题字";
            lettering.Foreground=Art.B(Draft.UseScroll||Draft.Calligraphy?UI.Gold:UI.Muted);
            lettering.IsEnabled=Draft.SkinMode!=0&&(!Draft.UseScroll||Draft.SkinMode==1);
            lettering.ToolTip=Draft.UseScroll?"单独调节中间山水的浓淡和动静。0% 完全透明。":"在聊天窗口右上方显示或隐藏「剑来」题字";
            AutomationProperties.SetName(lettering,Draft.UseScroll?"中间底纹":"题字");
            strength.Set(Draft.SkinMode==0?0:Draft.Density,false);
            percent.Text=strength.Value.ToString()+"%";
            sample.Refresh(Draft,selectedImage);
            ActiveOption(snowChoices,Draft.AirLevel);
            ActiveOption(swordChoices,Draft.EventRate);
            weather.Refresh(Draft);
        }
        void ActiveOption(Button[] items,int index){
            for(int i=0;i<items.Length;i++){
                bool selected=i==index;
                items[i].Foreground=Art.B(selected?UI.Gold:UI.Muted);
                items[i].Background=Art.B(selected?"#302F27":UI.Surface);
                items[i].BorderBrush=Art.B(selected?UI.Gold:UI.Line);
            }
        }
        void Fail(Exception e){Note(e.GetBaseException().Message,"#FFAB91");}
        void Lock(bool value){busy=value;page.IsEnabled=!busy;Cursor=busy?Cursors.Wait:null;}
        internal void Choose(int i){
            if(i<0||i>=Scene.All.Length)return;
            Draft.UseScroll=false;Draft.Index=i;RefreshArt();RefreshColors();Edited();
        }
        void ResetOne(){Draft.Styles[Draft.Index]=CustomStyle.From(Draft.Scene);Choose(Draft.Index);Note("已载入这幅画卷的默认设置，应用后生效。",UI.Gold);}
        void RefreshArt(){
            bool missing;var source=Art.Background(Draft,out missing);selectedImage=source;missingImage=missing;
            bool own=!Draft.UseScroll&&!missing&&!String.IsNullOrWhiteSpace(Draft.Style.Picture);
            poster.Painter=new ScenePainter(Draft,source,own);poster.InvalidateVisual();
            caption.Text=Draft.ArtName;
            myScroll.Foreground=Art.B(Draft.UseScroll?UI.Gold:UI.Muted);
            myScroll.BorderBrush=Art.B(Draft.UseScroll?UI.Gold:"#00000000");
            myScroll.Background=Art.B(Draft.UseScroll?"#302F27":"#00000000");
            myScroll.Content=Draft.UseScroll?"✓ 我的卷轴":"我的卷轴";
            custom.Content=own?"恢复原图":"自选图片";custom.ToolTip=own?"移除本卷的自选图片":"选择本地 PNG、JPG 或 BMP 图片";
            LayerControls();Tab(opening);
            for(int i=0;i<tiles.Length;i++){
                bool chosen=!Draft.UseScroll&&i==Draft.Index;
                var tile=tiles[i];tile.Background=Art.B(chosen?UI.Gold:UI.Surface);
                tile.BorderBrush=Art.B(chosen?UI.Gold:UI.Line);
                var canvas=new Canvas{Width=192,Height=113,ClipToBounds=true};
                var im=UI.Put(canvas,new Image{Source=Art.Stock(Scene.All[i].Id),Stretch=Stretch.UniformToFill,Width=192,Height=113},0,0);
                RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);
                var tint=UI.Box(canvas,0,25,192,88,null,null,0);tint.Background=Art.Gradient(90,"#00101B20","#31081417","#E6041014");
                var name=UI.Label(canvas,Scene.All[i].Caption,13,78,15,chosen?"#FFE8B6":"#FFF8EB",true);
                if(chosen){
                    UI.Box(canvas,155,75,24,24,UI.Gold,null,12);
                    UI.Icon(canvas,"\uE73E",161,81,12,UI.Surface);
                }
                tile.Content=canvas;
                AutomationProperties.SetName(tile,(chosen?"当前画卷，":"")+Scene.All[i].Caption);
            }
        }
        void Times(){
            for(int i=0;i<times.Length;i++){
                var t=times[i];bool sel=Preferences.Times[i]==Draft.Duration;
                t.Foreground=Art.B(sel?UI.Gold:UI.Muted);t.Background=Art.B(sel?"#302F27":UI.Surface);t.BorderBrush=Art.B(sel?UI.Gold:UI.Line);
                AutomationProperties.SetName(t,(sel?"已选择，":"")+"开场时长 "+t.Content.ToString());
            }
        }
        void RefreshColors(){
            var s=Draft.Scene;var a=Draft.Style;mode.Text=s.Light?"浅色":"深色";
            sample.Refresh(Draft,selectedImage);
            swatches.Children.Clear();
            var labels=new[]{"强调色","背景","正文"};var colors=new[]{a.Accent,a.Surface,a.Ink};
            for(int i=0;i<3;i++){
                int k=i;var x=109*k;
                UI.Label(swatches,labels[k],x,0,13,UI.Muted,false);
                var b=UI.Button(labels[k],100,36,UI.White,UI.Surface,UI.Line,()=>{
                    string changed=UI.ChooseColor(this,labels[k],colors[k]);
                    if(changed==colors[k])return;
                    if(k==0)a.Accent=changed;else if(k==1)a.Surface=changed;else a.Ink=changed;
                    RefreshColors();Edited();try{a.Check(s);}catch(Exception ex){Fail(ex);}
                });
                var chip=new Canvas{Width=85,Height=22};UI.Box(chip,0,3,16,16,colors[k],"#647075",4);
                UI.Label(chip,colors[k],23,3,13,UI.Text,false).FontFamily=new FontFamily("Consolas");
                b.Content=chip;b.ToolTip="更改"+labels[k]+" "+colors[k];AutomationProperties.SetName(b,b.ToolTip.ToString());UI.Put(swatches,b,x,28);
            }
            var c=new Canvas{Width=156,Height=24};UI.Label(c,UI.CodeName(a.Code),0,2,14,UI.Text,false);
            UI.Icon(c,"\uE70D",140,7,11,UI.Muted);code.Content=c;AutomationProperties.SetName(code,"代码高亮 "+UI.CodeName(a.Code));
        }
        void OpenTints(){
            popup.PlacementTarget=lettering;
            var list=new StackPanel{Background=Art.B(UI.Side)};
            string[] labels={"透明","极淡","轻墨","水墨","浓墨"};
            for(int i=0;i<labels.Length;i++){
                int value=i*3;bool chosen=value==Draft.CenterTint;
                var b=UI.Button(labels[i]+"    "+value+"%",103,32,chosen?UI.Gold:UI.White,chosen?UI.Hover:UI.Side,UI.Side,()=>{
                    popup.IsOpen=false;Draft.CenterTint=value;ChangeLayer();lettering.Focus();
                });
                AutomationProperties.SetName(b,"中间 "+value+"%");
                list.Children.Add(b);
            }
            var still=UI.Button(Draft.CenterStill?"改为动态":"改为静态",103,35,UI.Gold,UI.Hover,UI.Line,()=>{
                popup.IsOpen=false;Draft.CenterStill=!Draft.CenterStill;ChangeLayer();lettering.Focus();
            });
            still.ToolTip="仅切换中间的人物与山水，两侧风雪与飞剑不受影响。";
            list.Children.Add(still);
            popup.Child=new Border{BorderThickness=new Thickness(1),BorderBrush=Art.B("#57706C"),Child=list,Padding=new Thickness(1),Background=Art.B(UI.Side)};
            popup.IsOpen=true;((Button)list.Children[Math.Min(4,Draft.CenterTint/3)]).Focus();
        }
        void OpenCodes(){
            popup.PlacementTarget=code;
            var list=new StackPanel{Background=Art.B(UI.Side)};
            foreach(string id in Draft.Scene.Codes){
                string name=UI.CodeName(id);bool current=id==Draft.Style.Code;
                var b=UI.Button(name,179,30,current?UI.Gold:UI.White,current?UI.Hover:UI.Side,UI.Side,()=>{
                    popup.IsOpen=false;Draft.Style.Code=id;RefreshColors();Edited();code.Focus();
                });list.Children.Add(b);
            }
            popup.Child=new Border{BorderThickness=new Thickness(1),BorderBrush=Art.B("#57706C"),Child=list,Padding=new Thickness(1),Background=Art.B(UI.Side)};
            popup.IsOpen=true;((Button)list.Children[0]).Focus();
        }
        void ChoosePicture(){
            try {
                if(custom.Content.ToString()=="恢复原图"){Draft.Style.Picture="";RefreshArt();Edited();return;}
                var dialog=new OpenFileDialog{Title="选择聊天与开场画面，建议使用 16∶9 横图",CheckFileExists=true,Multiselect=false,Filter="本地图片|*.png;*.jpg;*.jpeg;*.bmp"};
                if(dialog.ShowDialog(this)!=true)return;
                Art.Local(dialog.FileName);Draft.UseScroll=false;Draft.Style.Picture=dialog.FileName;RefreshArt();Edited();
            }catch(Exception ex){Fail(ex);}
        }
        void CopyTheme(){
            try{Clipboard.SetText(Draft.Style.Share(Draft.Scene));Note("已复制主题码。可在 Codex「设置 → 外观」的"+(Draft.Scene.Light?"浅色":"深色")+"主题中导入。",UI.Gold);}
            catch(Exception ex){Fail(ex);}
        }
        void Preview(){
            if(busy)return;
            try{var w=new Prologue(Draft,true,poster.Painter){Owner=this,ShowInTaskbar=false};w.ShowDialog();}
            catch(Exception ex){Fail(ex);}
        }
        void SaveArt(){
            try{var p=Preferences.Load();p.Index=Draft.Index;p.Duration=Draft.Duration;
                for(int i=0;i<p.Styles.Length;i++)p.Styles[i].Picture=Draft.Styles[i].Picture;
                p.SkinMode=Draft.SkinMode;p.Density=Draft.Density;p.Calligraphy=Draft.Calligraphy;
                p.SnowLevel=Draft.SnowLevel;p.SwordRate=Draft.SwordRate;p.UseScroll=Draft.UseScroll;
                p.MistLevel=Draft.MistLevel;p.QiRate=Draft.QiRate;p.CenterTint=Draft.CenterTint;p.CenterStill=Draft.CenterStill;
                p.Save();layerEdited=false;LayerHost.Ensure(p);Note("已应用聊天山水和开场，原生配色未改动。切回 Codex 查看。",UI.Gold);
            }catch(Exception ex){Fail(ex);}
        }
        void CreateLinks(){
            try{CodexDesktop.MakeLinks();Note("已创建桌面入口「Codex · 剑来」和「剑来 · 主题工坊」。",UI.Gold);}
            catch(Exception ex){Fail(ex);}
        }
        async void Save(bool launch){
            if(busy)return;
            try{
                Draft.Style.Check(Draft.Scene);
                var snapshot=Draft.Clone();
                Lock(true);Note("正在保存并核对 Codex 外观…",UI.Gold);
                await Task.Run(()=>Themes.Apply(snapshot)).ConfigureAwait(false);
                Dispatcher.Invoke(new Action(()=>{
                    layerEdited=false;LayerHost.Ensure(snapshot);
                    Note(snapshot.SkinMode==0||snapshot.Density==0?"聊天山水已关闭。原生配色若未刷新，重启后生效。":"已应用「"+snapshot.ArtName+"」。切回 Codex 看画面。原生配色若未刷新，重启后生效。",UI.Gold);
                    LaunchAfter=launch; Lock(false); if(LaunchAfter)Close();
                }));
            }catch(Exception ex){Dispatcher.Invoke(new Action(()=>{Lock(false);Fail(ex);}));}
        }
        async void Restore(){
            if(busy)return;
            if(MessageBox.Show(this,"还原保存过的 Codex 外观，关闭聊天山水和启动动画？另行手动修改的配色会保留。","还原外观",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
            try{
                Lock(true);Note("正在还原…",UI.Gold);
                int kept=await Task.Run(()=>Themes.Restore()).ConfigureAwait(false);
                Dispatcher.Invoke(new Action(()=>{
                    Draft=Preferences.Load();layerEdited=false;RefreshArt();RefreshColors();Times();LayerControls();
                    Note("已还原外观，山水和开场已关闭。"+(kept==0?"若界面未刷新，请完全退出后重开。":"已保留另行修改的 "+kept+" 项设置。"),UI.Gold);
                    Lock(false);
                }));
            }catch(Exception ex){Dispatcher.Invoke(new Action(()=>{Lock(false);Fail(ex);}));}
        }
        internal BitmapSource Capture(double scale){
            page.Measure(new Size(W,H));page.Arrange(new Rect(0,0,W,H));page.UpdateLayout();
            var b=new RenderTargetBitmap((int)(W*scale),(int)(H*scale),96*scale,96*scale,PixelFormats.Pbgra32);
            b.Render(page);return b;
        }
    }
}
