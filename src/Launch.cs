using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

namespace JianLai {
    internal static class CodexDesktop {
        internal const string Id="OpenAI.Codex_2p2nqsd0c76g0!App";
        [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ActivationManager{
            [PreserveSig]int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string model,[MarshalAs(UnmanagedType.LPWStr)]string arguments,uint options,out uint pid);
        }
        internal static uint Launch(){
            object shell=null;
            try{
                var t=Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"));
                shell=Activator.CreateInstance(t);
                uint pid;int result=((ActivationManager)shell).ActivateApplication(Id,"",0,out pid);
                if(result<0)Marshal.ThrowExceptionForHR(result);
                return pid;
            }catch(Exception ex){
                // Older Store desktop bridges may only implement regular AppsFolder activation.
                if(ex is COMException && ((COMException)ex).ErrorCode!=unchecked((int)0x80040154)){
                    var start=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\"+Id){UseShellExecute=true};
                    Process.Start(start);return 0;
                }
                throw new InvalidOperationException("启动 Windows 版 Codex 失败。请检查开始菜单里的 ChatGPT 能否打开。"+Environment.NewLine+ex.Message);
            }finally{if(shell!=null&&Marshal.IsComObject(shell))Marshal.ReleaseComObject(shell);}
        }
        static string Desktop(){return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);}
        public static string OpenLink{get{return Path.Combine(Desktop(),"Codex · 剑来.lnk");}}
        public static string StudioLink{get{return Path.Combine(Desktop(),"剑来 · 主题工坊.lnk");}}
        static string LocalExe {get{return Path.Combine(Store.DirectoryPath,"JianLai.exe");}}
        static void Link(dynamic shell,string path,string args,string desc,string icon,bool write){
            dynamic lnk=shell.CreateShortcut(path);
            try{
                if(File.Exists(path)&&!String.Equals((string)lnk.TargetPath,LocalExe,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("桌面上已有同名快捷方式，请先改名。");
                if(!write)return;
                lnk.TargetPath=LocalExe;lnk.WorkingDirectory=Store.DirectoryPath;lnk.Arguments=args;
                lnk.Description=desc;lnk.IconLocation=icon+",0";lnk.WindowStyle=1;lnk.Save();
            }finally{Marshal.FinalReleaseComObject(lnk);}
        }
        public static void MakeLinks(){
            string self=Assembly.GetExecutingAssembly().Location;
            Directory.CreateDirectory(Store.DirectoryPath);
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            try{
                Link(shell,OpenLink,"","","",false);Link(shell,StudioLink,"","","",false);
                if(!String.Equals(Path.GetFullPath(self),Path.GetFullPath(LocalExe),StringComparison.OrdinalIgnoreCase)){
                    if(File.Exists(LocalExe)&&FileVersionInfo.GetVersionInfo(LocalExe).ProductName!="剑来 · Codex 主题工坊")
                        throw new IOException("安装目录已存在其他程序，未覆盖。");
                    if(!File.Exists(LocalExe)||File.GetLastWriteTimeUtc(self)>File.GetLastWriteTimeUtc(LocalExe)){
                        string temp=LocalExe+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{File.Copy(self,temp);if(File.Exists(LocalExe))File.Replace(temp,LocalExe,null);else File.Move(temp,LocalExe);}
                        finally{if(File.Exists(temp))File.Delete(temp);}
                    }
                }
                string art=Path.Combine(Store.DirectoryPath,"Studio.ico");
                using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("studio.ico"))
                using(var f=File.Create(art))src.CopyTo(f);
                Link(shell,OpenLink,"--launch","播放剑来开场，打开本机 Codex。按住 Shift 可换肤。",LocalExe,true);
                Link(shell,StudioLink,"--settings","选择画卷、配色和开场时长，或还原外观。",art,true);
            }finally{Marshal.FinalReleaseComObject(shell);}
        }
    }

