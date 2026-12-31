using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 // The queue contains executable workflow descriptions. Only restore snapshots
 // saved under the current Windows profile. Never run a restored job at import.
 static readonly byte[] Scope16=Encoding.UTF8.GetBytes("HuijingStudio.Queue/16");
 static byte[] packJobs16(List<D> jobs){
  if(jobs.Count<1||jobs.Count>128)throw new InvalidDataException("一次可保存 1 至 128 个任务");
  var saved22=jobs.Select(j=>{var copy=new D(j);copy.Remove("confirmed22");copy["release10"]=false;return copy;}).ToArray();
  var payload=Encoding.UTF8.GetBytes(J().Serialize(new D{{"version",16},{"jobs",saved22}}));
  if(payload.Length>15000000)throw new InvalidDataException("队列过大，请分批保存");
  return ProtectedData.Protect(payload,Scope16,DataProtectionScope.CurrentUser);
 }
 static D[] readJobs16(byte[] bytes){
  if(bytes==null||bytes.Length==0||bytes.Length>16000000)throw new InvalidDataException("队列文件大小无效");
  byte[] plain;
  try{plain=ProtectedData.Unprotect(bytes,Scope16,DataProtectionScope.CurrentUser);}
  catch(CryptographicException){throw new InvalidDataException("无法读取队列。请使用保存它的 Windows 账户，并检查文件是否完整。");}
  var data=J().Deserialize<D>(Encoding.UTF8.GetString(plain));
  if(data==null||get(data,"version")!="16"||!data.ContainsKey("jobs"))throw new InvalidDataException("队列版本不兼容");
  var tasks=J().ConvertToType<D[]>(data["jobs"]);
  if(tasks==null||tasks.Length==0||tasks.Length>128)throw new InvalidDataException("任务数量无效");
  foreach(var job in tasks){
   if(job==null||get(job,"mode")!="auto"||!job.ContainsKey("graph")||!job.ContainsKey("filesRC10")||
      !job.ContainsKey("external")||!(job["external"] is bool)||get(job,"plan10")==""||get(job,"preset10")=="")
       throw new InvalidDataException("队列中存在不完整的任务");
   checkedRC10(get(job,"preset10"));
   job["filesRC10"]=J().ConvertToType<Dictionary<string,string>>(job["filesRC10"]);
   guardRC10(job);
   if(job.ContainsKey("resume10")){
    var folder=new DirectoryInfo(get(job,"resume10"));
    if(folder.Parent==null||!string.Equals(folder.Parent.FullName,Path.GetFullPath(root7),StringComparison.OrdinalIgnoreCase)
      || !File.Exists(Path.Combine(folder.FullName,"progress.json")))throw new InvalidDataException("任务的续跑记录已移动，请从原作品目录恢复");
   }
   // The original permission to free an existing server's memory was per session.
   job.Remove("confirmed22");job["release10"]=false;
  }
  return tasks;
 }
 static void saveQueue16(string path,List<D> tasks){
  var bytes=packJobs16(tasks);
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){output.Write(bytes,0,bytes.Length);output.Flush(true);}
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void queueFiles16(Form w,Control row,Action refresh,ListBox list,Action clearConsent22){
  btn(row,"上移",()=>move16(list,-1,refresh));
  btn(row,"下移",()=>move16(list,1,refresh));
  btn(row,"保存队列",()=>{
   try{
    if(jobs10.Count==0)throw new InvalidDataException("请先加入任务");
    using(var dialog=new SaveFileDialog{Filter="绘境队列|*.hjqueue",FileName="绘境队列-"+DateTime.Now.ToString("MMdd-HHmmss"),OverwritePrompt=true}){
     if(dialog.ShowDialog(w)!=DialogResult.OK)return;
     saveQueue16(dialog.FileName,jobs10);
     MessageBox.Show(w,"已保存 "+jobs10.Count+" 个任务。仅供当前电脑和 Windows 账户恢复。保留本地模型、参考图和作品目录。");
    }
   }catch(Exception ex){MessageBox.Show(w,ex.Message,"保存队列");}
  });
  btn(row,"读取队列",()=>{
   try{
    using(var dialog=new OpenFileDialog{Filter="绘境队列|*.hjqueue"}){
     if(dialog.ShowDialog(w)!=DialogResult.OK)return;
     if(new FileInfo(dialog.FileName).Length>16000000)throw new InvalidDataException("队列文件过大");
     var tasks=readJobs16(File.ReadAllBytes(dialog.FileName));
     if(tasks.Length+jobs10.Count>128)throw new InvalidDataException("追加后超过 128 项，无法完整保存暂停队列。请先分批处理。");
     checkDuplicate22(jobs10,tasks);
     var msg="将追加 "+tasks.Length+" 项，当前已有 "+jobs10.Count+" 项。导入不会出图。恢复的任务不会主动卸载外部服务的模型。";
     if(tasks.Any(t=>!(bool)t["external"]))msg+="\r\n其中有任务允许在 8188 不可用时启动本地服务。";
     if(MessageBox.Show(w,msg,"读取任务快照",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
     clearConsent22();int start=jobs10.Count;jobs10.AddRange(tasks);refresh();list.SelectedIndex=start;
    }
   }catch(Exception ex){MessageBox.Show(w,ex.Message,"未导入队列");}
  },true);
 }
 static D unresolved22(D state,string previous){
  D item=state.ContainsKey("uncertain22")?state["uncertain22"] as D:null;
  if(state.ContainsKey("uncertain22")&&item==null)throw new InvalidDataException("提交记录损坏，请先核对本机队列及历史。");
  foreach(var stage in new[]{"draft0","draft1","draft2","wai","final"}){
   var receipt=Path.Combine(previous+"_"+stage,"inflight22.json");
   if(!File.Exists(receipt))continue;
   var worker=J().Deserialize<D>(File.ReadAllText(receipt));
   Guid token;
   if(worker==null||!Guid.TryParseExact(get(worker,"token"),"N",out token))
    throw new InvalidDataException("子任务提交记录损坏，请先核对本机队列及历史。");
   if(item!=null&&get(item,"token")!=get(worker,"token"))
    throw new InvalidDataException("提交记录冲突，请先核对本机队列及历史。");
   item=worker;
  }
  return item;
 }
 static D confirmedJob22(D job,Form owner){
  var copy=new D(job);copy.Remove("confirmed22");
  var previous=get(copy,"resume10");
  if(previous=="")return copy;
  var state=J().Deserialize<D>(File.ReadAllText(Path.Combine(previous,"progress.json")));
  var item=unresolved22(state,previous);
  if(item==null)return copy;
  Guid token;
  if(item==null||!Guid.TryParseExact(get(item,"token"),"N",out token))
   throw new InvalidDataException("缺少可核对的提交记录，已保留任务。");
  var id=get(item,"pid");
  string msg="上次提交后未能确认完成，直接重试可能重复出图。\r\n阶段  "+get(item,"tag")+
   "\r\n任务编号  "+(id==""?"未收到编号":id)+
   "\r\n\r\n请先核对本机 ComfyUI 的队列和历史记录。若仍在运行或已有结果，请选「否」。\r\n已确认需要再次提交吗？";
  if(MessageBox.Show(owner,msg,"核对上次提交",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return null;
  copy["confirmed22"]=get(item,"token");
  return copy;
 }
 static void checkDuplicate22(IEnumerable<D> current,IEnumerable<D> incoming){
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var task in current.Concat(incoming)){
   var folder=get(task,"resume10");
   if(folder!=""&&!seen.Add(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)))
    throw new InvalidDataException("队列已包含这项续跑进度。为避免重复出图，请直接运行已有队列。");
  }
 }
 void move16(ListBox list,int delta,Action refresh){
  int from=list.SelectedIndex,to=from+delta;
  if(from<0||to<0||to>=jobs10.Count)return;
  var job=jobs10[from];jobs10.RemoveAt(from);jobs10.Insert(to,job);refresh();list.SelectedIndex=to;
 }
}
