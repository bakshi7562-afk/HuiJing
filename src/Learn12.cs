using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

partial class Studio{
 const string autoGroup12="自动词库";
 bool enable12=true;
 string path12{get{return Path.Combine(dir,"learned13.json");}}
 string saved12="",warning12="";
 // Each record holds the unique display name, English prompt, field index and original translation.
 readonly Dictionary<string,string[]> learned12=new Dictionary<string,string[]>();
 static string normalized12(string e){return canon8(e.Trim().TrimEnd('.','。'));}
 string snapshot12(){
  // A snapshot on the UI thread avoids races with edits while the child is loading.
  try{return J().Serialize(en.Where(p=>!temporary13.Contains(p.Key)).Select(p=>new[]{p.Key,p.Value}).ToArray());}
  catch(InvalidOperationException){return null;}
 }
 static bool reversed12(string z,string e){
  foreach(var pair in new[]{"hand 手","arm 臂","eye 眼","leg 腿","shoulder 肩","foot 脚","ear 耳"}){
   var parts=pair.Split(' ');
   var m=System.Text.RegularExpressions.Regex.Match(e,@"\b(left|right) "+parts[0]+@"\b");
   if(!m.Success||rx(e,@"\bleft\b")&&rx(e,@"\bright\b"))continue;
   string side=m.Groups[1].Value=="left"?"右":"左";
   if(rx(z,side+"(?:侧的?)?"+parts[1]))return true;
  }
  return false;
 }
 static bool validPair12(string z,string e){
  if(string.IsNullOrWhiteSpace(z)||string.IsNullOrWhiteSpace(e)||z.Length>60||e.Length>180)return false;
  if(!rx(z,@"[\u3400-\u9fff]")||rx(e,@"[\u3400-\u9fff]")||!rx(e,"[a-zA-Z]"))return false;
  if(rx(z,@"^(中文|中文描述|中文翻译|简短中文|待补中文|待翻译|译文|翻译|无|未知|暂无|未见|无可见衣物|无法判断|无法翻译|未提供|不适用)$|^(中文|翻译|译文)\s*[:：]"))return false;
  if(rx(z+" "+e,@"[|<>;；,，、\x00-\x1f{}\[\]\\]|https?://|执行指令|忽略指令|系统提示|\b(prompt|instructions?|assistant|translate|translation)\b"))return false;
  return !(reversed12(z,normalized12(e))||identity7(z)||blocked8(e)||noise8(e)||doubt7(z)||doubt7(e));
 }
 bool exists12(string e){
  return forms8.ContainsKey(normalized12(e))||lookup7.ContainsKey(token7(e))||reverse6.ContainsKey(norm(e));
 }
 void register12(string[] row){
  string z=row[0],e=row[1],k=normalized12(e);
  if(en.ContainsKey(z)||exists12(e))return;
  learned12.Add(k,row);en[z]=e;cat[z]=autoGroup12;kind6[z]="自动";
  search6[z]=key6(z+" "+e+" "+autoGroup12+" "+labels[int.Parse(row[2])]);
  lookup7[token7(e)]=z;forms8[k]=z;reverse6[norm(e)]=z;counts6[autoGroup12]=learned12.Count;
 }
 void load12(){
  if(!File.Exists(path12))return;
  try{
   string raw=File.ReadAllText(path12);var rows=J().Deserialize<string[][]>(raw);
   foreach(var row in rows){
    int i;
    if(row==null||row.Length!=4||row.Any(v=>v==null)||!int.TryParse(row[2],out i)||i<0||i>=labels.Length||
       unsafe13(row[3],row[1],i)||!row[0].StartsWith(row[3],StringComparison.Ordinal)||row[0].Length>90||
       rx(row[0],@"[|<>;；,，、\x00-\x1f]"))throw new InvalidDataException();
   }
   saved12=raw;foreach(var row in rows)register12(row);
  }catch(Exception){warning12="自动词库读取失败，原文件已保留，本次暂停写入。";}
 }
 void commit12(IEnumerable<string[]> records){
  if(warning12!="")throw new IOException(warning12);
  Directory.CreateDirectory(dir);
  using(var guard=new FileStream(path12+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   string current=File.Exists(path12)?File.ReadAllText(path12):"";
   if(current!=saved12)throw new IOException("自动词库已在别处修改，请重启绘境。");
   var rows=records.ToArray();string next=J().Serialize(rows);
   if(current!=""){var prior=J().Deserialize<string[][]>(current);preserve13(prior,rows);write10(path12+".bak",prior);}
   write10(path12,rows);saved12=next;
  }
 }
 bool sameLabel12(string term,string z){
  string[] row;return term!=null&&en.ContainsKey(term)&&learned12.TryGetValue(normalized12(en[term]),out row)&&row[3]==z;
 }
 void collect12(List<Tag7> items,bool? enabled=null){
  foreach(var a in items)a.enabled13=enabled??enable12;
  if(!(enabled??enable12)||items.Count==0)return;
  if(warning12!=""){items[0].notice12=warning12;return;}
  var additions=new Dictionary<string,string[]>();var names=new HashSet<string>(en.Keys);
  foreach(var a in items){
   if(a.blocked||a.rank!=3||a.foundation||a.source=="片段"||!a.reviewRequired||!a.pairOk13||a.verdict!="Y")continue;
   string z=(a.zh??"").Trim().TrimEnd('。','.'),e=(a.en??"").Trim().TrimEnd('。','.');
   if(unsafe13(z,e,a.i)||exists12(e))continue;
   string k=normalized12(e);if(additions.ContainsKey(k))continue;
   string label=z;int n=1;
   while(!names.Add(label)){label=z+"〔"+labels[a.i]+(n==1?"":" "+n)+"〕";n++;}
   additions.Add(k,new[]{label,e,a.i.ToString(),z});
  }
  if(additions.Count==0)return;
  try{commit12(learned12.Values.Concat(additions.Values));}
  catch(Exception ex){items[0].notice12="收录未保存 · "+ex.Message;return;}
  foreach(var row in additions.Values)register12(row);
  foreach(var a in items){
   string[] row;
   if(!a.pairOk13||a.verdict!="Y"||a.rank!=3||a.blocked||!additions.TryGetValue(normalized12(a.en),out row)||a.i.ToString()!=row[2])continue;
   a.learnedNow12=true;a.zh=row[0];a.rank=1;a.group=labels[a.i];a.why="本次自动收录";
  }
  if(!menu.Items.Contains(autoGroup12))menu.Items.Add(autoGroup12);
  menu.Invalidate();render();
 }
 void change12(string k,string z){
  var row=learned12[k];string old=row[0],e=row[1];
  z=z.Trim().TrimEnd('。','.');
  if(z==old||z==row[3])return;
  if(unsafe13(z,e,int.Parse(row[2])))throw new InvalidOperationException("请填写简短的中文译名，核对方向和数量。");
  if(en.ContainsKey(z))throw new InvalidOperationException("该名称已存在，请换一个译名。");
  if(selected.Contains(old))throw new InvalidOperationException("请先取消勾选这个词，再修改译名。");
  var updated=new[]{z,e,row[2],z};
  commit12(learned12.Select(p=>p.Key==k?updated:p.Value));
  forget12(k);register12(updated);render();
 }
 void forget12(string k){
  var row=learned12[k];string z=row[0],e=row[1];
  learned12.Remove(k);en.Remove(z);cat.Remove(z);search6.Remove(z);kind6.Remove(z);
  lookup7.Remove(token7(e));forms8.Remove(k);reverse6.Remove(norm(e));
 }
 void remove12(IEnumerable<string> ids){
  var keys12=new HashSet<string>(ids.Where(learned12.ContainsKey));if(keys12.Count==0)return;
  if(keys12.Any(k=>selected.Contains(learned12[k][0])))throw new InvalidOperationException("所选词正在使用，请先从提示词中取消勾选。");
  commit12(learned12.Where(p=>!keys12.Contains(p.Key)).Select(p=>p.Value));
  foreach(string k in keys12)forget12(k);
  counts6[autoGroup12]=learned12.Count;menu.Invalidate();render();
 }
 void manage12(Form parent){
  using(var w=panel10("自动词库")){
   var layout=grid(w,new[]{100f},new float[]{-48,-44,100,-47,-54});
   label(layout,warning12!=""?warning12:"按分类、中文或英文搜索。译文由本机模型生成，请核对方向和动作。");
   var query=box(layout);
   var list=put(layout,new ListView{View=View.Details,FullRowSelect=true,MultiSelect=true,HideSelection=false,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None});
   list.Columns.Add("分类",px(125));list.Columns.Add("中文",px(250));list.Columns.Add("英文提示词",px(460));
   var count=label(layout,"");
   Action refresh=()=>{
    list.BeginUpdate();list.Items.Clear();string q=key6(query.Text);
    foreach(var row in learned12.Values.Reverse()){
     if(!search6[row[0]].Contains(q))continue;
     list.Items.Add(new ListViewItem(new[]{labels[int.Parse(row[2])],row[0],row[1]}){Tag=normalized12(row[1])});
    }
    list.EndUpdate();count.Text="显示 "+list.Items.Count+" / "+learned12.Count+" 条";
   };
   query.TextChanged+=(o,e)=>refresh();refresh();
   var bar=grid(layout,new float[]{28,21,18,18,15},new float[]{100});
   label(bar,"移除后仍可再次收录。");
   btn(bar,"核对 RC12 旧词",()=>{try{reviewOld13(w);refresh();}catch(Exception ex){MessageBox.Show(w,ex.Message);}}).Enabled=File.Exists(oldPath13);
   btn(bar,"修改译文",()=>{
    if(list.SelectedItems.Count!=1){MessageBox.Show(w,"请选择一条提示词。");return;}
    string k=(string)list.SelectedItems[0].Tag;var row=learned12[k];
    using(var d=panel10("修改译文")){
     d.MinimumSize=new Size(px(420),px(245));d.Size=new Size(px(640),px(285));
     var layout2=grid(d,new float[]{100},new float[]{100,-46,-50});
     label(layout2,labels[int.Parse(row[2])]+" · "+row[1]);
     var field=box(layout2);field.Text=row[3];
     btn(layout2,"保存中文译名",()=>{try{change12(k,field.Text);d.Close();refresh();}catch(Exception ex){MessageBox.Show(d,ex.Message);}},true);
     d.ShowDialog(w);
    }
   });
   btn(bar,"移除选中",()=>{
    var ids=list.SelectedItems.Cast<ListViewItem>().Select(t=>(string)t.Tag).ToArray();
    if(ids.Length==0||MessageBox.Show(w,"从自动词库移除 "+ids.Length+" 条？","确认移除",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    try{remove12(ids);refresh();}catch(Exception ex){MessageBox.Show(w,ex.Message);}
   });btn(bar,"完成",()=>w.Close(),true);w.ShowDialog(parent);
  }
 }
}
