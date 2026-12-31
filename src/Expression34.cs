using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 int light41,shape40;
 int gaze34,mouth34,sourceEye34,sourceGaze34,sourceMouth34;
 int[] points34;
 bool guide34;
 static readonly string[] dirCode34={"","viewer","down","up","left","right","away"};
 static readonly string[] dirCN34={"视线 · 沿用提示词","看向镜头","向下看","向上看","看向画面左侧","看向画面右侧","移开视线"};
 static readonly string[] dirEN34={"","looking at viewer","looking down","looking up","looking left","looking right","looking away"};
 static readonly string[] moodCode34={"","slight smile","neutral","grin","frown","parted","open","pout","parted smile"};
 static readonly string[] moodCN34={"表情 · 沿用提示词","轻微微笑","平静","露齿笑","皱眉","嘴唇微张","张嘴","嘟嘴","微笑 · 嘴唇微张"};
 static readonly string[] moodEN34={"","gentle smile","neutral expression","toothy grin","frown","parted lips","open mouth","pout","gentle smile with slightly parted lips"};
 static readonly string[] lidsCN34={"眼睛 · 沿用提示词","自然睁眼","闭眼","微睁 · 可见虹膜","睁大眼睛"};
 static readonly string[] lidsEN34={"","open eyes","closed eyes","half-lidded eyes","wide-eyed"};
 static int lid34(D a){
  if(a==null)return 0;
  if(get(a,"eyes")=="closed")return 2;
  if(get(a,"eyes")!="open")return 0;
  switch(get(a,"lids34")){case "half":return 3;case "wide":return 4;case "unknown":return 0;default:return 1;}
 }
 static int direction34(D a){return a==null||get(a,"eyes")!="open"?0:Math.Max(0,Array.IndexOf(dirCode34,get(a,"gaze34")));}
 static int mood34(D a){
  if(a==null)return 0;
  string code=get(a,"mouth34");
  if(get(a,"lips34")=="parted"){
   if(code=="slight smile")return 8;
   if(code=="neutral")return 5;
  }
  return Math.Max(0,Array.IndexOf(moodCode34,code));
 }
 static bool gazeWord34(string t){
  return rx(id6(t).Replace('_',' '),@"\b(?:look(?:ing|s)? (?:at|to|toward|towards|away|up|down|left|right|straight|sideways)|gazing|eye contact|(?:direct|averted|downward|upward|soft|sideways) gaze|gaze (?:to|at|toward|averted|directed|shifted|up|down|left|right)|(?:eyes|gaze) (?:slightly )?(?:lowered|downcast|averted)|downcast (?:eyes|gaze)|side glance)\b");
 }
 static bool mouthWord34(string t){
  return rx(id6(t).Replace('_',' '),@"\b(?:smil(?:ing|e|es)|smirk(?:ing)?|pout(?:ing)?|puffed cheeks|(?:relaxed|open|closed|parted|pursed|pressed|sealed) (?:mouth|lips)|(?:lips|mouth) (?:slightly )?(?:open|closed|parted|pursed|shut)|frown(?:ing)?|grin(?:ning)?|laugh(?:ing)?|teeth showing|showing teeth|neutral expression|expressionless)\b");
 }
 string[] protected34(){return split(manual6()+","+active+","+locked83+","+protectedWords);}
 // Masks are per feature. A custom gaze must not disable an unrelated smile.
 class Intent34 {
  public int eye,gaze,mouth;
  public bool shut,ownEyes,ownGaze,ownMouth;
  public bool replaces(string term){
   return (ownEyes||eye!=0)&&eyeWord26(term)||(ownGaze||shut||gaze!=0)&&gazeWord34(term)||(ownMouth||mouth!=0)&&mouthWord34(term);
  }
  public IEnumerable<string> prompt(bool refine){
   if(eye!=0){
    string[] draft={"","(open eyes:1.15)","closed eyes","(half-lidded eyes:1.10)","(wide-eyed:1.12)"};
    string[] detail={"","eyes open with visible irises","closed eyes","relaxed lowered upper eyelids with both irises still visible","eyes wide open"};
    yield return (refine?detail:draft)[eye];
   }
   if(gaze!=0){
    string[] detail={"","looking directly at the viewer","gaze directed downward","gaze directed upward","gaze toward the left edge of the image","gaze toward the right edge of the image","looking away from the viewer"};
    yield return refine?detail[gaze]:"("+dirEN34[gaze]+":1.12)";
   }
   if(mouth!=0)yield return moodEN34[mouth];
   if(eye==3&&(mouth==1||mouth==8)&&!ownGaze&&gaze!=0)yield return "soft gaze";
  }
  public IEnumerable<string> negatives(){
   if(eye==1||eye==4){yield return "closed eyes";yield return "squinting";yield return "sleeping";}
   if(eye==2)yield return "open eyes";
   if(eye==3){yield return "closed eyes";yield return "wide-eyed";}
   if(gaze==1)yield return "looking away";
   if(gaze>1)yield return "looking at viewer";
   if(mouth==1||mouth==8){yield return "wide open mouth";yield return "grin";}
   if(mouth==2){yield return "smile";yield return "open mouth";}
  }
 }
 Intent34 intent34(){
  var words=protected34();
  var f=new Intent34{ownEyes=words.Any(eyeWord26),ownGaze=words.Any(gazeWord34),ownMouth=words.Any(mouthWord34)};
  f.eye=f.ownEyes?0:eyes26;
  f.shut=f.ownEyes?words.Any(t=>rx(id6(t).Replace('_',' '),@"\b(?:(?<!half )(?<!half-)closed eyes|eyes (?:shut|closed)|shut eyes|sleeping|asleep)\b")):f.eye==2;
  f.gaze=f.ownGaze||f.shut?0:gaze34;
  f.mouth=f.ownMouth?0:mouth34;
  return f;
 }
 static int[] coords34(D v){
  if(v==null||!v.ContainsKey("points34"))return null;
  var list=v["points34"] as System.Collections.IList;
  if(list==null||list.Count!=6)return null;
  var a=list.OfType<int>().ToArray();
  if(a.Length!=6||a.Any(n=>n<0||n>1000)||a[0]>=a[2]||2*a[5]<=a[1]+a[3])return null;
  return a;
 }
 static int value34(D v,string k,int max){
  if(v==null||!v.ContainsKey(k))return 0;
  if(!(v[k] is int)||(int)v[k]<0||(int)v[k]>max)throw new InvalidDataException("表情选项无效，请重新选择。");
  return (int)v[k];
 }
 static void valid34(D v){
  if(v==null)return;
  foreach(string k in new[]{"gaze34","sourceGaze34"})value34(v,k,dirEN34.Length-1);
  foreach(string k in new[]{"mouth34","sourceMouth34"})value34(v,k,moodEN34.Length-1);
  value34(v,"light41",3);value34(v,"shape40",5);value34(v,"sourceEye34",4);
  if(v.ContainsKey("guide34")&&!(v["guide34"] is bool)||v.ContainsKey("points34")&&coords34(v)==null)
   throw new InvalidDataException("五官定位无效，请重新标记。");
 }
 void read34(D v){
  valid34(v);shape40=value34(v,"shape40",5);light41=value34(v,"light41",3);
  gaze34=value34(v,"gaze34",6);mouth34=value34(v,"mouth34",8);
  sourceEye34=value34(v,"sourceEye34",4);sourceGaze34=value34(v,"sourceGaze34",6);sourceMouth34=value34(v,"sourceMouth34",8);
  points34=coords34(v);guide34=points34!=null&&get(v,"guide34")=="True";
 }
 void save34(D v,bool job){
  if(light41>0)v["light41"]=light41;
  if(shape40>0)v["shape40"]=shape40;
  v["gaze34"]=eyes26==2?0:gaze34;v["mouth34"]=mouth34;
  if(points34==null)return;
  v["points34"]=points34;v["guide34"]=guide34;
  v["sourceEye34"]=sourceEye34;v["sourceGaze34"]=sourceGaze34;v["sourceMouth34"]=sourceMouth34;
  if(!job||!guide34||!priority28())return;
  var f=intent34();
  bool eyes=!f.ownEyes&&!f.ownGaze&&sourceEye34==f.eye&&sourceGaze34==f.gaze;
  bool lips=!f.ownMouth&&sourceMouth34==f.mouth;
  if(eyes||lips)v["face34"]=new D{{"points",points34},{"level40",shape40},{"eyes",eyes},{"mouth",lips}};
 }
 static void reviewAxis34(List<Tag7> items,string axis,Func<string,bool> match,string word,string label){
  foreach(var a in items.Where(t=>t.i!=7&&t.i!=13&&match(t.en))){
   if(a.rank==0)a.rank=1;
   a.pairOk13=false;a.why="面部局部复查，原词留作候选";
  }
  if(word=="")return;
  if(items.Any(t=>t.blocked&&id6(t.en)==word))return;
  items.RemoveAll(t=>t.i==2&&id6(t.en)==word);
  items.Add(new Tag7{i=2,en=word,zh=label,rank=0,group="表情视线",axis=axis,reviewRequired=true,verdict="Y",key=word,foundation=true,source="面部局部复查",raw=label+" · 模型估计，可在原图换角中修正。",why="面部局部复查"});
 }
 static void review34(List<Tag7> items,D a){
  int eye=lid34(a),gaze=direction34(a),mouth=mood34(a);
  if(eye>0)reviewAxis34(items,"eyes",eyeWord26,lidsEN34[eye],lidsCN34[eye]);
  if(gaze>0||eye==2)reviewAxis34(items,"gaze",gazeWord34,dirEN34[gaze],dirCN34[gaze]);
  if(mouth>0)reviewAxis34(items,"mouth",mouthWord34,moodEN34[mouth],moodCN34[mouth]);
 }
}
