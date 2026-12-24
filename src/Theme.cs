using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Web.Script.Serialization;

namespace JianLai {
    using Map = Dictionary<string,object>;
    internal static class Store {
        public static string DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JianLaiCodex");
        public static string PreferenceFile {get {return Path.Combine(DirectoryPath,"preferences.json");}}
        public static string BackupFile {get {return Path.Combine(DirectoryPath,"original-appearance.json");}}
        public static string ConfigHome {
            get {
                string s=Environment.GetEnvironmentVariable("CODEX_HOME");
                return Path.GetFullPath(String.IsNullOrWhiteSpace(s)? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex") : s);
            }
        }
        public static string Encode(object value) {return new JavaScriptSerializer{MaxJsonLength=16*1024*1024}.Serialize(value);}
        public static T Decode<T>(string s) {return new JavaScriptSerializer{MaxJsonLength=16*1024*1024}.Deserialize<T>(s);}
        public static T Read<T>(string path) {return Decode<T>(File.ReadAllText(path,Encoding.UTF8));}
        public static object Value(Map d,string key){object v;return d!=null&&d.TryGetValue(key,out v)?v:null;}
        public static Map Object(Map d,string key){return Value(d,key) as Map??new Map();}
        public static bool Equal(object a,object b){
            if(a==null||b==null)return a==b;
            Map x=a as Map,y=b as Map;
            if(x!=null&&y!=null) return x.Count==y.Count && x.All(p=>y.ContainsKey(p.Key)&&Equal(p.Value,y[p.Key]));
            return Encode(a)==Encode(b);
        }
        public static void Save(string path,object value){
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try {
                File.WriteAllText(tmp,Encode(value),new UTF8Encoding(false));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            } finally {if(File.Exists(tmp))File.Delete(tmp);}
        }
    }

    internal sealed class Scene {
        public readonly string Id,Name,Season,Motto,Accent,Surface,Ink,Code,Add,Remove,Skill,Mark;
        public readonly bool Light;
        public readonly int Contrast;
        public Scene(string id,string name,string season,string motto,bool light,string accent,string surface,string ink,string code,string add,string remove,string skill,string mark,int contrast){
            Id=id; Name=name; Season=season; Motto=motto; Light=light; Accent=accent; Surface=surface; Ink=ink;
            Code=code; Add=add; Remove=remove; Skill=skill; Mark=mark; Contrast=contrast;
        }
        public string Variant {get{return Light?"light":"dark";}}
        public string Prefix {get{return Light?"appearanceLight":"appearanceDark";}}
        public string Caption {get{return Name+" · "+Season;}}
        public string[] Codes {get{return Light?new[]{"github","codex","one","catppuccin","gruvbox","solarized","rose-pine"}:new[]{"night-owl","gruvbox","codex","nord","tokyo-night","github","catppuccin","one","rose-pine"};}}
        public static readonly Scene[] All = {
            // Keep the normal light/dark values so first launch does not opt into high contrast.
            new Scene("moon","落魄山","月下","一剑乘风过万山",false,"#68D9BD","#0C2023","#E3F1EB","night-owl","#7AD9AC","#FF8D85","#F0C584","#E8C98F",60),
            new Scene("snow","剑气长城","飞雪","剑光一线雪千重",true,"#A6332F","#F5F1E9","#272D33","github","#176847","#AC3133","#755414","#9B3732",45)
        };
    }

