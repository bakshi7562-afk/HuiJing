using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 class Word17 {
  public string tag="",zh="",alias="",source="",group24="";
  public int heat;
  public double score=-1;
  public bool found;
  public bool matches(string query){
   return query==""||tag.Contains(query)||zh.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||alias.Contains(query);
  }
 }
 static string[] line17(string line){
  var fields=new List<string>();var text=new StringBuilder();bool quoted=false;
  for(int i=0;i<line.Length;i++){
   char c=line[i];
   if(c=='"'){
    if(quoted&&i+1<line.Length&&line[i+1]=='"'){text.Append('"');i++;}
    else quoted=!quoted;
   }else if(!quoted&&c==','){fields.Add(text.ToString().Trim());text.Clear();}
   else text.Append(c);
  }
  if(quoted)throw new InvalidDataException("CSV 引号不完整。请使用一行一条的 UTF-8 词表。");
  fields.Add(text.ToString().Trim());return fields.ToArray();
 }
 static bool safe17(string s){
  return !string.IsNullOrWhiteSpace(s)&&s.Length<=128&&!s.Any(char.IsControl)&&!rx(s,@"[<>{}\[\]:|\\,，]|^[=+@]")&&s.Count(c=>c=='(')==s.Count(c=>c==')');
 }
 static List<Word17> external17(string files){
  var output=new List<Word17>();
  if(string.IsNullOrWhiteSpace(files))return output;
  long total=0;
  foreach(string file in files.Split('|')){
   if(!file.EndsWith(".csv",StringComparison.OrdinalIgnoreCase)||!File.Exists(file))throw new IOException("未找到 CSV，请重新选择或移除词库。");
   total+=new FileInfo(file).Length;
   if(total>32*1024*1024)throw new InvalidDataException("所选词库合计不能超过 32 MB，请分批使用。");
   int before=output.Count;
   using(var stream=new StreamReader(file,new UTF8Encoding(false,true))){
    while(!stream.EndOfStream){
     string line=stream.ReadLine();if(line.Length>12000||line.Trim()=="")continue;
     var row=line17(line);
     if(row.Length<2)continue;
     string tag=norm(row[0]);int catNo,count;
     if(!safe17(tag)||tag=="tag id"||tag=="tag"||tag=="name"||tag=="english")continue;
     if(row.Length>=3&&int.TryParse(row[1],out catNo)&&int.TryParse(row[2],out count)){
      if(catNo!=0||count<0)continue;
      output.Add(new Word17{tag=tag,alias=norm(string.Join(", ",row.Skip(3))),heat=count,source="补全表"});
     }else if(row.Length==2&&row[1]!=""&&row[1].Length<=150&&!int.TryParse(row[1],out count)){
      output.Add(new Word17{tag=tag,zh=row[1],source="翻译表"});
     }
     if(output.Count>300000)throw new InvalidDataException("有效词条超过 30 万，请拆分词表。");
    }
   }
   if(before==output.Count)throw new InvalidDataException("未识别有效行。支持 tag,中文 或 tag,类别,频次,别名。仅收录普通类 0。");
  }
  return output;
 }
 static string append17(string old,string extra){
  var seen=new HashSet<string>(split(old).Select(norm));
  var a=split(extra).Where(t=>seen.Add(norm(t))).ToArray();
  if(a.Length==0)return old;
  return (string.IsNullOrWhiteSpace(old)?"":old.TrimEnd(' ',',','，')+", ")+string.Join(", ",a);
 }
 static bool identity17(string tag){
  return rx(tag,@"(^| )(hair|hairstyle|bangs|twintails?|ponytail|braids?|horns?|pointy ears|animal ears|tail|skin|pupils|heterochromia|eyebrows|eyelashes|mole|freckles|ahoge|sidelocks|dragon girl|elf|wings?)$")||
   (tag.EndsWith(" eyes")&&!rx(tag,"^(open|closed|half-closed|narrowed|wide|half open|half-open|partially closed|teary|smiling|one eye closed) eyes$"));
 }
 static string conflict17(string previous,string tag){
  var text=norm(previous);
  string[][] groups={
   new[]{@"\b(open eyes|eyes open|eyes wide open|both eyes open)\b",@"\b(closed eyes|eyes closed|wink|one eye closed|half-closed eyes)\b","睁闭眼"},
   new[]{@"\b(close-up|closeup|face focus|extreme close up|extreme close-up)\b",@"\b(upper body|full body|cowboy shot|wide shot|long shot)\b","景别"},
   new[]{@"\b(single hand|one hand|one visible hand|only one hand)\b",@"\b(both hands|two hands|hands on own cheeks|hands on cheeks|hands on own face)\b","手数"},
   new[]{@"\b(touching cheek|touching face|hand on own cheek|light touch|gently touching)\b",@"\b(chin rest|cheek rest|head rest|resting head|supporting head|squished cheeks|puffy cheeks)\b","托腮或挤脸"},
   new[]{@"\b(closed mouth|slight smile|gentle smile|soft smile)\b",@"\b(open mouth|pout|pouting|puffy cheeks|grin|teeth)\b","嘴型"}
  };
  foreach(var pair in groups)if((rx(text,pair[0])&&rx(tag,pair[1]))||(rx(text,pair[1])&&rx(tag,pair[0])))return pair[2];
  return "";
 }
 static Dictionary<string,Word17> bank17(Dictionary<string,string> en17,List<Word17> extra){
  var bank=new Dictionary<string,Word17>();
  foreach(var pair in en17){
   var tag=norm(pair.Value);
   if(safe17(tag))bank[tag]=new Word17{tag=tag,zh=pair.Key,source="绘境"};
  }
  foreach(var item in extra){
   Word17 v;
   if(!bank.TryGetValue(item.tag,out v))bank[item.tag]=v=new Word17{tag=item.tag,source=item.source};
   if(item.zh!=""&&v.zh=="")v.zh=item.zh;
   if(item.alias!="")v.alias=item.alias;
   if(item.heat>0){v.heat=item.heat;v.source="补全表";}
  }
  return bank;
 }
 static void add17(Dictionary<string,Word17> bank,string raw,string source,double score){
  var tag=norm(raw);if(!safe17(tag))return;
  Word17 item;if(!bank.TryGetValue(tag,out item))bank[tag]=item=new Word17{tag=tag};
  if(!item.found)item.source=source;
  else if(!item.source.Contains(source))item.source+=" + "+source;
  item.found=true;item.score=Math.Max(score,item.score);
 }
 static string[] captions17(string file){
  if(!file.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)||new FileInfo(file).Length>512000)throw new InvalidDataException("请使用 500 KB 以内的 UTF-8 标签 TXT。");
  var a=split(File.ReadAllText(file,new UTF8Encoding(false,true))).Select(norm).Where(safe17).Take(4097).ToArray();
  if(a.Length<1||a.Length>4096)throw new InvalidDataException("需要 1 至 4096 个用逗号分隔的普通标签。");
  return a;
 }
 static void export17(string file,string[] tags){
  if(!file.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)||tags.Length<1||tags.Any(x=>!safe17(x)))throw new InvalidDataException("请勾选普通标签并以 TXT 另存。");
  using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
  using(var wr=new StreamWriter(f,new UTF8Encoding(false)))wr.Write(string.Join(", ",tags));
 }
 void tagsDialog17(Form parent,string image,string previous,Action<int,string> commit,bool preview=false,bool runWd=false,int people24=-1,Action<string> report24=null){
  bool reference=image!=null,working=false,building=false;
  bool advanced=adult24&&reference;
  string[] groups={"pose","pair","face","other"},names={"姿势","互动","表情","其他"};
  var selected17=new HashSet<string>();var ordered=new List<string>();
  var bank=bank17(en,new List<Word17>());
  string notice="";string key=reference?sourceKey9(image):"";
  using(var w=form17(advanced?"成人内容 18+   /   本地分级与动作复核":reference?"标签复核    /    Qwen 与 WD14":"标签与别名    /    本地检索",advanced?1090:1000,advanced?786:700)){
   var page=grid(w,new float[]{100},advanced?new float[]{-51,-48,-40,-46,-80,100,-62,-51}:new float[]{-51,-48,-45,100,-61,-51});
   var top=grid(page,new float[]{100,-128,-116,-115,-100},new float[]{100});
   var query=box(top);cue(query,"中文、英文、别名或下划线标签");
   var wd=btn(top,"运行 WD14",()=>{},true);wd.Enabled=reference;
   var txt=btn(top,"读取 TXT",()=>{});var save=btn(top,"另存 TXT",()=>{});var reset=btn(top,"重置勾选",()=>{selected17.Clear();ordered.Clear();});
   var bar=grid(page,new float[]{-173,100,-222},new float[]{100});
   var filter=put(bar,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});filter.Items.AddRange(new[]{"完整词库","本次图片标签","与当前词相同","疑似冲突","已勾选"});if(advanced)filter.Items.AddRange(names.Select(x=>"本图 · "+x).ToArray());filter.SelectedIndex=0;
   var info=label(bar,"");var hide=put(bar,new Tick{Text="隐藏外貌及身份特征",Checked=reference});
   var current=label(page,"当前词    "+(previous==""?"还没有提示词，可先导入 TXT 或选词。":previous));tip.SetToolTip(current,previous);
   TextBox scoreBox=null;
   NumericUpDown p24=null,i24=null,f24=null,g24=null;Tick sk24=null;
   if(advanced){
    var row24=grid(page,new float[]{-72,-77,-72,-77,-72,-77,-72,-77,100},new float[]{100});
    Func<string,int,NumericUpDown> field=(name,value)=>{
     label(row24,name+" %");return put(row24,new NumericUpDown{Minimum=5,Maximum=100,Value=value});};
    p24=field("姿势",pose24);i24=field("互动",pair24);f24=field("表情",face24);g24=field("其他",threshold17);
    sk24=put(row24,new Tick{Text="DWPose 复核",Checked=skeleton24});
    scoreBox=box(page,true);scoreBox.ReadOnly=true;
    scoreBox.Text="运行 WD14 查看本地分级和关节提示。调整门槛后重新运行生效。分级不会加入提示词。";
   }
   var list17=put(page,new ListView{View=View.Details,CheckBoxes=true,FullRowSelect=true,GridLines=false,MultiSelect=false,HideSelection=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,BorderStyle=BorderStyle.None});
   list17.OwnerDraw=true;
   list17.DrawColumnHeader+=(o,e)=>{using(var fill=new SolidBrush(tone(53)))e.Graphics.FillRectangle(fill,e.Bounds);
    TextRenderer.DrawText(e.Graphics,e.Header.Text,Font,new Rectangle(e.Bounds.Left+px(5),e.Bounds.Top,e.Bounds.Width-px(5),e.Bounds.Height),tone(223),TextFormatFlags.VerticalCenter|TextFormatFlags.Left);};
   list17.DrawItem+=(o,e)=>e.DrawDefault=true;
   list17.DrawSubItem+=(o,e)=>e.DrawDefault=true;
   foreach(var title in new[]{"英文词","中文","来源","分数","核对","别名"})list17.Columns.Add(title);
   Action resize=()=>{int width=Math.Max(0,list17.ClientSize.Width-px(25));for(int i=0;i<6;i++)list17.Columns[i].Width=(int)(width*new[]{.245,.17,.15,.10,.155,.18}[i]);};
   list17.Resize+=(o,e)=>resize();
   var status=box(page,true);status.ReadOnly=true;
   var end=grid(page,new float[]{100,-181,-115,-160},new float[]{100});
   var count=label(end,"");var destination=put(end,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   destination.Items.AddRange(reference?labels:new[]{"主界面补充词"});destination.SelectedIndex=reference?1:0;destination.Enabled=reference;
   btn(end,"取消",w.Close);var use=btn(end,"加入所选词",()=>{},true);
   var old=new HashSet<string>(split(previous).Select(norm));
   var hits=new Dictionary<string,string>();
   Func<string,string> reason=t=>{
    string found;if(hits.TryGetValue(t,out found))return found;
    return hits[t]=old.Contains(t)?"已有":previous==""?"":conflict17(previous,t);
   };
   Action recount=()=>{count.Text="  已勾选 "+selected17.Count+" 项  ·  仅追加到所选分类";use.Enabled=save.Enabled=selected17.Count>0;};
   Action refill=()=>{
    building=true;list17.BeginUpdate();
    try{
     list17.Items.Clear();string term=norm(query.Text);int n=filter.SelectedIndex;
     IEnumerable<Word17> seq=bank.Values;
     if(n>0&&n<4)seq=seq.Where(v=>v.found);
     if(n==2)seq=seq.Where(v=>old.Contains(v.tag));
     if(n==3)seq=seq.Where(v=>reason(v.tag)!=""&&reason(v.tag)!="已有");
     if(n==4)seq=seq.Where(v=>selected17.Contains(v.tag));
     if(n>=5)seq=seq.Where(v=>v.group24==groups[n-5]);
     seq=seq.Where(v=>v.matches(term));
     var pool=seq.OrderByDescending(v=>v.tag==term).ThenByDescending(v=>v.found).ThenByDescending(v=>v.score).ThenByDescending(v=>v.heat);
     int seen=0;
     foreach(var v in pool){
      if(hide.Checked&&identity17(v.tag))continue;
      if(++seen>250)break;
      string note=reason(v.tag);
      var row=new ListViewItem(new[]{v.tag,v.zh,advanced&&v.group24!=""?names[Array.IndexOf(groups,v.group24)]+" · "+v.source:v.source,v.score<0?"—":v.score.ToString("P1",invRC10),note,v.alias}){Tag=v.tag,Checked=selected17.Contains(v.tag)};
      if(note!="")row.ForeColor=note=="已有"?Color.LightGreen:Color.Gold;
      list17.Items.Add(row);
     }
     info.Text="  "+bank.Count+" 个可检索词  ·  "+(seen>250?"显示前 250 条，请缩小搜索范围":seen+" 条匹配");resize();recount();
    }finally{building=false;list17.EndUpdate();}
   };
   list17.ItemChecked+=(o,e)=>{if(building)return;string s=(string)e.Item.Tag;if(e.Item.Checked){if(selected17.Add(s))ordered.Add(s);}else{ordered.Remove(s);selected17.Remove(s);}recount();};
   list17.SelectedIndexChanged+=(o,e)=>{if(list17.SelectedItems.Count>0){var v=bank[(string)list17.SelectedItems[0].Tag];status.Text=string.Join("   ·   ",new[]{v.tag,v.zh,v.alias,reason(v.tag)}.Where(x=>x!=""));}};
   var wait=new Timer{Interval=200};wait.Tick+=(o,e)=>{wait.Stop();refill();};query.TextChanged+=(o,e)=>{wait.Stop();wait.Start();};
   filter.SelectedIndexChanged+=(o,e)=>{if(advanced&&filter.SelectedIndex>=5&&filter.SelectedIndex<8&&selected17.Count==0)destination.SelectedIndex=filter.SelectedIndex==7?2:1;refill();};hide.CheckedChanged+=(o,e)=>{if(hide.Checked){ordered.RemoveAll(s=>identity17(s));selected17.RemoveWhere(s=>identity17(s));}refill();};
   reset.Click+=(o,e)=>refill();
   Func<bool> unchanged=()=>!reference||(key!=""&&sourceKey9(image)==key);
   Action show=()=>{query.Clear();filter.SelectedIndex=1;refill();};
   txt.Click+=(o,e)=>{
    try{
     using(var d=new OpenFileDialog{Filter="TagGUI 逗号分隔标签|*.txt"}){
      if(reference){d.InitialDirectory=Path.GetDirectoryName(image);d.FileName=Path.GetFileNameWithoutExtension(image)+".txt";}
      if(d.ShowDialog(w)!=DialogResult.OK)return;
      var caption=captions17(d.FileName);
      foreach(string s in caption)add17(bank,s,"TXT",-1);show();
      status.Text="已读入 "+caption.Length+" 个普通标签。TXT 没有置信度，专名可能需要手工排除。";
     }
    }catch(Exception ex){status.Text=ex.Message;}
   };
   save.Click+=(o,e)=>{
    try{using(var d=new SaveFileDialog{Filter="TagGUI 标签|*.txt",FileName=reference?Path.GetFileNameWithoutExtension(image)+".txt":"tags.txt",OverwritePrompt=false}){
     if(d.ShowDialog(w)==DialogResult.OK){export17(d.FileName,ordered.ToArray());status.Text="已另存 "+d.FileName;}}}
    catch(Exception ex){status.Text="另存失败，已有文件不会被覆盖。"+ex.Message;}
   };
   wd.Click+=async(o,e)=>{
    if(working||!reference)return;
    try{
     string path=find17(),table=paired17(path);
     if(table==""){status.Text="未找到成对的模型与标签表。请在主界面「扩展工具」选取或下载 WD14，也可先读取标签 TXT。";return;}
     if(!unchanged())throw new IOException("参考图已变更，请重新选图。");
     working=true;page.Enabled=false;status.Text="正在本机 CPU 分析图片，请稍候…";
     var job=new D{{"model",path},{"csv",table},{"image",image},{"percent",threshold17}};
     if(advanced){
      job["mode24"]=true;job["people24"]=people24;job["percent"]=(int)g24.Value;
      job["pose24"]=(int)p24.Value;job["pair24"]=(int)i24.Value;job["face24"]=(int)f24.Value;job["skeleton24"]=sk24.Checked;
     }
     var result=await Task.Run(()=>bridge17(job,false));
     if(!unchanged())throw new IOException("图片已变更，本次结果已丢弃。");
     var tags=J().ConvertToType<D[]>(result["tags"]);
     if(advanced){
      string summary=summary24(result,people24);
      scoreBox.Text=summary;if(report24!=null)report24(summary);
      int lastPose=pose24,lastPair=pair24,lastFace=face24;bool lastSkeleton=skeleton24;
      pose24=(int)p24.Value;pair24=(int)i24.Value;face24=(int)f24.Value;skeleton24=sk24.Checked;
      string saveNotice="";
      try{save17(up17,wdPath17,csv17,(int)g24.Value);}catch{
       pose24=lastPose;pair24=lastPair;face24=lastFace;skeleton24=lastSkeleton;
       saveNotice=" 本次门槛仅用于当前结果，保存失败。";
      }
      int removed=refreshTags24(bank,tags,selected17,ordered);
      show();status.Text="候选 "+tags.Length+" 项，可按姿势、互动、表情筛选。只加入勾选项。"+(removed>0?" 已移除未达新门槛的勾选 "+removed+" 项。":"")+saveNotice;
      return;
     }
     foreach(var item in tags)add17(bank,get(item,"tag"),"WD",Convert.ToDouble(item["score"]));
     show();status.Text="WD 通过门槛 "+threshold17+"% 的普通标签共 "+tags.Length+" 个。绿色为已有词，黄色为可能冲突。模型分数仅供复核。";
    }catch(Exception ex){status.Text="WD 未完成  "+ex.Message;}
    finally{working=false;page.Enabled=true;}
   };
   use.Click+=(o,e)=>{
    if(!unchanged()){status.Text="参考图已变更，请重新选择。";return;}
    string added=previous;var alerts=new List<string>();
    foreach(string v in ordered){string reason17=conflict17(added,v);if(reason17!="")alerts.Add(reason17+"  "+v);added=append17(added,v);}
    if(alerts.Count>0&&MessageBox.Show(w,"以下标签可能冲突，继续追加吗？\r\n"+string.Join("\r\n",alerts.Take(10)),"核对标签",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    commit(destination.SelectedIndex,string.Join(", ",ordered));w.Close();
   };
   w.FormClosing+=(o,e)=>{if(working)e.Cancel=true;};
   w.Shown+=async(o,e)=>{
    if(csv17!=""&&!preview)try{
     working=true;page.Enabled=false;status.Text="正在读入外部词库…";
     var words=new Dictionary<string,string>(en);bank=await Task.Run(()=>bank17(words,external17(csv17)));
    }catch(Exception ex){notice=ex.Message;}finally{working=false;page.Enabled=true;}
    refill();status.Text=notice!=""?notice:"勾选需要的词，右下角选择分类。WD 与 TXT 只提供候选，不会自动改词。已有词和冲突仅按当前英文词进行比对。";
    if(runWd&&reference&&!preview)w.BeginInvoke(new Action(()=>wd.PerformClick()));
   };
   if(preview)capture17(w,page,advanced?"tags24.png":"tags17.png");
   w.ShowDialog(parent);wait.Dispose();
  }
 }
}

