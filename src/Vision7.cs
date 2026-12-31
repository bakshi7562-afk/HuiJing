using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
partial class Studio{
 class Tag7{
  public bool learnedNow12,pairOk13;public bool? enabled13;public string notice12="";
  public int i,rank;
  public string zh,en,raw,group,why;
  public bool pick,blocked,foundation,reviewRequired;public string key,axis,source,verdict;
 }
 string personal7{get{return Path.Combine(dir,"personal7.json");}}
 Dictionary<string,string> mine7=new Dictionary<string,string>();
 Dictionary<string,string> lookup7=new Dictionary<string,string>();
 string warning7="";
 static string token7(string s){return Regex.Replace(key6(s).Trim(' ','.',';',':','。'),@"\s+"," ");}
 void register7(string z,string e){
  if(en.ContainsKey(z)||lookup7.ContainsKey(token7(e)))return;
  en[z]=e;cat[z]="个人词库";kind6[z]="个人";search6[z]=key6(z+" "+e+" 个人词库");reverse6[norm(e)]=z;lookup7[token7(e)]=z;
  counts6["个人词库"]=cat.Values.Count(t=>t=="个人词库");
 }
 void init7(){
  foreach(var p in en)lookup7[token7(p.Value)]=p.Key;
  terms8();
  try{
   if(File.Exists(personal7)){
    mine7=J().Deserialize<Dictionary<string,string>>(File.ReadAllText(personal7));
    foreach(var p in mine7)register7(p.Key,p.Value);
   }
  }catch{warning7="个人词库读取失败，已暂停写入。";}
 }
 void save7(string z,string e){
  if(warning7!="")throw new Exception(warning7);
  if(z.Length<1||z.Length>60||!rx(z,@"[\u4e00-\u9fff]")||e.Length>200||!rx(e,"[a-zA-Z]")||rx(e+z,@"[|,\r\n，<>]"))throw new Exception("请填一个简短中文名称和一条英文描述，去掉逗号、尖括号和竖线。");
  if(en.ContainsKey(z)||lookup7.ContainsKey(token7(e)))throw new Exception("名称或英文已存在。");
  var next=new Dictionary<string,string>(mine7);next.Add(z,e);write10(personal7,next);mine7=next;register7(z,e);
  if(!menu.Items.Contains("个人词库"))menu.Items.Add("个人词库");
 }
 static bool identity7(string s){
  string x=token7(s);
  return rx(x,@"\b(horns?|tails?|wings?|pointy ears?|pointed ears?|animal ears?|cat ears?|elf|elven|dragon|demon girl|fox girl|catgirl|heterochromia|bangs|ponytails?|twintails?|braids?|twin tails|hairstyle|haircut|named|cosplay|character name|identity|species|lora)\b|\b(?:black|brown|white|silver|blue|green|red|pink|yellow|orange|blond[e]?|brunette|golden?|gold|grey|gray|purple|violet|teal|turquoise|aqua|cyan|magenta|lavender|amber|hazel|crimson|emerald|ruby|sapphire|multicolored|two toned|long|short|curly|straight|wavy|platinum|dark|light|pale|bright|silver white|gradient|auburn|navy|navy blue|aquamarine|lilac|violet|cobalt|indigo|sapphire blue|burgundy|chestnut|mint|maroon|coral|rose gold|ash|ash blonde|scarlet|magenta|peach|ivory|copper|snow white|honey|olive|lavender|ice blue|turquoise|periwinkle|pastel|rainbow|blondish|brunet|ginger|multicoloured|two tone)\s+(?:colored )?(hair|eyes?|irises|pupils?|haired|eyed)\b|\b(hair|eyes?) (color|colour|is|are)\b|<lora:|发色|瞳色|兽耳|龙角|尖耳|尾巴|[绿蓝紫红金灰银黑白粉]发|[绿蓝紫红金灰银黑白粉]瞳");
 }
 static bool garment7(string s){return rx(token7(s),@"\b(dress(?:es)?|sleeves?|shirt|skirt|jacket|cardigan|blouse|jeans|pants|coat|outfits?|attire|clothes|clothing|formalwear|gowns?|tuxedos?|uniform|sweater|kimono|trousers|stockings|sandals|shoes|boots|pantyhose|hoodie|scarf|hat|hair ornament|crossbody bag)\b");}
 static bool doubt7(string s){return rx(token7(s),@"\b(maybe|perhaps|possibly|probably|uncertain|unclear|unknown|likely|seems?|appears?|might|or|possibly|guess|no|without|not|absent|unsure)\b|[?？]|可能|疑似|不确定|似乎|并非|不是|未见|看不清|没有|无法判断|不明显|不清楚|无明显|未出现|不可见|不在画面|不含");}
 void compose7(List<Tag7> items,string[] zh,string[] eng){
  for(int i=0;i<15;i++){
   var list=items.Where(a=>a.i==i&&a.pick&&!a.blocked).ToArray();
   eng[i]=string.Join(", ",list.Select(a=>a.en).Distinct(StringComparer.OrdinalIgnoreCase));
   zh[i]=string.Join("，",list.Select(a=>a.zh).Distinct());
  }
 }


