using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 // 'home' contains the models, inputs and outputs. Desktop may store the code elsewhere.
 static string home=@"D:\AI\ComfyUI",code20=@"D:\AI\ComfyUI",python20=@"D:\AI\ComfyUI\venv\Scripts\python.exe";
 static string policy20="auto",problem20="",gpu20="未读取到 NVIDIA 显存",cpu20="",ram20="";
 static int totalGpu20=0;
 bool manualRelease20=false;
 static bool compact20 {get{return policy20=="compact"||policy20=="auto"&&totalGpu20>0&&totalGpu20<=9216;}}
 static string profile20 {get{return compact20?"节省显存 · 8 GB":"主力模式";}}
 static string preferences20 {get{return Path.Combine(dir,"device20.json");}}
 static readonly string[] modes20={"auto","compact","standard"};
 static int size20(int i){return !compact20?i:i==0?5:i==4?6:i;}
 static string shortDevice20(){return profile20+"  ·  "+gpu20;}
 [StructLayout(LayoutKind.Sequential)]
 class Memory20 {
  public uint Length=64,Load;
  public ulong Total,Free,Page,FreePage,Virtual,FreeVirtual,More;
 }
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out]Memory20 s);
 static void detect20(){
  try{
   using(var k=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
    cpu20=k==null?"":Convert.ToString(k.GetValue("ProcessorNameString")).Trim();
   var m=new Memory20();
   if(GlobalMemoryStatusEx(m))ram20=string.Format("内存 {0:0.#} GB  ·  可用 {1:0.#} GB",m.Total/1073741824d,m.Free/1073741824d);
  }catch(Exception){}
  try{
   string exe=new[]{Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"NVIDIA Corporation\NVSMI\nvidia-smi.exe")}.FirstOrDefault(File.Exists);
   if(exe==null)return;
   var si=new ProcessStartInfo(exe,"--query-gpu=name,memory.total,memory.free --format=csv,noheader,nounits"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var p=Process.Start(si)){
    var result=p.StandardOutput.ReadToEndAsync();p.BeginErrorReadLine();
    if(!p.WaitForExit(3500)){try{p.Kill();}catch(Exception){}return;}
    if(p.ExitCode!=0)return;
    var rows=result.Result.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    if(rows.Length==0)return;
    int total,free;var a=rows[0].Split(',');
    if(a.Length!=3||!int.TryParse(a[1].Trim(),out total)||!int.TryParse(a[2].Trim(),out free)||total<=0||free<0||free>total)return;
    totalGpu20=total;gpu20=a[0].Trim()+"  ·  可用 "+free+" / "+total+" MiB"+(rows.Length>1?"（首卡）":"");
   }
  }catch(Exception){}
 }
 static string localPath20(string path){
  string t=(path??"").Trim().Trim('"');
  if(t.Length<3||t[1]!=':'||(t[2]!='\\'&&t[2]!='/')||!char.IsLetter(t[0]))throw new InvalidDataException("请指定本机磁盘上的完整路径。");
  var full=Path.GetFullPath(t);var drive=new DriveInfo(Path.GetPathRoot(full));
  if(drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable)throw new InvalidDataException("只支持本机磁盘。");
  return full.Length>3?full.TrimEnd('\\','/'):full;
 }
 static bool codeFolder20(string folder){
  return File.Exists(Path.Combine(folder,"main.py"))&&File.Exists(Path.Combine(folder,@"comfy\sd.py"));
 }
 static string recommendedPy20(string folder){
  var parent=Path.GetDirectoryName(folder)??folder;
  return new[]{Path.Combine(folder,@"venv\Scripts\python.exe"),Path.Combine(folder,@".venv\Scripts\python.exe"),
   Path.Combine(parent,@"python_embeded\python.exe"),Path.Combine(parent,@"python_embedded\python.exe"),
   Path.Combine(folder,@"python_embeded\python.exe"),Path.Combine(folder,@"python_embedded\python.exe")}.FirstOrDefault(File.Exists)??"";
 }
 static string[] guess20(string input){
  var folder=localPath20(input);
  if(codeFolder20(Path.Combine(folder,"ComfyUI"))&&!codeFolder20(folder))folder=Path.Combine(folder,"ComfyUI");
  string desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\ComfyUI\resources\ComfyUI");
  string src=codeFolder20(folder)?folder:codeFolder20(desktop)?desktop:folder;
  return new[]{folder,src,recommendedPy20(folder)};
 }
 static List<string[]> scan20(){
  var all=new List<string[]>();
  var bases=new List<string>{AppDomain.CurrentDomain.BaseDirectory,Path.GetDirectoryName(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')),
   Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
   Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
  foreach(var drive in DriveInfo.GetDrives())if(drive.DriveType==DriveType.Fixed&&drive.IsReady){
   bases.Add(drive.RootDirectory.FullName);bases.Add(Path.Combine(drive.RootDirectory.FullName,"AI"));
  }
  foreach(string basis in bases.Where(x=>!string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase)){
   foreach(string sub in new[]{"ComfyUI","ComfyUI_windows_portable","ComfyUI_portable",""}){
    try{
     var candidate=localPath20(Path.Combine(basis,sub));
     if(!Directory.Exists(candidate))continue;
     var v=guess20(candidate);
     if(v[2]!=""&&codeFolder20(v[1])&&Directory.Exists(Path.Combine(v[0],"models"))&&!all.Any(item=>string.Equals(item[0],v[0],StringComparison.OrdinalIgnoreCase)))all.Add(v);
    }catch(Exception){}
   }
  }
  return all;
 }
 static D validatedDevice20(string folder,string src,string py,string mode){
  folder=localPath20(folder);src=localPath20(src);py=localPath20(py);
  if(!Directory.Exists(Path.Combine(folder,"models")))throw new InvalidDataException("数据目录中没有 models 文件夹，请选择 ComfyUI 数据目录。");
  if(!codeFolder20(src))throw new InvalidDataException("程序目录应含 main.py 和 comfy\\sd.py。");
  if(!File.Exists(py)||!Path.GetFileName(py).Equals("python.exe",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("请选择这套 ComfyUI 实际使用的 python.exe。");
  if(!modes20.Contains(mode))throw new InvalidDataException("显存模式无法识别。");
  return new D{{"base",folder},{"code",src},{"python",py},{"mode",mode}};
 }
 static void set20(D d){
  home=get(d,"base");code20=get(d,"code");python20=get(d,"python");policy20=get(d,"mode");root=Path.Combine(home,@"models\loras");problem20="";
 }
 static void initDevice20(){
  detect20();
  try{
   var input24=readConfig24(preferences20);
   if(File.Exists(input24)){
    var d=J().Deserialize<D>(File.ReadAllText(input24));
    set20(validatedDevice20(get(d,"base"),get(d,"code"),get(d,"python"),get(d,"mode")));
   }else set20(validatedDevice20(home,code20,python20,"auto"));
  }catch(Exception ex){problem20="请先核对「设备与路径」。"+ex.Message;}
 }
 static void process20(ProcessStartInfo si){
  if(problem20!="")throw new InvalidDataException(problem20);
  si.EnvironmentVariables["HUIJING_ADULT24"]=adult24?"1":"0";
  si.EnvironmentVariables["HUIJING_BASE20"]=home;
  si.EnvironmentVariables["HUIJING_CODE20"]=code20;
  si.EnvironmentVariables["HUIJING_PROFILE20"]=compact20?"compact":"standard";
  si.EnvironmentVariables["PYTHONUTF8"]="1";
 }
 static string probeDevice20(D settings){
  string temp=Path.Combine(Path.GetTempPath(),"HJ20-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(temp);
  try{
   resource18(temp,"runtime20");
   var si=new ProcessStartInfo(get(settings,"python"),"-I -B -X utf8 runtime20.py --probe"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=temp,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   si.EnvironmentVariables["HUIJING_BASE20"]=get(settings,"base");
   si.EnvironmentVariables["HUIJING_CODE20"]=get(settings,"code");
   localEnv18(si);
   using(var p=Process.Start(si)){
    var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();
    if(!p.WaitForExit(45000)){try{p.Kill();}catch(Exception){}throw new TimeoutException("设备检测超时，未运行绘图。");}
    string output=a.Result.Trim();
    if(p.ExitCode!=0||output=="")throw new InvalidDataException(output+"  "+b.Result.Trim());
    var facts=J().Deserialize<D>(output);
    int total,free;
    if(int.TryParse(get(facts,"total"),out total)&&total>0&&int.TryParse(get(facts,"free"),out free)){
     totalGpu20=total;gpu20=get(facts,"gpu")+"  ·  可用 "+free+" / "+total+" MiB";
    }
    return get(facts,"report");
   }
  }finally{try{File.Delete(Path.Combine(temp,"runtime20.py"));Directory.Delete(temp);}catch(Exception){}}
 }
 void devices20(Form parent){
  using(var w=panel10("设备与路径")){
   w.StartPosition=FormStartPosition.CenterParent;w.Height=Math.Min(w.Height,px(715));
   var page=grid(w,new float[]{100},new float[]{-52,-47,-47,-47,-47,-49,-45,-39,100,-53});
   page.Padding=new Padding(px(12));
   var local=label(page,"");var line=grid(page,new float[]{100,-157},new float[]{100});
   var options=put(line,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   var detect=btn(line,"重新扫描",()=>{});
   string[] keys={"数据与模型目录","ComfyUI 程序","Python 环境"};
   var entries=new TextBox[3];
   Action<string[]> fill=v=>{for(int i=0;i<3;i++)entries[i].Text=v[i];};
   for(int i=0;i<3;i++){
    int key=i;var row=grid(page,new float[]{-158,100,-96},new float[]{100});
    label(row,keys[i]);entries[i]=box(row,false);
    btn(row,"浏览",()=>{
     try{
      if(key==2){
       using(var f=new OpenFileDialog{Filter="Python|python.exe"})if(f.ShowDialog(w)==DialogResult.OK)entries[key].Text=f.FileName;
      }else using(var f=new FolderBrowserDialog{Description=key==0?"选择包含 models 的目录，或便携版外层目录":"选择包含 main.py 的目录"}){
       if(f.ShowDialog(w)==DialogResult.OK){
        if(key==0){var guess=guess20(f.SelectedPath);fill(guess);}else entries[1].Text=f.SelectedPath;
       }
      }
     }catch(Exception ex){MessageBox.Show(w,ex.Message);}
    });
   }
   var profile=grid(page,new float[]{-158,100},new float[]{100});label(profile,"显存策略");
   var choice=put(profile,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   choice.Items.AddRange(new[]{"自动  ·  9 GiB 及以下使用节省模式","节省显存  ·  适合 8 GB 显卡","主力模式  ·  推荐 RTX 4080"});
   choice.SelectedIndex=Array.IndexOf(modes20,policy20);
   var guide=label(page,"");
   Action refresh=()=>{
    local.Text=cpu20+"    "+ram20;
    guide.Text=gpu20+"    "+(choice.SelectedIndex==1||choice.SelectedIndex==0&&totalGpu20>0&&totalGpu20<=9216?"节省模式 · 新画布默认 1280 × 720":"主力模式 · 默认 1536 × 864");
   };
   choice.SelectedIndexChanged+=(o,e)=>refresh();refresh();
   var idle=put(page,new Tick{Text="本次使用独占 8188，允许手动绘图在空闲时卸载模型。自动队列另行设置。",Checked=manualRelease20});
   var report=box(page,true);report.ReadOnly=true;
   report.Text=(problem20==""?"":problem20+"\r\n")+"选择 ComfyUI 环境后点「检测环境」查看 PyTorch、显存和模型文件。只检测自己安装的 Python。\r\n主力模式与节省模式都支持等待显存释放。节省模式下，独立服务使用低显存选项。保留已选种子、参数和构图，已有 8188 服务的启动参数不变。\r\n单独使用提示词库可以关闭本窗口。";
   var actions=grid(page,new float[]{34,30,36},new float[]{100});
   var inspect=btn(actions,"检测环境",()=>{});btn(actions,"取消",w.Close);
   Func<D> readSettings=()=>validatedDevice20(entries[0].Text,entries[1].Text,entries[2].Text,modes20[choice.SelectedIndex]);
   btn(actions,"保存并应用",()=>{
    try{
     var saved=readSettings();
     bool moved=!string.Equals(get(saved,"base"),home,StringComparison.OrdinalIgnoreCase)||!string.Equals(get(saved,"code"),code20,StringComparison.OrdinalIgnoreCase)||!string.Equals(get(saved,"python"),python20,StringComparison.OrdinalIgnoreCase);
     if(moved&&jobs10.Count>0)throw new InvalidDataException("当前队列仍有任务。请先保存队列并移除队内任务，再切换安装目录。");
     write10(preferences20,saved);set20(saved);manualRelease20=idle.Checked;
     if(moved){free10=false;index81=null;cachedPath4=cachedFamily4="";cacheRaw9=cacheKey9="";}
     w.Close();
    }catch(Exception ex){MessageBox.Show(w,ex.Message);}
   },true);
   inspect.Click+=async(o,e)=>{
    try{
     var settings=readSettings();page.Enabled=false;report.Text="正在检查 PyTorch 和本机文件，不会出图…";
     string details=await Task.Run(()=>probeDevice20(settings));
     if(!w.IsDisposed){report.Text=details;refresh();}
    }catch(Exception ex){if(!w.IsDisposed)report.Text=ex.Message;}
    finally{if(!w.IsDisposed)page.Enabled=true;}
   };
   var matches=new List<string[]>();
   options.SelectionChangeCommitted+=(o,e)=>{if(options.SelectedIndex>0)fill(matches[options.SelectedIndex-1]);};
   bool scanning=false;
   Func<Task> scanNow=async ()=>{
    if(scanning)return;scanning=true;detect.Enabled=false;
    try{
     var result=await Task.Run(()=>scan20());if(w.IsDisposed)return;
     matches=result;options.Items.Clear();options.Items.Add(matches.Count==0?"没有找到完整安装，请手动选择":"检测到 "+matches.Count+" 处安装，点击选择");
     foreach(var hit in matches)options.Items.Add(hit[0]);
     options.SelectedIndex=0;
     if(matches.Count==1&&entries[0].Text==""){options.SelectedIndex=1;fill(matches[0]);}
    }catch(Exception ex){if(!w.IsDisposed)report.Text=ex.Message;}
    finally{scanning=false;if(!w.IsDisposed)detect.Enabled=true;}
   };
   if(problem20=="")fill(new[]{home,code20,python20});
   detect.Click+=async(o,e)=>await scanNow();w.Shown+=async(o,e)=>await scanNow();
   w.FormClosing+=(o,e)=>{if(!page.Enabled)e.Cancel=true;};
   w.ShowDialog(parent);
  }
 }
}
