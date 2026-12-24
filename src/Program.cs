using System;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

[assembly:AssemblyTitle("剑来 · Codex 主题工坊")]
[assembly:AssemblyProduct("剑来 · Codex 主题工坊")]
[assembly:AssemblyDescription("Codex 双卷山水、飘雪飞剑、桌面配色与国风开场")]
[assembly:AssemblyVersion("2.4.0.0")]
[assembly:AssemblyFileVersion("2.4.0.0")]

namespace JianLai {
    internal static class Program {
        [STAThread] public static int Main(string[] args){
            bool launch=args.Contains("--launch"),preview=args.Contains("--preview");
            bool studio=!launch&&!preview||args.Contains("--settings");
            Application app=null;
            try{
                if(args.Contains("--skin"))return LayerHost.Serve();
                Preferences first=Preferences.Load();
                if(!studio&&Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))studio=true;
                if(!studio&&launch&&!preview&&first.Duration==0){CodexDesktop.Launch();LayerHost.Ensure(first);return 0;}
                // Decode the frozen artwork while WPF creates its main rendering channel.
                var loading=Task.Run(()=>ScenePainter.From(first));
                app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                int tier=System.Windows.Media.RenderCapability.Tier;
                var ready=loading.GetAwaiter().GetResult();
                for(;;){
                    Preferences p=first;
                    if(studio){
                        var w=new Studio(p);app.MainWindow=w;w.ShowDialog();if(!w.LaunchAfter)break;
                        studio=false;preview=false;launch=true;p=first=Preferences.Load();ready=null;
                    }
                    if(p.Duration>0||preview){
                        var intro=new Prologue(p,preview,ready??ScenePainter.From(p));
                        app.MainWindow=intro;intro.ShowDialog();
                        if(intro.SettingsRequested){studio=true;continue;}
                        if(preview||intro.CancelLaunch)break;
                    }
                    if(launch){CodexDesktop.Launch();LayerHost.Ensure(p);}
                    break;
                }
                return 0;
            }catch(Exception e){
                MessageBox.Show(e.GetBaseException().Message,"剑来 · 主题工坊",MessageBoxButton.OK,MessageBoxImage.Warning);return 1;
            }finally{if(app!=null)app.Shutdown();}
        }
    }
}
