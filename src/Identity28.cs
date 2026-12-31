using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 bool identity28,group28;
 int hair28;
 string hairOwner28="";
 static readonly string[] colors28={"","pale blonde","blonde","silver","white","black","brown","blue","green","red","pink","purple","light blue","gray","orange"};
 static readonly string[] hairNames28={"发色 · 跟随 LoRA","浅金发","金发","银发","白发","黑发","棕发","蓝发","绿发","红发","粉发","紫发","浅蓝发","灰发","橙发"};
 sealed class Variant28{
  public string trigger="";
  public string[] add=new string[0],exclude=new string[0];
  public string label(){
   return (add.Length==0?"":"补入 "+string.Join(", ",add))+(exclude.Length==0?"":"   排除 "+string.Join(", ",exclude));
  }
 }
 // Use only an unambiguous training subset named for an active trigger. A missing tag alone
 // is not evidence of a conflict. Another distinct group must strongly favor the feature.
 static Variant28 detect28(D all,string triggers,string attributes,string locked){
  var result=new Variant28();
  var names=new HashSet<string>(split(triggers).Select(key19));
  var protect=new HashSet<string>(split(triggers+","+locked).Select(id6));
  var activeTags=new HashSet<string>(split(attributes).Select(id6));
  var groups=new List<KeyValuePair<string,Dictionary<string,int>>>();
  foreach(var entry in all){
   var row=entry.Value as D;
   if(row==null)continue;
   string key=key19(Regex.Replace(entry.Key,@"^\d+[_ ]",""));
   int n;
   var freq=new Dictionary<string,int>();
   foreach(var kv in row){
    if(int.TryParse(Convert.ToString(kv.Value),out n)&&n>0&&n<=10000000)freq[id6(kv.Key)]=n;
   }
   int total=freq.Values.DefaultIfEmpty(0).Max();
   if(key.Length<3||total<10||!freq.Any(k=>key19(k.Key)==key&&k.Value>=.8*total))continue;
   groups.Add(new KeyValuePair<string,Dictionary<string,int>>(key,freq));
  }
  var matching=groups.Where(p=>names.Contains(p.Key)).ToArray();
  if(matching.Select(p=>p.Key).Distinct().Count()!=1)return result;
  var id=matching[0].Key;
  result.trigger=id;
  Func<Dictionary<string,int>,string,int> count=(row,k)=>row.ContainsKey(k)?row[k]:0;
  double size=matching.Sum(p=>(double)p.Value.Values.Max());
  if(size<20)return result;
  Func<string,double> ratio=k=>matching.Sum(p=>(double)count(p.Value,k))/size;
  var allow=new[]{"circlet","earrings","blue strap","detached cape","bracelet","single horn","pointy ears","hair ribbon","hairclip","hair ornament","hair flower","flower hairband","braid","single gauntlet","single pauldron","blue gloves","black gloves","white gloves","ahoge","hairband","hair bow","horns","wings","tail","cat ears","fox ears","halo","eyepatch","glasses"};
  result.exclude=allow.Where(k=>activeTags.Contains(k)&&!protect.Contains(k)&&ratio(k)<.025&&
   groups.Any(p=>p.Key!=id&&!names.Contains(p.Key)&&p.Value.Values.Max()>=20&&count(p.Value,k)>.72*p.Value.Values.Max())).ToArray();
  if(activeTags.Any(k=>!protect.Contains(k)))
   result.add=allow.Where(k=>!activeTags.Contains(k)&&!protect.Contains(k)&&ratio(k)>=.85)
    .OrderByDescending(k=>ratio(k)).Take(4).ToArray();
  return result;
 }
 string groupKey28="";
 Variant28 cached28=new Variant28();
 Variant28 variant28(){
  if(String.IsNullOrEmpty(modelFile)||!File.Exists(modelFile))return new Variant28();
  string key=modelFile+"|"+File.GetLastWriteTimeUtc(modelFile).Ticks+"|"+protectedWords+"|"+active+"|"+locked83;
  if(key==groupKey28)return cached28;
  groupKey28=key;cached28=new Variant28();
  try{
   using(var r=new BinaryReader(File.OpenRead(modelFile))){
    long length=r.ReadInt64();
    if(length<2||length>16000000||length>r.BaseStream.Length-8)return cached28;
    var header=J().Deserialize<D>(Encoding.UTF8.GetString(r.ReadBytes((int)length)));
    if(!header.ContainsKey("__metadata__"))return cached28;
    var freq=get((D)header["__metadata__"],"ss_tag_frequency");
    if(!string.IsNullOrWhiteSpace(freq))cached28=detect28(J().Deserialize<D>(freq),protectedWords,active,locked83);
   }
  }catch(Exception){return cached28;}
  return cached28;
 }
 bool priority28(){return hints26()&&identity28;}
 static bool hairColor28(string k){
  return rx(id6(k),@"\b(?:blond[e]?|golden|silver|white|black|brown|blue|green|red|pink|purple|lavender|gray|grey|orange|aqua|multicolored|two-tone|gradient) hair\b");
 }
 static bool floral28(string k){return rx(id6(k),@"\b(?:flowers?|floral|lily|lilies|roses?|blossoms?)\b");}
 static bool trim28(string k){
  k=id6(k);
  if(rx(k,@"\b(?:on the wall|in the background|in a vase|bouquet|garden|flower field|flower bed|tree|meadow|tablecloth|tabletop|window sill|in the foreground)\b"))return false;
  if(rx(k,@"\b(?:hair (?:flowers?|ornaments?|accessor(?:y|ies)|ribbons?|bows?|pins?)|(?:flower|floral) (?:hairband|hairpin|crown|wreath)|(?:flowers?|lilies|lily) in (?:her |the )?hair)\b"))return true;
  if(rx(k,@"^(?:(?:small|large|pale|white|red|pink|blue|purple|yellow|orange|golden|bright|purple-pink) )*(?:lilies|lily|roses?|flowers?)(?: on (?:the )?(?:left|right))?\.?$"))return true;
  return hairColor28(k)||rx(k,@"\b(?:pink|purple|violet|purplish|lavender|magenta|blue|green|red|yellow|blonde|silver|white|orange|golden)(?:[- /](?:and )?[a-z]+)? (?:tones?|tint|hues?|palette|color scheme|bows?|ribbons?)\b");
 }
 string[] refine28(List<string> parts,bool detail){
  var manual=new HashSet<string>(split(manual6()+","+locked83).Select(id6));
  var roleTags=new HashSet<string>(split(active+","+protectedWords).Select(id6));
  var v=group28?variant28():new Variant28();
  int color=hairOwner28==modelFile?hair28:0;
  bool replace=color>0&&!manual.Any(hairColor28)&&!split(locked83+","+protectedWords).Any(hairColor28);
  // Decorative props are already on the protected canvas. Repeating their colors,
  // text and surface details on the subject can put them on the face or clothing.
  var scenery=new HashSet<string>(new[]{3,13}.SelectMany(i=>split(refEn[i]??"")).Select(id6));
  Func<string,bool> omit=t=>{
   var k=id6(t);
   if(pose53&&feature54>0&&inherited54(k))return true;
   if(trim28(k)||(pose53&&extraSource53(k)))return true;
   if(scenery.Contains(k)&&!rx(k,@"\b(?:holding|gripping|carrying|touching|resting|reaching|leaning|interacting|looking|against|behind|wearing)\b"))return true;
   return rx(k,@"^(?:subject in foreground|foreground sharp|background slightly blurred|highlights on hair and .*|(?:waist-up|full body))$");
  };
  parts.RemoveAll(t=>!manual.Contains(id6(t))&&(!roleTags.Contains(id6(t))&&omit(t)||
    v.exclude.Contains(id6(t))||replace&&hairColor28(t)));
  var prefix=parts.Where(t=>roleTags.Contains(id6(t))).ToList();
  if(!detail&&roleTags.Count>0&&!manual.Any(t=>rx(t,@"\b(?:solo|[0-9]+(?:boys?|girls?)|multiple people)\b"))&&
     !parts.Any(t=>rx(id6(t),@"\b(?:solo|[0-9]+(?:boys?|girls?)|multiple people)\b"))&&
     !rx(refs.ToLowerInvariant(),@"\b(?:multiple|group|couple|two people|two characters)\b"))prefix.Add("solo");
  parts.RemoveAll(t=>roleTags.Contains(id6(t)));
  foreach(var t in v.add)if(!manual.Contains(t)&&!parts.Any(x=>id6(x)==t))prefix.Add(t);
  if(replace)prefix.Insert(Math.Min(prefix.Count,1),detail?colors28[color]+" hair":"("+colors28[color]+" hair:1.2)");
  prefix.AddRange(parts);
  if(owner39!=""&&owner39==modelFile)prefix=clean39(prefix,must39,ban39,manual.Concat(split(protectedWords)));
  if(pose53){
   string all=string.Join(", ",prefix)+","+manual6()+","+active+","+protectedWords+","+locked83;
   int inferred=fallback53(all);
   if(inferred>0)prefix.Insert(Math.Min(prefix.Count,1),detail?colors28[inferred]+" hair":"("+colors28[inferred]+" hair:1.15)");
   if(feature54>0){
    var proposal=featureSet54(feature54>=2,String.Join(", ",prefix));
    prefix.InsertRange(Math.Min(1,prefix.Count),proposal.add.Select(t=>detail?plain6(t):t));
   }
  }
  return prefix.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 }
 void neg28(List<string> terms){
  var manual=split(manual6()+","+locked83+","+active+","+protectedWords);
  var v=group28?variant28():new Variant28();
  bool avoid53=pose53&&metadata53()>0&&avoidFloral53&&!(owner39==modelFile&&split(must39).Any(floral28));
  if((avoid53||split(refs).Any(t=>floral28(t)&&trim28(t)))&&!manual.Concat(v.add).Any(floral28))terms.AddRange(new[]{"hair flower","flower hair ornament","lilies in hair"});
  foreach(string t in v.exclude)if(!split(manual6()).Any(s=>id6(s)==t))terms.Add(t);
  if(hairOwner28==modelFile&&hair28>0&&!split(manual6()+","+locked83+","+protectedWords).Any(hairColor28)){
   string hair=colors28[hair28];
   if(rx(refs.ToLowerInvariant(),"pink|purple|purplish|lavender|magenta")&&hair!="pink"&&hair!="red"&&hair!="purple"&&!split(active).Any(x=>rx(id6(x),"gradient hair|multicolored hair|two-tone hair"))){
    terms.Add("pink hair");terms.Add("purple hair");
   }
  }
  terms.AddRange(new[]{"disconnected arms","extra arms","extra hands"});
 }
 static void valid28(D v){
  if(!v.ContainsKey("identity28"))return;
  if(!(v["identity28"] is bool)||!v.ContainsKey("group28")||!(v["group28"] is bool)||
    !v.ContainsKey("hair28")||!(v["hair28"] is int)||(int)v["hair28"]<0||(int)v["hair28"]>=colors28.Length)
    throw new InvalidDataException("请重新设置角色优先选项。");
 }
 void save28(D v){
  if(!identity28)return;
  v["identity28"]=true;v["group28"]=group28;v["hair28"]=hairOwner28==modelFile?hair28:0;
 }
 void read28(D v){
  identity28=group28=false;hair28=0;hairOwner28="";
  if(v==null||!v.ContainsKey("identity28"))return;
  valid28(v);identity28=(bool)v["identity28"];group28=(bool)v["group28"];
  hair28=(int)v["hair28"];hairOwner28=modelFile;
 }
}
