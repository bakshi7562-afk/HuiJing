using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 static bool adult24;
 static string common24;
 bool switching24;
 int pose24=25,pair24=20,face24=25;
 bool skeleton24=true;
 static void enter24(){
  if(adult24)return;
  common24=dir;dir=Path.Combine(common24,"Private24");
  root7=Path.Combine(dir,"works");adult24=true;
 }
 static string readConfig24(string path){
  if(!adult24||File.Exists(path))return path;
  string name=Path.GetFileName(path);
  return name=="device20.json"||name=="extensions17.json"?Path.Combine(common24,name):path;
 }
 async void switchMode24(){
  if(switching24)return;
  if(adult24){Close();return;}
  switching24=true;
  try{
   var info=new ProcessStartInfo(Application.ExecutablePath,"--adult24"){
    UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory};
   using(var child=Process.Start(info)){
    if(child==null)throw new IOException("无法启动成人工作区");
    Hide();
    await Task.Run(()=>child.WaitForExit());
    if(child.ExitCode!=0)throw new IOException("工作区意外关闭。已返回普通模式。");
   }
  }catch(Exception ex){MessageBox.Show(ex.Message,"切换工作区");}
  finally{switching24=false;if(!IsDisposed){Show();Activate();}}
 }
 static int limit24(D data,string key,int fallback){
  int n;return int.TryParse(get(data,key),out n)&&n>=5&&n<=100?n:fallback;
 }
 void readLimits24(D data){
  pose24=limit24(data,"pose24",25);pair24=limit24(data,"pair24",20);face24=limit24(data,"face24",25);
  skeleton24=get(data,"skeleton24")!="False";
 }
 static string motionClass24(string value){
  string v=norm(value??"");
  if(rx(v,@"\b(hold(ing)? hands|touch(es|ing)?|rest(s|ing)? on|grip(s|ping)?|interlock(ed|ing)?|hug(s|ging)?|kiss(es|ing)?|embrac(e|ing)|contact)\b"))return "接触";
  if(rx(v,@"\b(each other|another|together|face to face|side by side|back to back|both people|partner|between them|opposite)\b"))return "互动";
  if(rx(v,@"\b(facing|look(s|ing)?|turn(s|ing)?|toward(s)?|behind|beside|next to|in front of|on the left|on the right|in the middle)\b"))return "方位";
  return "姿势";
 }
 static string[] motionOrder24(string[] words){
  // Preserve manual weights and clauses specifying who does what.
  var remove=new HashSet<string>();
  var terms=new HashSet<string>(words.Select(norm));
  if(terms.Contains("holding hands"))remove.UnionWith(new[]{"both people holding hands","two people holding hands"});
  if(terms.Contains("standing face to face"))remove.Add("face to face");
  return words.Where(w=>!remove.Contains(norm(w))).OrderBy(w=>{
   string g=motionClass24(w);return g=="接触"?0:g=="互动"?1:g=="姿势"?2:3;
  }).ToArray();
 }
 string kreaPrompt24(List<string> tokens){
  if(tokens.Count==0)return "";
  var groups=new[]{new[]{1,2,10},new[]{8,9,5,11,13},new[]{0,3,4,6,7,12,14}};
  var keys=groups.Select(indexes=>new HashSet<string>(indexes.SelectMany(i=>split(refEn[i]??"")).Select(id6))).ToArray();
  var parts=Enumerable.Range(0,4).Select(i=>new List<string>()).ToArray();
  foreach(var token in tokens){
   int group=Array.FindIndex(keys,set=>set.Contains(id6(token)));
   parts[group+1].Add(token);
  }
  var instructions=new[]{"Use these selected details","Preserve the visible actions and expressions","Frame the subjects as follows","Keep these scene and style details"};
  return string.Join(" ",parts.Select((words,i)=>words.Count==0?"":instructions[i]+": "+string.Join(", ",words).TrimEnd('.')+".").Where(x=>x!=""));
 }
 static int refreshTags24(Dictionary<string,Word17> bank,D[] tags,HashSet<string> selected,List<string> ordered){
  var prior=bank.Values.Where(v=>v.group24!="").ToArray();
  foreach(var v in prior){
   v.group24="";v.score=-1;v.found=v.source.Contains("TXT");v.source=v.found?"TXT":"词库";
   if(!v.found&&v.zh==""&&v.alias==""&&v.heat==0)bank.Remove(v.tag);
  }
  foreach(var item in tags){
   string name=get(item,"tag"),group=get(item,"group24");
   if(!new[]{"pose","pair","face","other"}.Contains(group))continue;
   add17(bank,name,"WD",Convert.ToDouble(item["score"]));
   Word17 w;if(bank.TryGetValue(norm(name),out w))w.group24=group;
  }
  foreach(var v in prior){
   Word17 actual;
   if(!bank.TryGetValue(v.tag,out actual)||!actual.found)selected.Remove(v.tag);
  }
  return ordered.RemoveAll(x=>!selected.Contains(x));
 }
 static string summary24(D data,int people){
  var ratings=J().ConvertToType<D>(data["ratings24"]);
  string[] kinds={"general","sensitive","questionable","explicit"};
  string[] titles={"一般","敏感","存疑","露骨"};
  string line=string.Join("    ",kinds.Select((k,i)=>titles[i]+" "+(ratings.ContainsKey(k)?Convert.ToDouble(ratings[k]).ToString("P1",invRC10):"—")));
  var pose=J().ConvertToType<D>(data["pose24"]);
  int count;string warning=int.TryParse(get(pose,"count"),out count)&&people>=0&&count!=people?"   人数与视觉识别不一致，请检查遮挡或旁人。":"";
  return line+"    模型分数仅供参考，不判断年龄。\r\n"+get(pose,"note")+warning;
 }
}
