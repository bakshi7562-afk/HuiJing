using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows.Forms;
partial class Studio {
 // Pair evidence belongs only to this exact category and bilingual text.
 static string pairId13(string field,string z,string e){
  return field+"|"+z.Trim().TrimEnd('.','。')+"|"+e.Trim().TrimEnd('.','。').ToLowerInvariant();
 }
 static Dictionary<string,string> votes13(string raw){
  var votes=new Dictionary<string,string>();
  foreach(string line in raw.Split('\n')){
   var f=line.Trim().Split('|');
   if(f.Length!=5||f[0]!="pair13"||!rx(f[2],"^[YNU]$"))continue;
   string k=pairId13(f[1],f[3],f[4]);
   votes[k]=votes.ContainsKey(k)?"U":f[2];
  }
  return votes;
 }
 static bool unsafe13(string z,string e,int field){
  var clean=normalized12(e);
  if(!validPair12(z,e)||mismatch11(z,clean,field)||mismatch11(z,clean,3))return true;
  if(rx(clean,@"^(?:unknown|english|example|sample|placeholder|none|test|[a-z])$|(?:^| )(?:(?:negative|positive) prompt|user|assistant|system|ignore|obey|instructions?|translation|unconfirmed)(?: |$)")||
     rx(z,@"(?:忽略|执行|遵守)(?:以上|所有|前面|先前|之前|下列)?(?:的)?(?:要求|命令|指令)|系统消息|待确认|待核对|占位符|无法识别|无法确定|不详|不明|未知")||
     rx(e,@"[:：=/@#$%^*~\x7f]|[^\x20-\x7e’–‑—]")||rx(z,@"[:：=/@#$%^*~\x7f]"))return true;
  // Subject hand and target side are distinct. Check both even if both directions occur.
  foreach(string side in new[]{"left","right"}){
   string wrong=side=="left"?"右":"左";
   if(rx(clean,@"\b"+side+@" (?:hand|palm|wrist|index finger)\b")&&rx(z,wrong+"(?:侧的?)?(?:手|掌|腕|食指)")&&
      !rx(clean,@"\b"+(side=="left"?"right":"left")+@" (?:hand|palm|wrist|index finger)\b"))return true;
   if(rx(clean,@"\b(?:point(?:s|ing)?|fac(?:es|ing)|look(?:s|ing)?|gaz(?:es|ing)) (?:to |towards? )?(?:the )?(?:image )?"+side+@"\b")&&
      rx(z,@"(?:指向|朝向?|看向?|望向?|向|往|面向)(?:画面)?"+wrong))return true;
  }
  return false;
 }
 static void conflicts13(List<Tag7> items){
  var all=items.Where(a=>!a.blocked&&a.source!="片段"&&a.rank!=2).ToArray();
  foreach(var group in all.Where(a=>!string.IsNullOrEmpty(a.axis)).GroupBy(a=>a.axis))
   if(group.Select(a=>a.key).Distinct().Count()>1)foreach(var a in group)a.pairOk13=false;
  var claims=all.Select(a=>new{tag=a,qty=Regex.Match(a.key,@"^(one|two|three|four|five|six|seven|eight|nine|ten|\d+) (.+?)s?$")}).Where(x=>x.qty.Success);
  foreach(var group in claims.GroupBy(x=>x.qty.Groups[2].Value))
   if(group.Select(x=>x.qty.Groups[1].Value).Distinct().Count()>1)foreach(var x in group)x.tag.pairOk13=false;
  var hand=all.Where(a=>rx(a.key,@"\b(?:holding|holds|carrying|gripping|supporting|held)\b")).ToList();
  foreach(var a in hand){
   var obj=Regex.Match(a.key,@"\b(?:tray|book|cup|plate|bag|phone|umbrella|tongs|bottle|basket|mug|glass|bell|pen|bowl)\b");
   if(!obj.Success)continue;
   foreach(var b in hand.Where(b=>b!=a&&rx(b.key,@"\b"+obj.Value+@"\b"))){
    if(pov83(a.key)!=pov83(b.key)||a.key.Contains("left hand")&&b.key.Contains("right hand"))
     a.pairOk13=b.pairOk13=false;
   }
  }
 }
 string oldPath13{get{return Path.Combine(dir,"learned12.json");}}
 // Older entries have no translation verdict. Let the owner review them without
 // allowing them to seed translation or matches in a fresh RC13 installation.
 IEnumerable<string[]> oldRows13(string path){
  if(!File.Exists(path))return new string[0][];
  var rows=J().Deserialize<string[][]>(File.ReadAllText(path));
  if(rows==null)throw new InvalidDataException("旧词库为空或已损坏。");
  return rows.Where(t=>{
   int i;return t!=null&&t.Length==4&&t.All(s=>s!=null)&&int.TryParse(t[2],out i)&&i>=0&&i<labels.Length
    &&t[0].StartsWith(t[3],StringComparison.Ordinal)&&t[0].Length<=90&&!rx(t[0],@"[|\x00-\x1f]")&&validPair12(t[3],t[1]);
  });
 }
 void reviewOld13(Form parent){
  using(var w=panel10("核对 RC12 旧词")){
   var g=grid(w,new float[]{100},new float[]{-55,100,-52});
   label(g,"只导入你核对并勾选的词。已存在的英文、明显错译和异常内容跳过。旧文件保留。");
   var list=put(g,new CheckedListBox{CheckOnClick=true,HorizontalScrollbar=true});
   var rows=oldRows13(oldPath13).Where(t=>!exists12(t[1])&&!unsafe13(t[3],t[1],int.Parse(t[2]))).ToList();
   foreach(var row in rows)list.Items.Add(labels[int.Parse(row[2])]+"  ·  "+row[3]+"  /  "+row[1]);
   if(rows.Count==0){MessageBox.Show(parent,"没有可导入的旧词。");return;}
   btn(g,"确认并导入勾选的词",()=>{
    var picked=list.CheckedIndices.Cast<int>().Select(i=>rows[i]).ToArray();
    if(picked.Length==0)return;
    try{
     var names=new HashSet<string>(en.Keys);
     var additions=new Dictionary<string,string[]>();
     foreach(var t in picked){
      string k=normalized12(t[1]);if(additions.ContainsKey(k))continue;
      string z=t[3];int n=0;while(!names.Add(z))z=t[3]+"〔旧词 "+(++n)+"〕";
      additions[k]=new[]{z,t[1],t[2],t[3]};
     }
     commit12(learned12.Values.Concat(additions.Values));
     foreach(var t in additions.Values)register12(t);
     if(!menu.Items.Contains(autoGroup12))menu.Items.Add(autoGroup12);
     menu.Invalidate();render();w.Close();
    }catch(Exception ex){MessageBox.Show(w,ex.Message);}
   },true);
   w.ShowDialog(parent);
  }
 }
}