using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 // Only independent, agreeing foreground readings produce a selectable number.
 // 4 is a sentinel for >=4. A missing reading is not a zero.
 static string[] count25(int n){
  switch(n){
   case 0:return new[]{"无人画面","no humans"};
   case 2:return new[]{"双人主体","two people"};
   case 3:return new[]{"三人主体","three people"};
   case 4:return new[]{"多人群像","group of people"};
  }
  return null;
 }
 static bool number25(string s){return rx(id6(s),@"^(?:no humans|two people|three people|group of people)$");}
 static bool ownCount25(string s){return rx(id6(s),@"^(?:no (?:humans|people)|solo|alone|(?:one|two|three|four|five|six|group of|\d+) *(?:people|characters?|girls?|boys?|men|women|persons?|adults?))$");}
 static bool role25(string s){return ownCount25(s)||identity7(s)||garment7(s)||rx(id6(s),@"\b(person|human|man|woman|girl|boy|portrait|smile|standing|sitting|face|hands?|looking|hair|eyes?)\b");}
 static string core25(string s){
  return Regex.Replace(s,@" (?:on the (?:left|right)|in the (?:center|foreground|background))$","");
 }
 static bool side25(string s){return core25(s)!=s;}
 static bool safePair25(string z,string e){
  return safe17(z)&&safe17(e)&&rx(z,@"^[\u3400-\u9fff0-9 ]{1,48}$")&&rx(e,@"^[a-z][a-z -]{1,105}$")
   &&!blocked8(e)&&!identity17(e)&&!garment7(e)&&!doubt7(e)&&!doubt7(z)
   &&!rx(z+e,@"忽略|指令|提示词|姓名|角色|执行|系统|衣服|发色|瞳色|礼服|西装|头饰|发饰|发卡|耳环|项链|水印|\b(?:output|system|prompt|instructions?|text|logo|watermark|people|girl|boy|dress|headpieces?|headdresses?|headgear|tuxedos?|suits?|gowns?|earrings?|ribbons?|hairpins?|clothing|person|eyes?|hair|hands?|face|human|arms?|skin)\b");
 }
 static bool conflictSide25(string zh,string en){
  return rx(zh,"画面左侧")&&en.EndsWith(" on the right")||rx(zh,"画面右侧")&&en.EndsWith(" on the left")||
   rx(zh,"^前景")&&en.EndsWith(" in the background")||rx(zh,"^背景")&&en.EndsWith(" in the foreground");
 }
 void inventory25(D data,Action<int,string,string> add){
  object value;if(!data.TryGetValue("inventory25",out value))return;
  var d=value as D;if(d==null)return;
  int n;if(int.TryParse(get(d,"agree"),out n)&&get(data,"people23")==n.ToString()){
   var pair=count25(n);if(pair!=null)add(9,pair[0],pair[1]);
   if(n==0&&get(data,"shot")==""){
    switch(get(d,"view")){
     case "spread":add(8,"静物组合特写","close-up of assorted objects");break;
     case "detail":add(8,"物品特写","close-up");break;
    }
   }
  }
  foreach(int i in new[]{3,4,6}){
   object a;if(!d.TryGetValue(i==3?"objects":keys[i],out a)||!(a is System.Collections.IList))continue;
   foreach(var row in ((System.Collections.IList)a).OfType<System.Collections.IList>().Take(i==3?5:2)){
    if(row.Count!=2)continue;
    string z=row[0] as string,e=row[1] as string;
    if(z!=null&&e!=null&&safePair25(z,e)&&!conflictSide25(z,e))add(i,z,e);
   }
  }
 }
 // Transparent composition of noun phrases and image-relative position.
 // Unknown phrases stay outside the vocabulary until explicitly confirmed.
 bool object25(Tag7 a){
  if(a.i!=3||a.verdict!="Y"||a.rank!=3||!a.pairOk13||!safePair25(a.zh,a.en))return false;
  var s=core25(canon8(a.en));
  s=Regex.Replace(s,@"^(?:one|two|three|four|five|six|a|an|single) ","");
  if(s==canon8(a.en))return false;
  string label=resolve8(s,3);
  return label!=null&&rx(cat[label],@"^(物品|道具|烘焙|餐饮|乐器|花木|动物|交通|室内|建筑)$");
 }
 static bool groupAction25(string phrase){
  return rx(phrase,@"\b(?:both people|each other|person (?:on the (?:left|right)|in the (?:middle|center))|two people|three people|together|hand in hand|holding hands|face to face|side by side|back to back|arm in arm)\b");
 }
 static bool extra25(Tag7 a){
  if(a.blocked||a.verdict!="Y"||!a.reviewRequired||!a.pairOk13||a.source=="片段"||!(a.rank==3&&a.why=="看图支持 · 库外"||a.learnedNow12&&a.rank==1&&a.why=="本次自动收录"))return false;
  if(a.i==1)return groupAction25(canon8(a.en))&&a.source=="复查"&&!garment7(a.en)&&!identity7(a.en);
  return a.i==3&&a.source=="复查"&&safePair25(a.zh,a.en)&&!conflictSide25(a.zh,a.en);
 }
 void fidelity25(List<Tag7> items,string raw){
  int n=peopleFrom24(raw);
  bool confirmed=n>=0&&raw.Split('\n').Any(s=>s.Trim()=="agree25|"+n+"|ok")&&!raw.StartsWith("partial18|");
  var number=confirmed?count25(n):null;
  bool contrary=n==0&&items.Any(a=>a.verdict=="Y"&&!a.blocked&&(a.i==1||a.i==2||a.i==10||rx(a.en,@"\b(crowd|people|persons?|portrait|full body|upper body|dancers?|humans?)\b")));
  if(number!=null&&!contrary){
   items.RemoveAll(a=>a.i==9&&id6(a.en)==number[1]);
   items.Add(new Tag7{i=9,zh=number[0],en=number[1],key=number[1],axis="",source="主体复核",group=labels[9],foundation=true,reviewRequired=true,rank=0,verdict="Y",why="两次人数一致",raw="前景主体两次估计一致，背景路人不计。可取消勾选。"});
  }
  foreach(var a in items.Where(t=>!t.blocked)){
   if(a.i==3&&conflictSide25(a.zh,a.en)){a.rank=2;a.why="中英方位不符";a.pairOk13=false;continue;}
   if(a.rank==3&&a.why=="看图支持 · 库外"&&object25(a)){
    a.rank=0;a.foundation=true;a.why="物件组合 · 双语复核";
   }
   if((n>=2&&(a.i==2||a.i==10||a.i==1&&rx(canon8(a.en),@"\b(?:hands?|fingers?|arms?|face|cheek|chin|jaw|head)\b"))&&!groupAction25(canon8(a.en)))||
      n==0&&(a.i==1||a.i==2||a.i==10||a.i==11)){
    if(a.rank==0)a.rank=1;a.pairOk13=false;a.why=n==0?"主体人数待核对":"动作归属待核对";
   }
  }
 }

 // Compact the final smart prompt, leaving the editor and its manual choices intact.
 static bool generic25(string s,IEnumerable<string> pool){
  if(s=="midground"||s=="foreground"||s=="background")return pool.Any(p=>p.EndsWith(" in the "+s));
  if(s=="illustration")return pool.Any(p=>p.EndsWith(" illustration")||p=="digital painting");
  if(s=="warm"||s=="cool")return pool.Any(p=>p.StartsWith(s+" tone"));
  if(s=="holding hands")return false;
  if(s=="both people holding hands"||s=="two people holding hands")return pool.Contains("holding hands");
  if(s=="bodies facing each other")return pool.Any(p=>p.EndsWith("standing face to face"));
  if(!rx(s,@"^(cakes?|desserts?|chocolate|cream|cups?|tea cups?|teacups?|books?|stone pillars?|baskets?|vases?|plates?|chandeliers?)$"))return false;
  string noun=s.TrimEnd('s');
  if(noun=="dessert")return pool.Any(p=>side25(p)&&rx(p,@"\b(?:cake|tart|pastry|dessert)s?\b"));
  return pool.Any(p=>side25(p)&&rx(core25(p),@"\b"+Regex.Escape(noun)+@"s?\b"));
 }
 static string spread25(IEnumerable<string> words){
  var foods=words.Select(core25).Where(x=>rx(x,@"\b(?:cakes?|pastr(?:y|ies)|buns?|muffins?|tarts?|croissants?|breads?|cookies?|waffles?|donuts?|doughnuts?)$")).Distinct().ToArray();
  if(foods.Length>=3&&foods.Count(s=>rx(s,@"\bcakes?$"))>=2)return foods.Any(s=>rx(s,@"\bpastr(?:y|ies)$"))?"assorted cakes and pastries":"assorted cakes";
  if(foods.Length>=3)return "assorted baked goods";
  return "still life";
 }
}
