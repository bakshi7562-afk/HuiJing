using System;
using System.Text;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Collections.Generic;
partial class Studio {
 const string tag13="@words13:";
 readonly HashSet<string> temporary13=new HashSet<string>();
 string aliasesPath13{get{return Path.Combine(dir,"planAliases13.json");}}
 static string termId13(string e,string polarity){
  using(var hash=SHA256.Create())
   return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(polarity+"\n"+e)));
 }
 string polarity13(string z){return cat[z]=="负面"?"-":"+";}
 string[] capture13(string z){
  string e=en[z],p=polarity13(z);
  return new[]{termId13(e,p),z,e,p,weights.ContainsKey(z)?weights[z].ToString():""};
 }
 // Save prior labels for pre-RC13 plans. This file never feeds matching, search,
 // translation or suggestions. Caller already holds the lexicon write lock.
 void preserve13(string[][] current,string[][] next){
  var retained=new HashSet<string>(next.Select(r=>r[0]));
  var removed=current.Where(r=>!retained.Contains(r[0])).ToArray();
  if(removed.Length==0)return;
  var aliases=oldRows13(aliasesPath13).Concat(removed).GroupBy(r=>r[0]+"|"+r[1]).Select(g=>g.First()).ToArray();
  write10(aliasesPath13,aliases);
 }
 Dictionary<string,List<string>> legacyNames13(){
  var names=new Dictionary<string,List<string>>();
  foreach(string path in new[]{aliasesPath13,oldPath13,oldPath13+".bak",path12+".bak"}){
   try{
    foreach(var r in oldRows13(path)){
     if(!names.ContainsKey(r[0]))names[r[0]]=new List<string>();
     if(!names[r[0]].Contains(r[1]))names[r[0]].Add(r[1]);
    }
   }catch(Exception){/* an unreadable backup cannot establish a mapping */}
  }
  return names;
 }
 class Selection13{
  public List<string> names=new List<string>();
  public Dictionary<string,int> levels=new Dictionary<string,int>();
  public Dictionary<string,string[]> transient=new Dictionary<string,string[]>();
 }
 Selection13 prepare13(string[] a){
  var result=new Selection13();
  int offset=a[3]=="@05"||a[3]=="@04"?5:3;
  var terms=a.Skip(offset).Where(t=>!String.IsNullOrEmpty(t)&&!t.StartsWith(tagRC10,StringComparison.Ordinal)).ToArray();
  var tags=terms.Where(t=>t.StartsWith(tag13,StringComparison.Ordinal)).ToArray();
  if(tags.Length>1)throw new InvalidDataException("方案有重复的词条快照。");
  var legacy=terms.Where(t=>!t.StartsWith(tag13,StringComparison.Ordinal)).ToArray();
  var rows=new List<string[]>();
  if(tags.Length==1){
   var snapshot=J().Deserialize<string[][]>(tags[0].Substring(tag13.Length));
   if(snapshot==null||snapshot.Length!=legacy.Length)throw new InvalidDataException("方案词条数与快照不一致。");
   for(int i=0;i<snapshot.Length;i++){
    var r=snapshot[i];
    if(r==null||r.Length!=5||r.Any(s=>s==null)||String.IsNullOrWhiteSpace(r[1])||String.IsNullOrWhiteSpace(r[2])||
       r[1].Length>160||r[2].Length>512||rx(r[1]+r[2],@"[\x00-\x1f|]")||(r[3]!="+"&&r[3]!="-")||
       termId13(r[2],r[3])!=r[0]||r[1]+(r[4]==""?"":"|"+r[4])!=legacy[i])
     throw new InvalidDataException("词条快照损坏，已保留当前方案。");
    rows.Add(r);
   }
  }else if(legacy.Length>0){
   var history=legacyNames13();var missing=new List<string>();
   foreach(string t in legacy){
    var bits=t.Split('|');string z=bits[0],e=null,p="+";
    if(bits.Length>2)throw new InvalidDataException("旧词条格式错误。");
    if(en.ContainsKey(z)&&!temporary13.Contains(z)){e=en[z];p=polarity13(z);}
    List<string> choices;
    if(history.TryGetValue(z,out choices)){
     if(choices.Count!=1||e!=null&&e!=choices[0]){missing.Add(z+"（重名）");continue;}
     e=choices[0];
    }
    if(e==null){missing.Add(z);continue;}
    rows.Add(new[]{termId13(e,p),z,e,p,bits.Length==2?bits[1]:""});
   }
   if(missing.Count!=0)throw new InvalidDataException("旧方案缺少可确认的英文词，当前内容未改变。请检查原词库或备份 · "+string.Join("、",missing.Take(12)));
  }
  var seen=new HashSet<string>();
  foreach(var row in rows){
   if(!seen.Add(row[0]))throw new InvalidDataException("方案存在重复词条。");
   string z=row[1],e=row[2],p=row[3];
   if(!en.ContainsKey(z)||temporary13.Contains(z)||en[z]!=e||polarity13(z)!=p){
    string match;
    if(reverse6.TryGetValue(norm(e),out match)&&en[match]==e&&polarity13(match)==p)z=match;
    else{
     // Snapshot-only chips never become dictionary entries.
     string label=z.EndsWith("〔方案〕",StringComparison.Ordinal)?z:z+"〔方案〕";
     z=label;int i=1;
     while((en.ContainsKey(z)&&!temporary13.Contains(z))||result.transient.ContainsKey(z))z=label+(++i);
     result.transient[z]=new[]{e,p};
    }
   }
   result.names.Add(z);
   if(row[4]!=""){
    int weight;
    if(!int.TryParse(row[4],out weight)||weight<1||weight>30)throw new InvalidDataException("方案词条权重超出范围。");
    result.levels.Add(z,weight);
   }
  }
  return result;
 }
 void prune13(bool all){
  foreach(string z in temporary13.Where(x=>all||!selected.Contains(x)).ToArray()){
   en.Remove(z);cat.Remove(z);temporary13.Remove(z);
  }
 }
 void restoreWords13(Selection13 result){
  prune13(true);
  foreach(var t in result.transient){
   temporary13.Add(t.Key);en[t.Key]=t.Value[0];cat[t.Key]=t.Value[1]=="-"?"负面":"方案快照";
  }
  selected=result.names;weights=result.levels;
 }
}