    public sealed class CustomStyle {
        public string Accent{get;set;} public string Surface{get;set;} public string Ink{get;set;}
        public string Code{get;set;} public string Picture{get;set;}
        internal static CustomStyle From(Scene s){return new CustomStyle{Accent=s.Accent,Surface=s.Surface,Ink=s.Ink,Code=s.Code,Picture=""};}
        internal static bool ColorValid(string s){return s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,@"\A#[0-9A-Fa-f]{6}\z");}
        internal static double Luma(string s){
            double l=0; double[] w={0.2126,0.7152,0.0722};
            for(int i=0;i<3;i++){double c=Convert.ToByte(s.Substring(i*2+1,2),16)/255.0;
              l+=w[i]*(c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4));}
            return l;
        }
        internal static double Ratio(string a,string b){double x=Luma(a)+.05,y=Luma(b)+.05;return Math.Max(x,y)/Math.Min(x,y);}
        internal void Check(Scene s){
            if(!ColorValid(Accent)||!ColorValid(Surface)||!ColorValid(Ink))throw new InvalidOperationException("请用六位十六进制颜色，例如 #68D9BD。");
            if(!s.Codes.Contains(Code))throw new InvalidOperationException("请重新选择代码配色。");
            if(Ratio(Ink,Surface)<4.5 || (Luma(Ink)<Luma(Surface))!=s.Light)
                throw new InvalidOperationException(s.Light?"请给浅色画卷选浅底和深色文字，保持可读。":"请给深色画卷选深底和浅色文字，保持可读。");
            if(Ratio(Accent,Surface)<2.5)throw new InvalidOperationException("强调色与背景太接近，请换一个颜色。");
        }
        internal Map Theme(Scene s,Map oldFonts,bool share){
            Check(s);
            Map fonts=oldFonts==null?new Map():new Map(oldFonts);
            if(share){if(!fonts.ContainsKey("ui"))fonts["ui"]=null;if(!fonts.ContainsKey("code"))fonts["code"]=null;}
            return new Map{{"accent",Accent},{"accentSource","custom"},{"contrast",s.Contrast},{"fonts",fonts},{"ink",Ink},{"opaqueWindows",true},
                {"semanticColors",new Map{{"diffAdded",s.Add},{"diffRemoved",s.Remove},{"skill",s.Skill}}},{"surface",Surface}};
        }
        internal string Share(Scene s) {
            return "codex-theme-v1:"+Store.Encode(new Map{{"codeThemeId",Code},{"theme",Theme(s,null,true)},{"variant",s.Variant}});
        }
    }
    public sealed class Preferences {
        public int Index {get;set;} public int Duration {get;set;} public CustomStyle[] Styles {get;set;}
        public int SkinMode {get;set;}
        public int Density {get;set;}
        public bool Calligraphy {get;set;}
        public int SnowLevel{get;set;}
        public int SwordRate{get;set;}
        public bool UseScroll{get;set;}
        public int MistLevel{get;set;}
        public int QiRate{get;set;}
        public int CenterTint{get;set;}
        public bool CenterStill{get;set;}
        internal int AirLevel {get{return UseScroll?MistLevel:SnowLevel;}}
        internal int EventRate {get{return UseScroll?QiRate:SwordRate;}}
        internal string ArtName{get{return UseScroll?"山河 · 倒影":Scene.Caption;}}
        public Preferences(){SkinMode=1;Density=48;Calligraphy=true;SnowLevel=2;SwordRate=1;MistLevel=2;QiRate=1;CenterTint=6;}
        internal static readonly int[] Times={0,2600,4800,7200};
        internal Scene Scene{get{return Scene.All[Index];}}
        internal CustomStyle Style{get{return Styles[Index];}}
        internal static Preferences Default(){return new Preferences{Index=0,Duration=4800,Styles=Scene.All.Select(s=>CustomStyle.From(s)).ToArray()};}
        internal Preferences Clone(){return Store.Decode<Preferences>(Store.Encode(this));}
        internal static Preferences Load(){
            try{
                var p=Store.Read<Preferences>(Store.PreferenceFile);
                // Read profiles from the earlier three-scene edition without losing either retained palette.
                if(p!=null&&p.Styles!=null&&p.Styles.Length==3){
                    p.Styles=p.Styles.Take(Scene.All.Length).ToArray();
                    if(p.Index==2)p.Index=0;
                }
                if(p==null||p.Index<0||p.Index>=Scene.All.Length||!Times.Contains(p.Duration)||p.Styles==null||p.Styles.Length!=Scene.All.Length)return Default();
                if(p.SkinMode<0||p.SkinMode>2)p.SkinMode=1;
                if(p.SnowLevel<0||p.SnowLevel>3)p.SnowLevel=2;
                if(p.SwordRate<0||p.SwordRate>2)p.SwordRate=1;
                if(p.MistLevel<0||p.MistLevel>3)p.MistLevel=2;
                if(p.QiRate<0||p.QiRate>2)p.QiRate=1;
                if(p.CenterTint<0||p.CenterTint>12)p.CenterTint=6;
                p.Density=Math.Max(0,Math.Min(85,p.Density));
                for(int i=0;i<p.Styles.Length;i++){
                    try { p.Styles[i].Check(Scene.All[i]); }
                    catch {p.Styles[i]=CustomStyle.From(Scene.All[i]);}
                }
                return p;
            }catch {return Default();}
        }
        internal void Save(){Store.Save(Store.PreferenceFile,this);}
    }
}
