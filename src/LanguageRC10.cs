using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
partial class Studio {
 // Reduce common caption syntax only if a full dictionary entry exists.
 string phraseRC10(string s,int field){
  if(field==2&&rx(s,@"^(?:(?:his|her|their|both|the) )?eyes are (?:closed|open)$"))
   return s.EndsWith("closed")?"closed eyes":"open eyes";
  if(blocked8(s)||doubt7(s)||garment7(s))return s;
  string x=s;
  if(field==1||field==2||field==10){
   x=Regex.Replace(x,@"^(?:she|he|they|the (?:person|subject|character|figure|woman|man|girl|boy)) (?:(?:is|are) )?","");
   x=Regex.Replace(x,@"\b(?:his|her|their) (?=(?:own )?(?:head|cheek|chin|palm|face|fist|hand|hands|eyes|arm|arms)\b)(?:own )?","");
   x=Regex.Replace(x,@"^(cheek|chin|hand|head|face|palm) is ","$1 ");
   x=Regex.Replace(x,@"^(cheek|chin|hand|head|face|palm) rests ","$1 resting ");
   x=Regex.Replace(x,@"^(look|lean|hold|read|point|stand|walk|turn|rest|carry|play|support|touch)s\b","$1ing");
   x=Regex.Replace(x,@"^(smil|gaz|fac)es\b","$1ing");
   x=Regex.Replace(x,@"^sits\b","sitting");
  }
  if(field==5||field==8)x=Regex.Replace(x,@"^(?:an?|the) ","");
  if(field==12||field==0)x=Regex.Replace(x,@"^(inside|outside|interior of) the ","$1 a ");
  if(field==14||field==5)x=Regex.Replace(x,@"^(?:the )?background is ","background ");
  if(field==4)x=Regex.Replace(x,@"\blighting from the ","light from the ");
  if(resolve8(x,field)!=null)return x;
  var brief=Regex.Replace(x,@"\b(?:an?|the) ","");
  return resolve8(brief,field)!=null?brief:s;
 }
 IEnumerable<Read8> clausesRC10(Read8 r){
  if(r.uncertain||identity7(r.zh)||en.ContainsKey(r.zh)||r.original!=null||!(r.i==1||r.i==2||r.i==10)||blocked8(r.t)||garment7(r.t)||resolve8(canon8(r.t),r.i)!=null){
   yield return r;yield break;
  }
  var cues=Regex.Split(r.t,@"(?i)\s+(?:and|while)\s+");
  if(cues.Length<2||cues.Length>4){yield return r;yield break;}
  if(rx(r.zh,"左|右|闭眼|睁眼")&&rx(canon8(r.t),@"\b(left|right|open|closed)\b")&&
    (r.zh.Contains("左")&&!canon8(r.t).Contains("left")||r.zh.Contains("右")&&!canon8(r.t).Contains("right")||
    r.zh.Contains("闭眼")&&!canon8(r.t).Contains("closed")||r.zh.Contains("睁眼")&&!canon8(r.t).Contains("open"))){
   r.uncertain=true;yield return r;yield break;
  }
  var pieces=new List<Read8>();
  foreach(var c in cues){
   string z=resolve8(phraseRC10(canon8(c),r.i),r.i);
   if(z==null||!rx(cat[z],"^(视线|表情|姿态|手势|动作|动作组合|手持动作|运动|环境互动)$")){
    yield return r;yield break;
   }
   pieces.Add(new Read8{i=r.i,t=c,zh="",origin=r.origin,context=r.context,original=r.t,compound=true});
  }
  foreach(var item in pieces)yield return item;
 }
}
