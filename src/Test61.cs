using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Studio{
void test6(){
 var log=new List<string>();Action<bool,string> check=(ok,s)=>log.Add((ok?"PASS ":"FAIL ")+s);
 try{
 role="si_endfield, horns, green hair, dragon horns, white dress, dress, tail";protectedWords="si_endfield";
 refEn[0]="Japanese garden, cherry blossoms";refEn[1]="static standing, hands partially visible";refEn[3]="tea set, vase, possibly bird";refEn[8]="tight head and shoulders close-up";refEn[10]="facing right, side profile";refEn[12]="wooden lattice window";
 string p=positive();log.Add(p);
 check(p.StartsWith("si_endfield, (tight head and shoulders close-up:1.3), (from side:1.15)"),"composition");
 check(!p.Contains("standing")&&!p.Contains("hands")&&!p.Contains("bird")&&!p.Contains("tail"),"noise");
 check(p.Contains("vase")&&report6().Contains("vase"),"uncertain objects");
 check(!krea().Contains("standing")&&!krea().Contains(":1.3")&&krea().Contains("facing right"),"refine");
 check(task().Contains(p)&&graph("ref.png",0.45,1536,864).Contains(p),"export");
 if(File.Exists(home+@"\models\loras\endfield_si.safetensors")){name="endfield_si";var json=graph("ref.png",0.45,1536,864);check(json.Contains("endfield_si.safetensors")&&json.Contains(p)&&json.Contains("0.45"),"local LoRA graph");name="";}
 check(advice6()==1,"medium");
 custom.Text="(green hair:1.4), GREEN HAIR, tail, blue hair, facing left";
 p=positive();check(p.Contains("(green hair:1.4)")&&!p.Contains("GREEN HAIR")&&p.Contains("tail")&&!p.Contains("facing right"),"manual");
 check(report6().Contains("blue hair"),"conflict");
 smart=false;check(positive().Contains("static standing"),"legacy");
 smart=true;custom.Clear();refEn=new string[15];refEn[8]="full body";check(advice6()==2,"strong");
 refEn[8]="ponytail";check(advice6()==0,"light");
 refEn[8]="close-up";refEn[1]="holding a book, hands partially visible";check(positive().Contains("hands partially visible"),"hands");
 custom.Text="full body";check(!positive().Contains("close-up")&&positive().Contains("tail")&&advice6()==2,"manual shot");
 custom.Clear();refEn[8]="extreme close-up";check(positive().Contains("(extreme close-up:1.3)")&&!positive().Contains("(close-up:"),"extreme");
 var old=new string[39];old[23]="close-up";old[38]="1";old[30]="";old[31]="随机";old[32]=old[33]="0.9";old[34]="严格执行";old[35]=old[36]=old[37]="";
 load6(new[]{"","tail","","@05",J().Serialize(old)});
 check(smart&&tight&&cropFilter&&!positive().Contains("tail"),"load 0.5");
 load6(new[]{"","tail","","@05",J().Serialize(old.Concat(new[]{"0"}).ToArray())});
 check(!smart&&positive().Contains("close-up"),"load 0.6 disabled");
 smart=true;cropFilter=true;refEn=new string[15];
 role="long hair, blonde hair, blue eyes, hat, ribbon, hair ornament, white dress, long sleeves, white pantyhose, pantyhose, hair ribbon";
 protectedWords="";refEn[0]="night sky background, with nebula and crescent moon, water reflection";
 refEn[1]="hand gently resting under chin, elegant and relaxed posture";
 refEn[2]="soft gaze, slight smile, focused on ahead";refEn[3]="no obvious props";
 refEn[4]="soft frontal lighting, cheek highlights, soft shadows";refEn[5]="symmetrical composition, eye-level shot, no obvious perspective distortion";
 refEn[6]="Japanese anime style, fine lines, high color saturation";refEn[8]="close-up";refEn[9]="subject centered, occupies most of frame";refEn[10]="facing camera, looking directly at viewer";refEn[11]="cheek, chin, shoulder, partial neck";
 refEn[12]="classical columned architecture, background ruins or temple site";refEn[13]="foreground: character, midground: water and columns, background: stars and distant mountains";refEn[14]="smooth lines, natural shadow gradients, rich details";
 palette="取样主色 #141A34 #515166 #1E253F #B09191 #2D2D3F #D4B8B0";
 p=positive();log.Add(p);
 check(!p.Contains("pantyhose")&&!krea().Contains("pantyhose"),"hosiery cropped");
 check(p.Contains("hair ribbon")&&!p.Contains(", ribbon,")&&!p.Contains("hair ornament"),"specific accessory");
 check(!p.Contains("partial neck")&&!p.Contains("focused on ahead")&&!p.Contains("no obvious"),"trim noise");
 check(p.Contains("(hand gently resting under chin:1.15)")&&!p.Contains("head tilted"),"no invented tilt");
 check(negative()==""&&edges61.All(x=>suggestNeg().Contains(x)&&cat[x]=="负面"),"opt in");
 selected.AddRange(edges61);
 check(negative().Contains("corner marks")&&refineNeg61().Contains("corner marks")&&task().EndsWith("UI elements"),"both negatives");
 selected.Clear();
 check(!positive().Contains("navy blue")&&palette61().Contains("navy blue"),"preview palette");
 useColors=true;check(positive().Contains("navy blue")&&krea().Contains("navy blue"),"apply palette");
 refEn[10]="facing camera, head tilted toward image left";refEn[1]="cheek resting on palm";
 check(positive().Contains("(head tilted toward image left:1.15)")&&!positive().Contains("symmetrical composition")&&krea().Contains("cheek resting on palm"),"tilt / palm");
 custom.Text="white pantyhose, head tilted toward image right, chin resting on fist";
 check(positive().Contains("white pantyhose")&&!positive().Contains("image left")&&!positive().Contains("on palm"),"manual override");
 custom.Clear();protectedWords="pantyhose";check(positive().Contains("pantyhose"),"protected");
 protectedWords="";refEn[8]="full body";check(positive().Contains("white pantyhose")&&!split(positive()).Contains("pantyhose"),"full length");
 check(report6().Contains("建议 Canny"),"report");
 render();
 refEn[1]="right hand gently resting cheek, fingers naturally curved, not clenched or open palm";refEn[8]="tight head and shoulders close-up";refEn[10]="face directly facing camera, head slightly tilted right";refEn[5]="strong symmetry, no obvious perspective or tilt";refEn[3]="no other props";
 check(positive().Contains("(head slightly tilted right:1.05)")&&positive().Contains("(right hand gently resting cheek:1.15)")&&!krea().Contains("not clenched")&&!positive().Contains("strong symmetry"),"local vision phrasing");

 }catch(Exception e){log.Add("FAIL "+e);}
 File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test61.log"),log);
}
}