    internal sealed class CanvasArt:FrameworkElement{
        public ScenePainter Painter;
        public double Phase;
        public bool Still;
        public int DrawCount;
        protected override void OnRender(DrawingContext g){
            if(Painter==null||ActualWidth==0||ActualHeight==0)return;
            Painter.DrawViewport(g,ActualWidth,ActualHeight,Phase,Still);DrawCount++;
        }
    }
    internal sealed class Prologue:Window{
        readonly CanvasArt film;
        readonly Stopwatch clock=new Stopwatch();
        readonly int duration;
        readonly DispatcherTimer failsafe=new DispatcherTimer();
        readonly StackPanel actions;
        readonly bool preview;
        bool done;
        public bool SettingsRequested{get;private set;}
        public bool CancelLaunch{get;private set;}
        public int Frames{get{return film.DrawCount;}}
        public long Elapsed{get{return clock.ElapsedMilliseconds;}}
        public Prologue(Preferences p,bool previewOnly,ScenePainter painter){
            preview=previewOnly;
            Title=(preview?"预览开场":"Codex · 剑来")+"  |  "+p.ArtName;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=Art.B(p.Scene.Light?"#F1E9DB":"#071D22");
            var screen=SystemParameters.WorkArea;
            double w=Math.Min(1312,Math.Min(screen.Width*.83,screen.Height*.84*16/9));
            Width=Math.Floor(w/16)*16;Height=Width*9/16;
            if(p.UseScroll){
                WindowStartupLocation=WindowStartupLocation.Manual;Left=0;Top=0;
                Width=SystemParameters.PrimaryScreenWidth;Height=SystemParameters.PrimaryScreenHeight;
                WindowState=WindowState.Maximized;
            }
            duration=p.Duration>0?p.Duration:4800;
            var box=new Grid{ClipToBounds=true};
            film=new CanvasArt{Painter=painter};
            box.Children.Add(film);
            actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,
                VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,28,28,0),Opacity=0,IsHitTestVisible=false};
            if(!preview)actions.Children.Add(Overlay("换肤  F2",()=>Finish(true,false)));
            actions.Children.Add(Overlay(preview?"结束预览  Esc":"跳过  Esc",()=>Finish(false,false)));
            box.Children.Add(actions);Content=box;
            MouseMove+=(s,e)=>{var pos=e.GetPosition(box);actions.IsHitTestVisible=pos.Y<106&&pos.X>ActualWidth-280;actions.Opacity=actions.IsHitTestVisible?1:0;};
            MouseLeave+=(s,e)=>{actions.Opacity=0;actions.IsHitTestVisible=false;};
            MouseLeftButtonUp+=(s,e)=>{if(!e.Handled&&!actions.IsMouseOver)Finish(false,false);};
            PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.F2&&!preview){e.Handled=true;Finish(true,false);}
                else if(e.Key==Key.Tab){actions.Opacity=1;actions.IsHitTestVisible=true;}
                else if(e.Key==Key.Escape||((e.Key==Key.Space||e.Key==Key.Enter)&&!actions.IsKeyboardFocusWithin)){e.Handled=true;Finish(false,false);}
            };
            ContentRendered+=Start;
            Closing+=(s,e)=>{if(!done)CancelLaunch=true;Stop();};
        }
        Button Overlay(string name,Action press){
            var b=UI.Button(name,113,34,"#E6F3E9","#CE122527","#637B72",press);
            b.FontSize=13;b.Margin=new Thickness(3,0,0,0);return b;
        }
        void Start(object s,EventArgs e){
            if(done||clock.IsRunning)return;
            clock.Start();CompositionTarget.Rendering+=Tick;
            failsafe.Interval=TimeSpan.FromMilliseconds(duration+700);failsafe.Tick+=(o,a)=>Finish(false,false);failsafe.Start();
        }
        void Tick(object s,EventArgs e){
            double f=clock.Elapsed.TotalMilliseconds/duration;
            if(f>=1){Finish(false,false);return;}
            film.Phase=f;film.InvalidateVisual();
        }
        void Stop(){CompositionTarget.Rendering-=Tick;failsafe.Stop();clock.Stop();}
        internal void Finish(bool edit,bool cancel){
            if(done)return;
            SettingsRequested=edit;CancelLaunch=cancel;done=true;Stop();
            Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(Close));
        }
    }
}