 bool review7(Form parent,List<Tag7> items,bool test=false){
  using(var w=new Form{Text="绘境  ·  反推词库    /    5000 词 + "+extra8.Count+" 扩展 + 个人词库 + "+learned12.Count+" 自动词",Size=parent.Size,MinimumSize=new Size(px(860),px(550)),StartPosition=FormStartPosition.CenterParent,BackColor=bg,Font=Font}){
   var layout=grid(w,new float[]{100},new float[]{-50,100,-78,-54});
   var top=grid(layout,new float[]{56,-140,-140,44},new float[]{100});
   var status7=label(top,"");
   var actions23=btn(top,"动作与互动",()=>{},true);
   var structure=btn(top,"结构核对",()=>{});
   var filter=put(top,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   filter.Items.AddRange(new[]{"全部识别结果","高匹配 · 含未核对","中匹配 · 待核对","低匹配 · 含隔离项","词库外 · 模型原句","原图服装","已勾选","看图支持","复核存疑或有冲突","高匹配 · 尚未看图确认","仅看未核对的候选词","本次自动收录","双语复核未通过或缺失"});filter.SelectedIndex=0;
   int detailIndex25=filter.Items.Add("分区物件与双人动作 · 图文均通过");
   int motionIndex23=filter.Items.Add("姿势动作 · 含未选原句");
   actions23.Click+=(o,e)=>filter.SelectedIndex=filter.SelectedIndex==motionIndex23?0:motionIndex23;
   var g=put(layout,new DataGridView{AutoGenerateColumns=false,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=bg,GridColor=tone(61),BorderStyle=BorderStyle.None,EnableHeadersVisualStyles=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill});
   g.RowTemplate.Height=px(39);g.ColumnHeadersHeight=px(40);g.ColumnHeadersDefaultCellStyle.BackColor=tone(52);g.ColumnHeadersDefaultCellStyle.ForeColor=tone(220);
   g.DefaultCellStyle.BackColor=panel;g.DefaultCellStyle.ForeColor=tone(230);g.DefaultCellStyle.SelectionBackColor=slate;g.DefaultCellStyle.SelectionForeColor=Color.White;
   g.Columns.Add(new DataGridViewCheckBoxColumn{HeaderText="选",FillWeight=5,MinimumWidth=px(45)});
   string[] titles={"分类","匹配度","中文","英文提示词","依据","看图复核"};
   for(int j=0;j<titles.Length;j++)g.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=titles[j],FillWeight=new[]{12,9,18,31,14,11}[j],ReadOnly=true,SortMode=DataGridViewColumnSortMode.NotSortable});
   var original=box(layout,true);original.ReadOnly=true;
   Func<Tag7> current=()=>g.CurrentRow==null?null:g.CurrentRow.Tag as Tag7;
   g.SelectionChanged+=(o,e)=>{var a=current();if(a!=null)original.Text=labels[a.i]+"   ·   "+a.raw;};
   bool noReview=items.Any(a=>a.reviewRequired)&&items.All(a=>string.IsNullOrEmpty(a.verdict));
   string notice=items.Select(a=>a.notice12).FirstOrDefault(t=>t!="")??"";
   Action count=()=>status7.Text=notice!=""?notice:"已选 "+items.Count(a=>a.pick)+" / "+items.Count+"  ·  看图支持 "+items.Count(a=>a.verdict=="Y"&&!a.blocked)+"  ·  "+((items.Select(t=>t.enabled13).FirstOrDefault()??enable12)?"自动收录 "+items.Count(a=>a.learnedNow12):"收录已关")+"  ·  词库外 "+items.Count(a=>a.rank==3)+(noReview?"  ·  未复核，请手选":"")+warning7;
   bool filling=false;
   Action refresh=()=>{
    filling=true;g.Rows.Clear();original.Clear();int j=filter.SelectedIndex;
    actions23.Text=j==motionIndex23?"返回全部":"动作与互动 "+items.Count(a=>a.i==1&&!a.blocked&&a.source!="片段");
    var visible23=j==motionIndex23?items.Where(a=>a.i==1).OrderBy(a=>a.blocked?4:a.source=="片段"?3:a.verdict=="Y"?0:1):items.AsEnumerable();
    foreach(var a in visible23.Where(a=>j==detailIndex25&&extra25(a)||j==motionIndex23||j==0||j==a.rank+1||j==5&&a.i==7||j==6&&a.pick||j==7&&a.verdict=="Y"&&!a.blocked||j==8&&rx(a.why,"存疑|冲突|不符|疑点|核对持物|核对左右")||j==9&&a.rank==0&&a.verdict!="Y"||j==10&&!a.blocked&&a.source!="片段"&&string.IsNullOrEmpty(a.verdict)||j==11&&a.learnedNow12||j==12&&a.rank==3&&a.verdict=="Y"&&!a.pairOk13)){
     var row=g.Rows[g.Rows.Add(a.pick,adult24&&a.i==1?motionClass24(a.en):a.group,new[]{"高","中","低","词库外"}[a.rank],a.zh,a.en,a.why,reviewText11(a))];
     row.Tag=a;row.Cells[6].Style.ForeColor=a.verdict=="Y"&&!a.blocked?mint:a.verdict=="N"?Color.LightCoral:Color.Khaki;
      row.Cells[6].ToolTipText="看图复核由本地视觉模型判断，匹配度反映词库匹配和冲突情况。可手动选入未核对项。";
      row.Cells[0].ReadOnly=a.blocked;row.Cells[2].Style.ForeColor=new[]{mint,Color.Khaki,Color.LightCoral,Color.LightSkyBlue}[a.rank];
     if(a.blocked)row.DefaultCellStyle.ForeColor=tone(145);
    }
    filling=false;count();if(current()!=null)original.Text=labels[current().i]+"   ·   "+current().raw;
    if(j==motionIndex23&&g.Rows.Count==0)original.Text="本次未识别出动作。可回到参考图手填姿势动作，其他类别的选择仍保留。";
   };
   g.CurrentCellDirtyStateChanged+=(o,e)=>{if(g.IsCurrentCellDirty)g.CommitEdit(DataGridViewDataErrorContexts.Commit);};
   g.CellValueChanged+=(o,e)=>{if(filling||e.RowIndex<0||e.ColumnIndex!=0)return;var row=g.Rows[e.RowIndex];var a=row.Tag as Tag7;if(a!=null)a.pick=!a.blocked&&true.Equals(row.Cells[0].Value);count();};
   filter.SelectedIndexChanged+=(o,e)=>refresh();
   structure.Click+=(o,e)=>structure42(w,items,refresh);
   var bar=grid(layout,new float[]{12,14,15,15,20,9,15},new float[]{100});
   btn(bar,"恢复默认",()=>{foreach(var a in items)a.pick=automatic11(a);refresh();});
   var extraItems25=new List<Tag7>();
   var more25=btn(bar,"补选细节 "+items.Count(extra25),()=>{});
   more25.Enabled=items.Any(extra25);
   more25.Click+=(o,e)=>{
    if(extraItems25.Count>0){
     foreach(var a in extraItems25)a.pick=false;
     extraItems25.Clear();more25.Text="补选细节 "+items.Count(extra25);
    }else{
     extraItems25.AddRange(items.Where(a=>extra25(a)&&!a.pick));
     foreach(var a in extraItems25)a.pick=true;
     if(extraItems25.Count>0)more25.Text="撤销补选";
    }
    filter.SelectedIndex=detailIndex25;refresh();
   };
   btn(bar,"补选全图原句",()=>{foreach(var a in items.Where(a=>a.i!=7&&(a.learnedNow12&&a.source=="全图"||a.rank==3&&(a.why=="全图原句"||a.why=="看图支持 · 库外"))))a.pick=true;filter.SelectedIndex=6;refresh();});
   btn(bar,"切换原图服装",()=>{bool on=!items.Any(a=>a.i==7&&a.pick);foreach(var a in items.Where(a=>a.i==7&&!a.blocked&&a.rank!=2&&a.verdict!="C"&&a.verdict!="U"))a.pick=on;filter.SelectedIndex=5;refresh();});
   btn(bar,"当前词加入个人词库",()=>{
    var a=current();if(a==null||a.blocked||a.rank!=3){MessageBox.Show(w,"请先点选一条蓝色的词库外描述。");return;}
    using(var d=new Form{Text="保存个人词条",Font=Font,BackColor=bg,Size=new Size(px(620),px(300)),StartPosition=FormStartPosition.CenterParent}){
     var f=grid(d,new float[]{100},new float[]{20,20,20,20,20});label(f,"中文名称 · 请核对是否只对应下方英文");var z=box(f);z.Text=a.zh=="待补中文"?"":a.zh;label(f,"英文描述");var t=box(f);t.Text=a.en;
     btn(f,"保存到本机",()=>{try{save7(z.Text.Trim(),t.Text.Trim());a.zh=z.Text.Trim();a.en=t.Text.Trim();a.group="个人词库";a.rank=1;a.why="手动收录";d.Close();refresh();}catch(Exception ex){MessageBox.Show(d,ex.Message);}},true);d.ShowDialog(w);
    }
   });
   btn(bar,"取消",()=>w.Close());
   var apply=btn(bar,"确认所选",()=>{if(items.Any(a=>a.pick))w.DialogResult=DialogResult.OK;else MessageBox.Show(w,"请先勾选要保留的提示词。");},true);
   refresh();
   if(test){w.Opacity=0;w.ShowInTaskbar=false;w.Shown+=(o,e)=>{for(int f=1;f<filter.Items.Count;f++)filter.SelectedIndex=f;filter.SelectedIndex=0;apply.PerformClick();};}
   return w.ShowDialog(parent)==DialogResult.OK;
  }
 }
 string[] conflicts7(){
  var alerts=new List<string>();if(name=="")return alerts.ToArray();
  if(!string.IsNullOrEmpty(refEn[7])&&split(role).Any(garment7))alerts.Add("原图和角色都有服装词，请核对服装或切换自由换装。");
  foreach(var word in split(refs+","+custom.Text+","+string.Join(",",selected.Where(z=>en.ContainsKey(z)&&cat[z]!="负面").Select(z=>en[z])))){
   var k=slot(plain6(word));if(k!=""&&split(role).Any(r=>slot(r)==k&&norm(r)!=norm(plain6(word))))alerts.Add("与当前角色特征冲突："+word);
  }
  return alerts.Distinct().ToArray();
 }
 void testVision7(){
  var log=new List<string>();Action<bool,string> ok=(v,s)=>log.Add((v?"PASS ":"FAIL ")+s);
  try{
   string raw="scene|面包店|bakery\npose|指向草莓挞|pointing at a strawberry tart\nprops|牛角包和蛋挞|croissant, egg tart, no muffins, glass display cabinet, croissant on a striped dish\nlight|右后方逆光|backlight from rear right\nclothes|衣服|ivory crossbody bag\nvisible|旧角色|green hair, bright blue eyes, dragon horns, si_endfield\ndetail|pose|握托盘|holding the patterned tray on the right\nevidence|props|牛角包|croissant\npaint|可能是水彩|maybe watercolor";
   var list=match7(raw);var c=new string[15];var e=new string[15];compose7(list,c,e);
   ok(e[0]=="bakery"&&e[3]=="croissant, egg tart, glass display case"&&e[4]=="backlight from rear right","bakery objects and lighting");
   ok(list.Count(a=>a.blocked)==4&&e[11]==""&&e[7]=="","identity and clothing");
   ok(list.Any(a=>a.rank==1&&!a.pick)&&list.Any(a=>a.rank==3&&!a.pick)&&list.Any(a=>a.rank==2&&!a.pick),"confidence");
   ok(list.Any(a=>a.en=="croissant"&&a.why=="多次一致")&&list.Any(a=>a.en.Contains("patterned tray")),"crop and audit");
   ok(!identity7("rim light on hair")&&!identity7("eyes on the piano keys"),"preserve light and gaze");
   ok(!match7("props|牛角包|egg tart").Any(a=>a.pick),"bilingual conflict");
   ok(review7(this,list,true),"review window");
   save7("试验条纹托盘","patterned test tray");ok(match7("props|试验条纹托盘|patterned test tray").Single().pick&&File.Exists(personal7),"personal");
   init7();ok(mine7.ContainsKey("试验条纹托盘")&&matches6("patterned test tray").Contains("试验条纹托盘"),"personal reload");
   ok(match7("scene|面包店|small bakehouse").Any(a=>a.en=="bakery"&&!a.pick),"Chinese candidate");
   refEn[0]="bakery, green hair, dragon horns";refEn[1]="pointing at a strawberry tart";refEn[7]="white dress";
   var model=new Model{path="mock.safetensors"};var spec=new[]{"new_token","silver hair","blue dress"};
   load83(model,spec,1);ok(refEn[7]=="white dress"&&!role.Contains("blue dress")&&!refs.Contains("green hair")&&!refs.Contains("horns")&&refs.Contains("pointing"),"replace identity, keep outfit and action");
   load83(model,spec,0);ok(refEn[7]==""&&role.Contains("blue dress")&&refs.Contains("bakery"),"replace outfit");
   custom.Text="black hair";ok(conflicts7().Length>0,"manual conflict");
   ok(match7("gaze|皱着眉头|scowling").All(a=>a.en!="owl"),"word boundaries");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testVision.log",log);
 }
}
