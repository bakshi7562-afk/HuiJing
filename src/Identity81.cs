using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Studio {
 static string key81(string s){
  return Regex.Replace(id6(s).Replace(@"\(","(").Replace(@"\)",")"),@"\s*\(\s*","(").Replace(" )",")");
 }
 static string[] tokens81(string s){
  return Regex.Split(s.ToLowerInvariant(),@"[^\p{L}0-9]+").Where(x=>x!="").ToArray();
 }
 static bool legacyMatch19(Model m,string t){
  string k=key81(t),stem=k.Split('(')[0].Trim();
  var parts=stem.Split(':');var words=tokens81(parts[0]);
  if(words.Length==0||words.Sum(x=>x.Length)<3||parts.Length>2||
   words.Any(x=>Regex.IsMatch(x,@"^(\d+(girl|boy)s?|solo|style|hair|eyes|dress|lora|sdxl|illustrious|character|outfit|model|anime|background|smile|standing|sitting|looking|hat|ribbon|white|black|blue|long|short|blonde|breasts|girl|twintails|bangs|jewelry|earrings)$")))return false;
  var file=tokens81(m.ToString());var title=tokens81(m.title.Split('(')[0]);
  if(!words.All(file.Contains)&&!words.All(title.Contains))return false;
  if(parts.Length==2){
   string v=parts[1].Trim();
   return v.Length>=3&&(file.Contains(v)||title.Contains(v)||file.Contains("peach")&&v=="taoyaozhuozhuo"||title.Contains("tyzz")&&v=="taoyaozhuozhuo");
  }
  return k.Contains("(")||k.Contains("_")||words.Length==file.Length&&words.All(file.Contains)||title.Contains(stem)&&file.Contains(stem);
 }
 static string key19(string s){return Regex.Replace(key81(s),@"[\s_]+","").Trim();}
 static bool match81(Model m,string t){
  if(string.IsNullOrWhiteSpace(t)||t.Length>90||Regex.IsMatch(t,@"(?i)\b(?:cosplay|costume|outfit|style|ignore|prompt|lora|instructions?)\b|[<>|\r\n]"))return false;
  if(legacyMatch19(m,t))return true;
  string k=key19(t).Split('(')[0];
  if(k.Contains(":")||!Regex.IsMatch(k,@"^[a-z][a-z0-9]{2,48}$"))return false;
  var parts=tokens81(m.ToString());
  if(parts.Length<2||!new[]{"wuwa","hsr","endfield","genshin","bangdream"}.Contains(parts[0]))return false;
  string id=parts[1],series=parts[0];
  if(id.Length<3||Regex.IsMatch(id,@"^(?:style|solo|eyes|hair|girl|dress|long|blue|white|black|pose|background|model|anime|outfit)$"))return false;
  return k==id||k==series+id||k==id+series||Regex.IsMatch(k,"^"+Regex.Escape(id)+@"v[0-9]{1,3}$");
 }
 static int frequency19(Dictionary<string,int> counts,string word){
  return counts.Where(p=>key19(p.Key)==key19(word)).Select(p=>p.Value).DefaultIfEmpty(0).Max();
 }
 static string[] inferred81(Model m){
  var choices=m.tags.Concat(m.workflow19.Keys).Where(t=>match81(m,t)).GroupBy(key19)
   .Select(g=>g.First()).Select(t=>new{word=t,f=frequency19(m.freq,t),w=frequency19(m.workflow19,t),h=frequency19(m.history19,t)})
   .Where(x=>x.f>0||x.w>0||m.freq.Count==0&&m.tags.Contains(x.word)).ToArray();
  var picked=new List<string>();var evidence=new List<string>();
  foreach(var group in choices.GroupBy(x=>key81(x.word).Split('(')[0].Contains(":")).OrderBy(g=>g.Key)){
   var best=group.OrderByDescending(x=>x.w>0).ThenByDescending(x=>x.h>0).ThenByDescending(x=>x.f)
                 .ThenByDescending(x=>x.w).ThenByDescending(x=>x.h).ThenByDescending(x=>x.word.Contains("(")).First();
   if(best.f<2&&best.w==0&&best.h==0&&m.freq.Values.DefaultIfEmpty().Max()>20)continue;
   picked.Add(best.word);
   if(best.w>0)evidence.Add("工作流 "+best.w);
   if(best.f>0)evidence.Add("训练 "+best.f);
   if(best.h>0)evidence.Add("历史 "+best.h);
  }
  m.basis19=picked.Count==0?"未识别身份词":string.Join(" · ",evidence.DefaultIfEmpty("训练标签"))+" · 请核对";
  return picked.ToArray();
 }
 static void attachWorkflows19(List<Model> models){
  string folder=home+@"\user\default\workflows",prefix=home+@"\models\loras\";
  if(!Directory.Exists(folder)||!models.Any(x=>x.path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)))return;
  try{
   var map=J().Deserialize<Dictionary<string,Dictionary<string,int>>>(history81(folder,true));
   foreach(var m in models.Where(x=>x.path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))){
    Dictionary<string,int> table;
    if(map.TryGetValue(m.path.Substring(prefix.Length).ToLowerInvariant(),out table))m.workflow19=table;
   }
  }catch(Exception){foreach(var m in models)m.note+="工作流未读取 · ";}
 }
 static string draft81(Model m,string prior){
  if(!string.IsNullOrWhiteSpace(prior)){m.basis19="已保存";return prior;}
  if(!string.IsNullOrWhiteSpace(m.trigger)){m.basis19="模型声明";return m.trigger;}
  return string.Join(", ",inferred81(m));
 }
 static bool hair81(string x){return Regex.IsMatch(norm(x),@"^hair (ornament|ribbon|rings?|flower|clip|pin)$");}
 static string role81(string[] a,int mode){
  var values=split(string.Join(",",a.Take(3-mode))).ToList();
  if(mode==1)values.AddRange(split(a[2]).Where(hair81));
  return string.Join(", ",values.GroupBy(key81).Select(g=>g.First()));
 }
 bool interaction81(){
 string scene=string.Join(", ",split(refs).Where(t=>!Regex.IsMatch(t,@"(?i)^\s*(no|without|not|none|absent)\b|\b(not visible|not present|absent)\b")));
 return Regex.IsMatch(scene,@"\b(pointing|reaching|gripping|holding|playing|touching|writing|reading|viewer.s hand|pov hand)\b",RegexOptions.IgnoreCase)&&Regex.IsMatch(scene,@"\b(tray|tongs|foreground|display case|keyboard|piano|guitar|book|cup|pen|handing|passing|receiving)\b",RegexOptions.IgnoreCase);}
 static string history81(string root,bool workflows=false){
  string script=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".py");
  try{
   using(var r=typeof(Studio).Assembly.GetManifestResourceStream("history81"))using(var f=File.Create(script))r.CopyTo(f);
   var start=new ProcessStartInfo(python20,"-I -B \""+script+"\" \""+root+"\""+(workflows?" --workflows":"")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=System.Text.Encoding.UTF8};
   process20(start);
   using(var p=Process.Start(start)){
    var output=p.StandardOutput.ReadToEndAsync();
    if(!p.WaitForExit(90000)){p.Kill();throw new Exception("读取超时");}
    if(p.ExitCode!=0)throw new Exception("请检查 ComfyUI 的 output 目录与 Python 环境");
    return output.Result;
   }
  }finally{File.Delete(script);}
 }
 Task<string> index81;
 async Task compare81(Form win,Model m,string rootPath,TextBox tr,Func<Model> selected){
  if(m==null)return;
  var prefix=Path.GetFullPath(rootPath).TrimEnd('\\')+"\\";
  if(!m.path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){MessageBox.Show(win,"历史对照仅支持默认 ComfyUI 的 loras 目录及子目录。");return;}string key=m.path.Substring(prefix.Length).ToLowerInvariant();
  try{
   if(index81==null||index81.IsCompleted)index81=Task.Run(()=>history81(home+@"\output"));
   var map=J().Deserialize<Dictionary<string,Dictionary<string,int>>>(await index81);
   if(win.IsDisposed||selected()!=m)return;
   if(!map.ContainsKey(key)){MessageBox.Show(win,"没有找到同路径 LoRA 的可读 PNG 采样记录。");return;}
   var counts=map[key];m.history19=counts;var recommended=string.Join(", ",inferred81(m));var rows=counts.Where(x=>x.Key!="").OrderByDescending(x=>x.Value).ToList();
   var names=rows.Where(x=>match81(m,x.Key)&&split(recommended).Any(t=>key19(t)==key19(x.Key))&&m.tags.Any(t=>key81(t)==key81(x.Key))).ToList();
   var missing=names.Select(x=>m.tags.First(t=>key81(t)==key81(x.Key))).GroupBy(key81).Select(g=>g.First()).Where(t=>!split(tr.Text).Any(x=>key81(x)==key81(t))).ToArray();
   string report="交叉核对  "+(recommended==""?"未找到可靠建议":recommended+"  ·  "+m.basis19)+"\n"+m+"  ·  "+counts[""]+" 张 PNG（频次不代表质量）\n当前版本匹配\n"+string.Join("\n",names.Take(5).Select(x=>x.Value+"  "+x.Key))+"\n\n历史高频词（仅供核对）\n"+string.Join("\n",rows.Take(12).Select(x=>x.Value+"  "+x.Key));
   if(missing.Length==0)MessageBox.Show(win,report,"历史对照");
   else if(MessageBox.Show(win,report+"\n\n将以下训练词追加至草稿？\n"+string.Join(", ",missing),"历史对照",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)tr.Text=string.Join(", ",split(tr.Text+","+string.Join(",",missing)));
  }catch(Exception ex){if(!win.IsDisposed)MessageBox.Show(win,"历史对照不可用  "+ex.Message);}
 }
}

