using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace JianLai {
    using Map=Dictionary<string,object>;

    // Only these five desktop appearance keys are eligible for reading into a backup or writing.
    internal sealed class AppearanceFile {
        public static readonly string[] Keys={"appearanceTheme","appearanceDarkChromeTheme","appearanceDarkCodeThemeId","appearanceLightChromeTheme","appearanceLightCodeThemeId"};
        public Map Values=new Map();
        public string Version,Path;
        public Map Effective=new Map();
        // Some Codex builds return raw TOML numbers wrapped in the user layer only.
        static object Normalize(object o){
            var m=o as Map;if(m==null)return o;
            int number;
            if(m.Count==1 && Int32.TryParse(Store.Value(m,"$serde_json::private::Number") as string,out number))return number;
            return m.ToDictionary(p=>p.Key,p=>Normalize(p.Value));
        }
        public static Map Filter(Map source){return Keys.Where(k=>source.ContainsKey(k)).ToDictionary(k=>k,k=>Normalize(source[k]));}
        public static AppearanceFile Read(Map r) {
            var layers=Store.Value(r,"layers") as IEnumerable;
            if(layers!=null) foreach(object item in layers){
                Map layer=item as Map, name=Store.Object(layer,"name");
                if((string)Store.Value(name,"type")!="user")continue;
                string path=Store.Value(name,"file") as string, version=Store.Value(layer,"version") as string;
                if(String.IsNullOrEmpty(version)||String.IsNullOrEmpty(path)|| !String.Equals(System.IO.Path.GetFullPath(path),System.IO.Path.Combine(Store.ConfigHome,"config.toml"),StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("当前 Codex 配置路径或版本不匹配，未修改。");
                return new AppearanceFile{
                    Path=path,Version=version,Values=Filter(Store.Object(Store.Object(layer,"config"),"desktop")),
                    Effective=Filter(Store.Object(Store.Object(r,"config"),"desktop"))
                };
            }
            throw new InvalidOperationException("找不到 Codex 用户配置。请先运行一次原版桌面应用。");
        }
    }

    // Uses the installed Codex app server's configuration API. No thread or model requests.
    internal sealed class SettingsClient:IDisposable {
        readonly Process process;int id=0;
        public static string Locate(){
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenAI","Codex","bin");
            if(Directory.Exists(root)){
                string path=Directory.GetDirectories(root).Select(d=>Path.Combine(d,"codex.exe")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                if(path!=null)return path;
            }
            throw new FileNotFoundException("未找到桌面版的 codex.exe。可用「复制主题」在外观设置中导入。");
        }
        public SettingsClient(){
            Directory.CreateDirectory(Store.DirectoryPath);
            string exe=Locate();
            var info=new ProcessStartInfo(exe,"app-server --stdio"){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Store.DirectoryPath,
                RedirectStandardInput=true, RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=new UTF8Encoding(false),StandardErrorEncoding=new UTF8Encoding(false)};
            info.EnvironmentVariables["CODEX_HOME"]=Store.ConfigHome;
            process=Process.Start(info);
            try{
                process.ErrorDataReceived+=(s,e)=>{};process.BeginErrorReadLine();
                Call("initialize",new {clientInfo=new {name="jianlai-theme",title="Jianlai theme",version="2.3.1"},capabilities=new {experimentalApi=true}});
                Write(new {method="initialized",@params=new {}});
            } catch {Dispose();throw;}
        }
        void Write(object req){
            var bytes=Encoding.UTF8.GetBytes(Store.Encode(req)+"\n");
            var o=process.StandardInput.BaseStream; o.Write(bytes,0,bytes.Length);o.Flush();
        }
        Map Call(string method,object args) {
            int request=++id;
            Write(new {id=request,method=method,@params=args});
            var watch=Stopwatch.StartNew();
            while(true){
                var task=process.StandardOutput.ReadLineAsync();
                if(!task.Wait(Math.Max(1,12000-(int)watch.ElapsedMilliseconds)))throw new TimeoutException("Codex 读取配置超时。请稍后重试。");
                var line=task.Result;
                if(line==null)throw new IOException("Codex 配置服务已退出。请检查原应用能否启动。");
                if(String.IsNullOrWhiteSpace(line))continue;
                var reply=Store.Decode<Map>(line);
                if(!Object.Equals(Store.Value(reply,"id"),request))continue;
                if(reply.ContainsKey("error"))throw new InvalidOperationException(method=="config/batchWrite"?
                    "Codex 没有接受写入。配置可能刚被改动，请稍后重试。":"无法读取 Codex 配置，请检查 config.toml。");
                return Store.Object(reply,"result");
            }
        }
        public AppearanceFile Read(){return AppearanceFile.Read(Call("config/read",new {includeLayers=true,cwd=(string)null}));}
        public AppearanceFile Change(AppearanceFile prior,Map patch) {
            if(patch.Keys.Except(AppearanceFile.Keys).Any())throw new InvalidOperationException("检测到无关设置，已停止。");
            var edits=patch.Where(p=>!Store.Equal(Store.Value(prior.Values,p.Key),p.Value))
                .Select(p=>new {keyPath="desktop."+p.Key,mergeStrategy="replace",value=p.Value}).ToArray();
            if(edits.Length>0){
                var result=Call("config/batchWrite",new {edits=edits,expectedVersion=prior.Version,filePath=prior.Path,reloadUserConfig=true});
                string status=(string)Store.Value(result,"status");
                if(status!="ok"&&status!="okOverridden")throw new InvalidOperationException("Codex 保存未成功，请重试。");
            }
            var check=Read();
            foreach(var pair in patch){
                if(!Store.Equal(pair.Value,Store.Value(check.Values,pair.Key)))
                    throw new IOException("外观写入后的校验未通过。原外观备份已保留。");
                if(pair.Value!=null&&!Store.Equal(pair.Value,Store.Value(check.Effective,pair.Key)))
                    throw new IOException("当前外观受上层配置管理。可还原原外观，或复制主题导入。");
            }
            return check;
        }
        public void Dispose(){
            if(process==null)return;
            try{process.StandardInput.Close(); if(!process.WaitForExit(1600))process.Kill();}catch{}finally{process.Dispose();}
        }
    }

    public sealed class AppearanceBackup {
        public string Path{get;set;}
        public Map Original{get;set;}
        public Map Applied{get;set;}
        internal static AppearanceBackup Load(string path) {
            if(!File.Exists(Store.BackupFile))return new AppearanceBackup{Path=path,Original=new Map(),Applied=new Map()};
            var b=Store.Read<AppearanceBackup>(Store.BackupFile);
            if(b==null||b.Original==null||b.Applied==null||b.Applied.Keys.Except(AppearanceFile.Keys).Any()||
                b.Original.Keys.Except(AppearanceFile.Keys).Any()||!String.Equals(b.Path,path,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("原外观备份与当前配置不匹配。已取消操作。");
            return b;
        }
        internal void Save(){Store.Save(Store.BackupFile,this);}
    }
    internal static class Themes {
        internal static bool HasBackup {get{return File.Exists(Store.BackupFile);}}
        // A first launch of desktop may canonicalize the old 1.x/2.0.0 theme's contrast.
        // Treat just that specific normalization as the same theme. Preserve other user edits.
        internal static bool MatchesApplied(string key,object current,object applied){
            if(Store.Equal(current,applied))return true;
            bool dark=key=="appearanceDarkChromeTheme";
            if(!dark&&key!="appearanceLightChromeTheme")return false;
            Map before=applied as Map,after=current as Map;
            if(before==null||after==null)return false;
            object old=Store.Value(before,"contrast");
            if(dark?!Object.Equals(old,63)&&!Object.Equals(old,61):!Object.Equals(old,52))return false;
            var normalized=new Map(before);normalized["contrast"]=dark?60:45;
            return Store.Equal(after,normalized);
        }
        static T Exclusive<T>(Func<T> action) {
            using(var gate=new Mutex(false,@"Local\JianLaiCodex.Appearance.1")){
                bool held=false;
                try {
                    try{held=gate.WaitOne(1000);}catch(AbandonedMutexException){held=true;}
                    if(!held)throw new IOException("另一窗口正在换肤，请稍后重试。");
                    return action();
                }finally{if(held)gate.ReleaseMutex();}
            }
        }
        public static void Apply(Preferences p){
            p.Style.Check(p.Scene);
            Exclusive(delegate {
                using(var rpc=new SettingsClient()){
                    var now=rpc.Read();var snap=AppearanceBackup.Load(now.Path);
                    var key=p.Scene.Prefix+"ChromeTheme";
                    var patch=new Map{
                        {"appearanceTheme",p.Scene.Variant},
                        {key,p.Style.Theme(p.Scene,Store.Object(Store.Object(now.Values,key),"fonts"),false)},
                        {p.Scene.Prefix+"CodeThemeId",p.Style.Code}};
                    foreach(var item in patch){
                        object current=Store.Value(now.Values,item.Key);
                        // Keep later manual theme changes as the new baseline for the next restore.
                        if(!snap.Original.ContainsKey(item.Key)||!MatchesApplied(item.Key,current,Store.Value(snap.Applied,item.Key)))
                            snap.Original[item.Key]=current;
                        snap.Applied[item.Key]=item.Value;
                    }
                    snap.Save();
                    rpc.Change(now,patch);
                    p.Save();
                    return true;
                }
            });
        }
        public static int Restore() {
            return Exclusive(delegate {
                int skipped=0;
                if(HasBackup)using(var rpc=new SettingsClient()){
                    var now=rpc.Read();
                    var snap=AppearanceBackup.Load(now.Path);
                    var patch=new Map();
                    foreach(var item in snap.Original){
                        object current=Store.Value(now.Values,item.Key);
                        if(MatchesApplied(item.Key,current,Store.Value(snap.Applied,item.Key)))patch[item.Key]=item.Value;
                        else if(!Store.Equal(current,item.Value))skipped++;
                    }
                    rpc.Change(now,patch);
                    File.Delete(Store.BackupFile);
                }
                var p=Preferences.Load();p.Duration=0;p.SkinMode=0;p.Save();
                return skipped;
            });
        }
    }
}
