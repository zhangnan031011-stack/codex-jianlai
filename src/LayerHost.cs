using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Reflection;
using System.IO;
using Forms=System.Windows.Forms;

namespace JianLai {
    // This window paints only its own surface. It never injects code, reads window text or sends input.
    internal sealed class LayerHost:Window {
        [StructLayout(LayoutKind.Sequential)] struct Bounds{public int Left,Top,Right,Bottom;}
        [StructLayout(LayoutKind.Sequential)] struct XY{public int X,Y;}
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint direction);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Bounds r);
        [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref XY point);
        [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
        [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int flags);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int ht,uint options);
        [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
        [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
        static string StartPath{get{return Assembly.GetExecutingAssembly().Location;}}
        // Use a distinct lock for each Windows logon session.
        const string LockName=@"Local\JianLaiCodex.Paint.v2";
        internal static bool IsRunning(){
            Mutex m; if(!Mutex.TryOpenExisting(LockName,out m))return false;
            m.Dispose();return true;
        }
        internal static void Ensure(Preferences p){
            if(p.SkinMode==0||IsRunning())return;
            // Only the personal installation may attach to a live Codex session.
            if(!String.Equals(Store.DirectoryPath,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JianLaiCodex"),StringComparison.OrdinalIgnoreCase))return;
            string installed=Path.Combine(Store.DirectoryPath,"JianLai.exe");
            string run=File.Exists(installed)&&FileVersionInfo.GetVersionInfo(installed).ProductName=="剑来 · Codex 主题工坊"&&FileVersionInfo.GetVersionInfo(installed).FileMajorPart>=2?installed:StartPath;
            Process.Start(new ProcessStartInfo(run,"--skin"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Path.GetDirectoryName(run)});
        }
        public static int Serve(){
            bool acquired;
            using(var marker=new Mutex(true,LockName,out acquired)){
                if(!acquired)return 0;
                try{
                    var p=Preferences.Load();
                    if(p.SkinMode==0)return 0;
                    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    app.DispatcherUnhandledException+=(sender,e)=>{e.Handled=true;Report("failed",e.Exception.GetType().Name);app.Shutdown(1);};
                    var host=new LayerHost(p);
                    app.MainWindow=host;
                    app.Exit+=(s,e)=>host.Clean();
                    return app.Run();
                }catch(Exception ex){Report("failed",ex.GetType().Name);return 1;}
                finally{marker.ReleaseMutex();}
            }
        }
        static void Report(string state,string note){
            try{Store.Save(Path.Combine(Store.DirectoryPath,"layer-status.json"),new {version=2,build="2.4.0",state=state,detail=note});}catch{}
        }
        public const int WS_EX_TRANSPARENT=0x20,WS_EX_TOOLWINDOW=0x80,WS_EX_NOACTIVATE=0x8000000,WS_EX_LAYERED=0x80000;
        const int ProfileFlags=WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE|WS_EX_LAYERED;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly InkSheet paper=new InkSheet{IsHitTestVisible=false,Focusable=false};
        readonly ChatMotion weather=new ChatMotion(false);
        readonly System.Windows.Controls.Grid surface=new System.Windows.Controls.Grid{ClipToBounds=true,IsHitTestVisible=false,Focusable=false};
        readonly Stopwatch runtime=Stopwatch.StartNew();
        readonly bool[] shortcuts=new bool[4];
        readonly IntPtr self;
        readonly HwndSource source;
        readonly Forms.NotifyIcon tray;
        readonly Forms.ToolStripMenuItem pauseMenu;
        readonly System.Drawing.Icon icon;
        Preferences prefs;
        BitmapSource picture;
        IntPtr observed;
        Process appProcess;
        bool paused,cleaned,keysActive,hasShown,quitting,needsReport,firstFlight;
        long nextConfig,nextAlive,nextOrder,absentSince=-1,foreignUntil;
        uint otherProcess;
        int xPos,yPos,winWidth,winHeight;
        DateTime changed;
        internal LayerHost(Preferences settings){
            Title="剑来 · 聊天山水";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;Background=Brushes.Transparent;Topmost=false;ShowActivated=false;
            ShowInTaskbar=false;Focusable=false;IsHitTestVisible=false;
            paper.CacheMode=new BitmapCache();
            surface.Children.Add(paper);surface.Children.Add(weather);Content=surface;
            Width=2;Height=2;Left=-24000;Top=-24000;
            var interop=new WindowInteropHelper(this);
            self=interop.EnsureHandle();
            SetWindowLong(self,-20,GetWindowLong(self,-20)|ProfileFlags);
            if((GetWindowLong(self,-20)&ProfileFlags)!=ProfileFlags)throw new InvalidOperationException("The painting would receive input.");
            source=HwndSource.FromHwnd(self);source.AddHook(OwnMessages);
            icon=System.Drawing.Icon.ExtractAssociatedIcon(StartPath);
            tray=new Forms.NotifyIcon{Icon=icon,Text="剑来 · 聊天山水",Visible=false};
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("打开主题工坊",null,(s,e)=>OpenPanel());
            menu.Items.Add("试剑   Ctrl + Alt + F7",null,(s,e)=>Trial());
            pauseMenu=new Forms.ToolStripMenuItem("暂时隐藏画面",null,(s,e)=>Toggle());menu.Items.Add(pauseMenu);
            menu.Items.Add("淡一些   −5%",null,(s,e)=>Adjust(-5));
            menu.Items.Add("浓一些   +5%",null,(s,e)=>Adjust(5));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出本次画面层",null,(s,e)=>Quit());
            tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>OpenPanel();
            Reload(settings);
            tray.Visible=true;
            timer.Interval=TimeSpan.FromMilliseconds(65);
            timer.Tick+=(s,e)=>Observe();timer.Start();
            Report("ready","waiting for Codex");
        }
        void OpenPanel(){Process.Start(new ProcessStartInfo(StartPath,"--settings"){UseShellExecute=true});}
        void Reload(Preferences p){
            bool newPicture=prefs==null||p.Index!=prefs.Index||p.UseScroll!=prefs.UseScroll||p.Style.Picture!=prefs.Style.Picture;
            prefs=p;needsReport=true;
            if(newPicture){firstFlight=false;bool missing;picture=Art.Background(prefs,out missing);}
            paper.Refresh(prefs,picture);
            weather.Refresh(prefs);
            changed=File.GetLastWriteTimeUtc(Store.PreferenceFile);
            tray.Text="剑来 · "+prefs.ArtName+"  "+prefs.Density+"%";
        }
        void Toggle(){
            paused=!paused;pauseMenu.Text=paused?"继续显示画面":"暂时隐藏画面";Observe();
        }
        void Trial(){
            if(paused||prefs.Density==0)return;
            weather.TrySword();Observe();
        }
        void Adjust(int step){
            try{
                var p=Preferences.Load();if(p.SkinMode==0){Quit();return;}
                p.Density=Math.Max(0,Math.Min(85,p.Density+step));p.Save();
                paused=false;pauseMenu.Text="暂时隐藏画面";Reload(p);Observe();
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        IntPtr OwnMessages(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled){
            if(msg==0x84){handled=true;return new IntPtr(-1);} // HTTRANSPARENT
            if(msg==0x21){handled=true;return new IntPtr(3);} // MA_NOACTIVATE
            if(msg==0x312&&keysActive&&observed==GetForegroundWindow()){
                int id=wParam.ToInt32()-481;
                if(id>=0&&id<shortcuts.Length&&shortcuts[id]){
                    handled=true;if(id==0)Toggle();else if(id==3)Trial();else Adjust(id==1?-5:5);
                }
            }
            return IntPtr.Zero;
        }
        void Hotkeys(bool on){
            if(on==keysActive)return;
            keysActive=on;
            for(int i=0;i<shortcuts.Length;i++){
                if(on)shortcuts[i]=RegisterHotKey(self,481+i,0x4003,(uint)(i==3?0x76:0x77+i));
                else if(shortcuts[i]){UnregisterHotKey(self,481+i);shortcuts[i]=false;}
            }
        }
        static bool IsDesktop(Process candidate){
            try{
                if(candidate.HasExited)return false;
                var name=candidate.ProcessName;
                if(!String.Equals(name,"ChatGPT",StringComparison.OrdinalIgnoreCase)&&!String.Equals(name,"Codex",StringComparison.OrdinalIgnoreCase))return false;
                var file=candidate.MainModule.FileName;
                var dir=Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(file)));
                return dir.StartsWith("OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)&&dir.EndsWith("__2p2nqsd0c76g0",StringComparison.OrdinalIgnoreCase)
                    &&file.EndsWith(@"\app\"+name+".exe",StringComparison.OrdinalIgnoreCase);
            }catch{return false;}
        }
        bool Target(IntPtr window){
            if(window==IntPtr.Zero||window==self||IsIconic(window)||!IsWindowVisible(window))return false;
            uint id;if(GetWindowThreadProcessId(window,out id)==0)return false;
            try{
                if(appProcess!=null&&!appProcess.HasExited&&id==(uint)appProcess.Id)return true;
                if(id==otherProcess&&runtime.ElapsedMilliseconds<foreignUntil)return false;
                // Match only this foreground ID against the signed app's expected package path.
                var candidate=Process.GetProcessById((int)id);
                if(IsDesktop(candidate)){
                    if(appProcess!=null)appProcess.Dispose();
                    appProcess=candidate;return true;
                }
                candidate.Dispose();
                otherProcess=id;foreignUntil=runtime.ElapsedMilliseconds+3000;return false;
            }catch{return false;}
        }
        bool Alive(){
            try{if(appProcess!=null&&!appProcess.HasExited)return true;}catch{}
            bool any=false;
            foreach(var proc in Process.GetProcessesByName("ChatGPT")){
                using(proc){if(!any&&IsDesktop(proc))any=true;}
            }
            return any;
        }
        void Conceal(bool unbind){
            if(unbind){Hotkeys(false);observed=IntPtr.Zero;}
            if(IsVisible){
                Hide();
                SetWindowPos(self,new IntPtr(-2),0,0,0,0,0x10|0x01|0x02|0x200);
                Report(unbind?"background":"hidden",unbind?"waiting for foreground":"paused or zero opacity");
            }
            needsReport=true;
        }
        // A click in a panel can raise the client without changing its position.
        // Normal HWND_TOP may be placed behind the active window by Windows.
        // Keep only our non-interactive painting in the top band while active.
        bool ClientRaised(IntPtr client){
            var above=self;
            for(int i=0;i<256;i++){
                above=GetWindow(above,3); // GW_HWNDPREV
                if(above==IntPtr.Zero||above==self)return false;
                if(above==client)return true;
            }
            return false;
        }
        internal void Observe(){
            if(quitting)return;
            long now=runtime.ElapsedMilliseconds;
            if(now>=nextConfig){
                nextConfig=now+390;
                try{
                    if(changed!=File.GetLastWriteTimeUtc(Store.PreferenceFile)){
                        if(!File.Exists(Store.PreferenceFile)){Quit();return;}
                        var p=Store.Read<Preferences>(Store.PreferenceFile);
                        if(p.SkinMode==0){Quit();return;}
                        Reload(Preferences.Load());paused=false;pauseMenu.Text="暂时隐藏画面";
                    }
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            if(now>=nextAlive){
                nextAlive=now+1800;
                if(Alive())absentSince=-1;
                else if(absentSince<0)absentSince=now;
                else if(now-absentSince>(hasShown?6000:45000)){Quit();return;}
            }
            IntPtr current=GetForegroundWindow();
            Bounds r;XY loc=new XY();
            if(!Target(current)||!GetClientRect(current,out r)||!ClientToScreen(current,ref loc)||r.Right<480||r.Bottom<320){
                Conceal(true);return;
            }
            bool swapped=current!=observed;
            observed=current;Hotkeys(true);
            if(paused||prefs.Density==0){Conceal(false);return;}
            // Visibility of the client is the only automatic pause. Keyboard and mouse activity never freeze the scene.
            int x=loc.X+1,y=loc.Y+1,w=r.Right-2,h=r.Bottom-2;
            bool place=!IsVisible||swapped||xPos!=x||yPos!=y||winWidth!=w||winHeight!=h;
            if(!place&&now>=nextOrder){
                nextOrder=now+180;
                place=ClientRaised(current)||(GetWindowLong(self,-20)&8)==0;
            }
            if(place){
                if(!IsVisible){
                    Show();int after=GetWindowLong(self,-20);
                    if((after&ProfileFlags)!=ProfileFlags){
                        SetWindowLong(self,-20,after|ProfileFlags);
                        if((GetWindowLong(self,-20)&ProfileFlags)!=ProfileFlags){Quit();return;}
                    }
                }
                if(GetForegroundWindow()!=current){Conceal(true);return;}
                xPos=x;yPos=y;winWidth=w;winHeight=h;
                // HWND_TOPMOST, SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOOWNERZORDER.
                // This only moves this process's own hit-transparent surface.
                if(!SetWindowPos(self,new IntPtr(-1),x,y,w,h,0x10|0x40|0x200)){Conceal(true);return;}
                if(GetForegroundWindow()!=current){Conceal(true);return;}
                if(!hasShown||swapped)needsReport=true;
                hasShown=true;
            }
            if(!firstFlight&&weather.Flights>0&&weather.FrameCount>6){firstFlight=true;needsReport=true;}
            if(needsReport&&IsWindowVisible(self)&&(GetWindowLong(self,-20)&(ProfileFlags|8))==(ProfileFlags|8)&&!ClientRaised(current)&&paper.ActualWidth>1&&paper.ActualHeight>1&&paper.Painted&&
                (prefs.AirLevel==0||weather.FrameCount>1)){
                needsReport=false;
                Report("displayed","painted above foreground, click-through, "+w+" x "+h+", "+(prefs.UseScroll?"scroll":prefs.Scene.Id)+" "+prefs.Density+"%, mode "+prefs.SkinMode+
                    (prefs.UseScroll?", center "+prefs.CenterTint+"%, mist ":", snow ")+prefs.AirLevel+", rate "+prefs.EventRate+", running "+weather.Playing+", paint frames "+weather.FrameCount+", events "+weather.Flights+", keys "+String.Join(",",shortcuts));
            }
        }
        internal void Quit(){
            if(quitting)return;quitting=true;Clean();Application.Current.Shutdown();
        }
        void Clean(){
            if(cleaned)return;cleaned=true;timer.Stop();weather.Suspend();Hotkeys(false);
            if(source!=null)source.RemoveHook(OwnMessages);
            if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}
            if(icon!=null)icon.Dispose();if(appProcess!=null)appProcess.Dispose();
            Report("stopped","normal");
        }
    }
}
