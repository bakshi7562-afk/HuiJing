using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
partial class Studio{
 const int pageSize6=48;
 int page6;
 ComboBox type6;
 Label index6;
 Button earlier6,later6;
 Dictionary<string,string> reverse6=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,string> search6=new Dictionary<string,string>();
 Dictionary<string,string[]> adjacent6=new Dictionary<string,string[]>();
 Dictionary<string,string> kind6=new Dictionary<string,string>();
 Dictionary<string,int> counts6=new Dictionary<string,int>();
 static string key6(string s){return norm(s).Replace('-',' ').Trim();}
 void loadBank6(){
  foreach(var pair in en){
   reverse6.Add(norm(pair.Value),pair.Key);
   search6.Add(pair.Key,key6(pair.Key+" "+pair.Value+" "+cat[pair.Key]));
  }
  using(var r=new StreamReader(typeof(Studio).Assembly.GetManifestResourceStream("links6"))){
   while(!r.EndOfStream){
    var a=r.ReadLine().Split('|');kind6.Add(a[0],a[1]);adjacent6.Add(a[0],a[2].Split(' '));
   }
  }
  counts6=cat.Values.GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
 }
 string cn(string x){string z;return reverse6.TryGetValue(norm(x),out z)?z:x;}
 IEnumerable<string> related6(List<string> picked){
  var valid=picked.Where(x=>adjacent6.ContainsKey(x)).Reverse().ToArray();
  if(valid.Length==0)return new string[0];
  return valid.SelectMany((z,i)=>adjacent6[z].Select((other,j)=>new{other,score=(i==0?24:12)-j}))
   .GroupBy(a=>a.other).OrderByDescending(g=>g.Sum(v=>v.score)).Select(g=>g.Key);
 }
 void pager6(Control center){
  var row=grid(center,new float[]{30,21,28,21},new float[]{100});
  type6=put(row,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
  type6.Items.AddRange(new[]{"全部类型","基础词","组合短语","视觉扩展","个人词库","自动词库"});type6.SelectedIndex=0;
  earlier6=action8(row,"上一页","",()=>{if(page6>0){page6--;render();}},1);
  index6=title8(row,"",9,false);
  later6=action8(row,"下一页","",()=>{page6++;render();},1);
  type6.SelectedIndexChanged+=(o,e)=>{page6=0;render();};
 }
 string[] matches6(string q){
  var all=en.Keys.Where(z=>!temporary13.Contains(z));
  if(type6.SelectedIndex>0)all=all.Where(z=>kind6[z]==(new[]{"","基础","组合","扩展","个人","自动"}[type6.SelectedIndex]));
  string text=key6(q);
  if(text=="可颂")text="牛角包";
  if(text=="二次元")text="动漫";
  if(text=="烘焙店")text="面包店";
  if(text=="灰色眼睛")text="灰瞳";
  if(text=="grey eyes"||text=="gray eyes")text="grey eyes";
  if(text==""&&type6.SelectedIndex==5)return all.ToArray();
  if(text=="")return all.Where(z=>cat[z]==category).ToArray();
  if(text=="gray hair")text="grey hair";
  var parts=text.Split(new[]{' ','\t','　'},StringSplitOptions.RemoveEmptyEntries);
  return all.Where(z=>parts.All(k=>search6[z].Contains(k))).OrderBy(z=>z==text||key6(en[z])==text?0:
   z.StartsWith(text)||key6(en[z]).StartsWith(text)?1:z.Contains(text)||key6(en[z]).Contains(text)?2:3)
   .ThenBy(z=>kind6[z]=="基础"?0:1).ThenBy(z=>z.Length).ToArray();
 }
 int display6(string q,Action<string> toggle){
  var list=matches6(q);int pages=Math.Max(1,(list.Length+pageSize6-1)/pageSize6);
  page6=Math.Max(0,Math.Min(pages-1,page6));
  index6.Text="  "+(page6+1)+" / "+pages+" 页";earlier6.Enabled=page6>0;later6.Enabled=page6<pages-1;
  foreach(var x in list.Skip(page6*pageSize6).Take(pageSize6)){
   var b=btn(words,(selected.Contains(x)?"✓ ":"")+x,()=>toggle(x),selected.Contains(x));
   tip.SetToolTip(b,x+"  ·  "+en[x]+"\r\n"+cat[x]+"   /   "+kind6[x]);
  }
  return list.Length;
 }
 void testBank6(){
  var log=new List<string>();Action<bool,string> check=(ok,s)=>log.Add((ok?"PASS ":"FAIL ")+s);
  try{
   check(matches6("可颂").Contains("牛角包")&&matches6("二次元").Contains("日系动漫"),"aliases");
   check(en.Count-extra8.Count==5000&&reverse6.Count==en.Count&&counts6.Count==48&&extra8.Count>0,"unique");
   check(en.All(p=>cn(p.Value)==p.Key&&cn(p.Value.Replace(' ','_'))==p.Key),"translation");
   check(en.Keys.Except(extra8).All(z=>adjacent6[z].Length>=3&&adjacent6[z].All(t=>en.ContainsKey(t)&&t!=z)),"relations");
   check(en.Keys.Where(z=>kind6[z]=="基础").Count()==2124,"basic terms");
   check(matches6("strawberry_tart").Contains("指向草莓挞")&&matches6("手 咖啡杯").Contains("左手拿咖啡杯"),"search");
   foreach(string z in counts6.Keys){category=z;if(matches6("").Length!=counts6[z])throw new Exception(z);}
   check(true,"all categories");
   category="户外场景";page6=0;render();check(later6.Enabled&&words.Controls.Count==48,"paging");
   page6=999;render();check(!later6.Enabled&&words.Controls.Count>0&&words.Controls.Count<=48,"last page");
   type6.SelectedIndex=2;check(matches6("牛角包").All(z=>kind6[z]=="组合"),"phrase filter");
   type6.SelectedIndex=0;search.Text="面包店";check(words.Controls[0].Text=="面包店","exact match");
   selected.Clear();selected.Add("面包店");render();
   check(recs.Controls.Cast<Control>().Any(c=>c.Text.Contains("展示柜"))&&selected.Count==1,"suggest only");
   selected.AddRange(new[]{"上层陈列牛角包","拳头托腮","弹钢琴","悬空手"});render();
   check(positive().Contains("croissant on the top display shelf")&&positive().Contains("chin resting on fist")&&positive().Contains("playing piano")&&!positive().Contains("detached hands")&&negative().Contains("detached hands"),"output and negatives");
   var a=snapshot10();selected.Clear();load6(J().Deserialize<string[]>(a));check(selected.Count==5,"plan");
  }catch(Exception ex){log.Add("FAIL "+ex);}
  File.WriteAllLines("testBank.log",log);
 }
}

