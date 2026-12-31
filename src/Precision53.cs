using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 bool pose53;
 bool avoidFloral53;
 string key53="";
 int suggested53;
 // Prefer one clearly dominant standalone colour, never a ribbon, eye, or gradient.
 static int infer53(Dictionary<string,int> counts){
  if(counts==null||counts.Count==0)return 0;
  var hits=new int[colors28.Length];
  int peak=counts.Values.Max(),mixed=0;
  if(peak<20||peak>10000000)return 0;
  foreach(var row in counts){
   if(row.Value<=0)continue;
   var tag=id6(row.Key.Replace('_',' '));
   if(rx(tag,@"^(?:multicolored|two[- ]tone|gradient|streaked|split[- ]colored|rainbow) hair$|^colored tips$"))mixed=Math.Max(mixed,row.Value);
   int idx=Array.IndexOf(colors28,hue53(tag));
   if(idx>0)hits[idx]=Math.Max(hits[idx],row.Value);
  }
  int best=hits.Max(),second=hits.OrderByDescending(x=>x).Skip(1).First();
  if(mixed>=peak*.32||mixed>=peak*.23&&(best<peak*.85||second>peak*.24))return 0;
  return best>=Math.Max(18,peak*.65)&&best>=second*3?Array.IndexOf(hits,best):0;
 }
 static string hue53(string s){
  var text=id6(s.Replace('_',' '));
  var m=Regex.Match(text,@"^(?:(?:long|short|very|dark|light|straight|wavy|curly|medium|pastel|pale|shiny|soft|bright|silky|flowing|messy|shoulder-length) )*(\w+) hair$");
  if(!m.Success)return "";
  string c=m.Groups[1].Value;
  if(c=="blond"||c=="golden")c="blonde";
  if(c=="grey")c="gray";
  if(c=="lavender")c="purple";
  if(c=="blonde"&&text.Contains("pale "))c="pale blonde";
  if(c=="blue"&&text.Contains("light "))c="light blue";
  return colors28.Contains(c)||c=="aqua"?c:"";
 }
 int metadata53(){
  if(!File.Exists(modelFile))return 0;
  try{
   var f=new FileInfo(modelFile);var key=f.FullName+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks;
   if(key53==key)return suggested53;
   key53=key;suggested53=0;avoidFloral53=false;
   // Only inspect metadata in the selected local weight file. Do not scan other roles.
   using(var h=new BinaryReader(File.OpenRead(modelFile))){
    long n=h.ReadInt64();if(n<2||n>16000000||n>f.Length-8)return 0;
    var head=J().Deserialize<D>(Encoding.UTF8.GetString(h.ReadBytes((int)n)));
    if(!head.ContainsKey("__metadata__"))return 0;
    var raw=get((D)head["__metadata__"],"ss_tag_frequency");
    if(String.IsNullOrWhiteSpace(raw))return 0;
    var groups=J().Deserialize<D>(raw).Values.OfType<D>().ToArray();
    if(groups.Length!=1)return 0;
    var counts=new Dictionary<string,int>();
    foreach(var kv in groups[0]){int c;if(int.TryParse(Convert.ToString(kv.Value),out c))counts[kv.Key]=c;}
    suggested53=infer53(counts);
    avoidFloral53=suggested53!=0&&counts.Values.Max()>=35&&!counts.Any(x=>floral28(x.Key.Replace('_',' '))&&(x.Value>=.10*counts.Values.Max()||rx(x.Key.Replace('_',' '),@"hair flower|flower hair|lilies in hair")));
   }
  }catch{return 0;}
  return suggested53;
 }
 static bool multi53(string s){
  return rx(s.ToLowerInvariant().Replace('_',' '),@"\b(?:multicolored|two[- ]tone|split[- ]colored|streaked|rainbow|gradient|ombre|dual[- ]tone) hair\b|\bcolored tips\b");
 }
 int fallback53(string tokens){
  if(String.IsNullOrEmpty(modelFile)||multi53(tokens)||split(tokens).Any(t=>hairColor28(t)||hue53(t)!=""||rx(id6(t),@"\b(?:dark|light|teal|violet|yellow|platinum|auburn|ginger|navy|turquoise|gold|mixed|twin[- ]colored) hair\b")))return 0;
  int c=metadata53();
  if(c>0&&owner39==modelFile&&split(ban39).Any(t=>hue53(t)==colors28[c]))return 0;
  return c;
 }
 string guideHair53(int choice){
  var strong=manual6()+","+protectedWords+","+locked83;
  var unmovable=split(strong).Select(hue53).Where(t=>t!="").Distinct().ToArray();
  if(unmovable.Length>1)return "发色冲突 · 核对手填和角色词";
  if(choice>0&&unmovable.Length==1&&unmovable[0]!=colors28[choice])return "手填或锁定优先 · "+unmovable[0];
  if(choice>0)return "指定发色 · "+hairNames28[choice];
  var all=strong+","+active+","+(owner39==modelFile?must39:"");
  if(multi53(all))return "多色发型 · 沿用角色词";
  var found=split(all).Select(hue53).Where(x=>x!="").Distinct().ToArray();
  if(found.Length>1)return "发色冲突 · 请指定发色";
  if(found.Length==1){int k=Array.IndexOf(colors28,found[0]);return "当前发色 · "+(k>0?hairNames28[k]:found[0]);}
  int n=fallback53(all);
  return n==0?"发色未明确 · 可手动选择":"训练词建议 · "+hairNames28[n];
 }
 static bool extraSource53(string s){
  s=id6(s.Replace('_',' '));
  if(rx(s,@"\b(?:background|table|vase|wall|window|garden|cake|bouquet|holding|on the floor)\b"))return false;
  return rx(s,@"\b(?:hair (?:color|colour|decorations?|ornaments?|adornments?|flowers?|clips?|pins?)|(?:flower|floral|lily|lilies|rose|ribbon) (?:hairclips?|hairpins?|headbands?|headdress|in (?:the |her )?hair)|hair (?:decorated|adorned) with|(?:mauve|magenta|turquoise|violet|lilac|navy|platinum|silvery|teal|auburn|light[- ]pink) (?:hair|locks|tresses)|(?:pink|purple|blue|green|silver|red|golden) (?:locks|tresses))\b");
 }
 static int fit53(string path){
  using(var im=Image.FromFile(path)){
   double ratio=im.Width/(double)im.Height;
   return Enumerable.Range(0,sizesRC10.Length).Select(size20).Distinct().OrderBy(i=>{
    var wh=sizesRC10[i].Split('×').Select(int.Parse).ToArray();
    return Math.Round(Math.Abs(Math.Log(ratio*wh[1]/wh[0])),9);
   }).First();
  }
 }
 // Commit a changed source only when Apply succeeds. Manual prompts and role data
 // are independent of the reference's scene, shot, and expression.
 void newSource53(string original,string key){
  anchors26=null;anchorKey26=palette=cacheKey9=cacheRaw9="";
  marks14=null;useColors=false;refEn=new string[15];refZh=new string[15];
  sourceImage=original;appliedKey11=key;
 }
 void swap53(){
  try{
   if(String.IsNullOrEmpty(name)||!File.Exists(modelFile)){library();if(String.IsNullOrEmpty(name)||!File.Exists(modelFile))return;}
   compatible4(false);
   if(locked19.Count!=0||!smart){MessageBox.Show(this,"当前使用原文或锁定提示词。请先在原文直通解除锁定，并确认智能优化已开启。","换角前核对");return;}
   if(regions18.Count!=0){MessageBox.Show(this,"当前还有特写分区词。请先保存方案，再在本地绘图的「分区词」清除旧分区。","换角前核对");return;}
   if(!edit84(this,true,false,true))return;
   render();
   if(fixed26())drawing7(false,true);
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"原图换角");}
 }
}
