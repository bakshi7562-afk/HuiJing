using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class Studio{
 const string sky8=@"scene|星空下的古典庭院|classical courtyard under starry sky
pose|手托脸颊|hand resting on cheek
gaze|直视镜头|looking at camera
detail|gaze|maybe|maybe
light|正面柔和光，带星辉反射|frontal soft light with starlight reflections
frame|平视构图，面部居中|eye-level composition, face centered
style|日式动漫风格，高饱和色彩|Japanese anime style, high saturation colors
clothes|无可见衣物|no visible clothing
shot|头肩特写|tight head and shoulders close-up
position|中心|center
direction|三面朝向|three-quarter
detail|direction|maybe|maybe
visible|脸颊、手、颈部、肩部|cheek, hand, neck, shoulder
architecture|石柱与拱门|stone columns and arches
layers|前景：角色面部与手；中景：石柱与水面；背景：星星与远山|foreground: character's face and hand, midground: stone columns and water, background: stars and distant hills
paint|细腻线描，渐变阴影，背景虚化|fine linework, gradient shading, blurred background";
 void testMatch8(){
  var report=new List<string>();
  Action<string,List<Tag7>> show=(name,rows)=>{
   report.Add(name+" total="+rows.Count+" selected="+rows.Count(a=>a.pick)+" outside="+rows.Count(a=>a.rank==3));
   report.AddRange(rows.Select(a=>a.rank+" "+(a.pick?"+":"-")+" "+a.en+" | "+a.zh+" | "+a.why));
  };
  try{
   var sky=match7(sky8);show("sky",sky);
      Action<bool,string> ok=(pass,title)=>report.Add((pass?"PASS ":"FAIL ")+title);
   report.Add("extra="+extra8.Count+" forms="+forms8.Count+" core="+(en.Count-extra8.Count));
   ok(sky.Count(a=>a.pick)>=12&&sky.All(a=>a.rank!=3),"sky mapped");
   ok(sky.Any(a=>a.pick&&a.en=="hand on cheek")&&sky.Any(a=>a.pick&&a.en=="looking at viewer")&&!sky.Any(a=>a.en=="camera"||a.en=="maybe"),"cheek and gaze, no fake prop");
   ok(sky.Count(a=>a.en=="stone columns")==0&&sky.Any(a=>a.en=="stone columns and arches"),"compound deduplication");
   ok(sky.Where(a=>a.i==11||a.i==13).All(a=>!a.pick),"secondary details wait");
   var checkedSky=match7(sky8+"\ncheck8|architecture|N|stone columns and arches\ncheck8|gaze|U|looking at camera\ncheck8|visible|Y|hand");
   ok(checkedSky.Any(a=>a.i==12&&a.blocked)&&checkedSky.Any(a=>a.i==2&&a.rank==1)&&checkedSky.Any(a=>a.i==11&&a.pick&&a.en=="hand"),"positive negative uncertain visual review");
   var visualRaw=match7("scene|某个未知地方|quartz outpost\ncheck8|scene|Y|quartz outpost");
   ok(visualRaw.Single().rank==3,"visual support is not a lexical entry");
   ok(match7("gaze|直视镜头|looking at camera\ndetail|gaze|看向左侧|looking left").All(a=>!a.pick),"conflict between crop and original");
   ok(match7("gaze|直视镜头|looking at camera\ndetail|gaze|直视镜头|looking at viewer").Single().why=="多次一致","canonical consensus");
   ok(match7("props|相机|camera").Single().pick,"real camera");
   ok(match7("gaze|可能看向镜头|maybe, looking at camera\ncheck8|gaze|Y|looking at camera").All(a=>!a.pick),"uncertainty never auto-picked");
   ok(match7("props|不确定|possibly a camera\nprops|没有可见的道具|no obvious props").All(a=>!a.pick),"no guessing");
   ok(match7("props|两个托盘|two trays").All(a=>!a.pick),"quantity requires confirmation");
   ok(match7("props|右侧一只杯子|one cup on the right\ncheck8|props|Y|one cup on the right").Any(a=>a.pick&&a.en=="one cup on the right"),"preserve quantity and position");
   ok(match7("pose|左手拿咖啡杯|left hand holding a coffee cup").Any(a=>a.pick&&a.en=="holding a coffee cup in left hand"),"generic action reordering");
   ok(match7("position|右侧|right\ndirection|左|left").Count(a=>a.pick)==2,"field-dependent interpretation");
   ok(match7("pose|银河服饰|green hair, long hair, red eyes, horns\nclothes|衣服|white dress").All(a=>!a.pick),"keep outfit and identity isolated");
   var scenes=new[]{
@"scene|面包店内|inside a bakery
pose|身体前倾，指向左侧|leaning forward, pointing to the left
gaze|直视镜头|looking directly at the camera
props|牛角包、草莓奶油挞、蛋挞、金属夹|croissants, strawberry cream tarts, egg tarts, metal tongs
architecture|玻璃陈列柜|glass display cabinet
light|暖色逆光|warm backlight
shot|腰部以上|waist up shot",
@"scene|黄昏的咖啡馆|cafe at dusk
pose|看书|reading an open book
gaze|浅笑|smiling slightly
props|咖啡杯、木桌、书|coffee cup, wooden table, open book
light|柔和窗光|soft window lighting
style|水彩|watercolor style
shot|半身|upper body shot",
@"scene|演奏厅|concert hall
pose|弹钢琴|playing the piano
gaze|看琴键|eyes on piano keys
props|黑色三角钢琴、乐谱|black grand piano, sheet music
light|聚光灯|spotlight
frame|侧面|profile view
shot|中景|medium shot",
@"scene|雨夜街头|rainy street at night
pose|撑伞|holding an umbrella
gaze|看向左侧|looking to the left
props|街灯|streetlights
light|霓虹倒影|neon reflections
style|电影风格|cinematic style
shot|全身|full body shot",
@"scene|樱花阳台|balcony with cherry blossoms
pose|侧身站立|standing sideways
gaze|望向远方|gazing into distance
props|茶具放在栏杆上|tea set on the railing
light|柔光|soft light
style|粉蓝色调|pink blue palette
shot|中近景|medium closeup",
@"scene|日落海滩|beach at sunset
pose|漫步|walking
direction|面向右侧|facing right
props|贝壳项链|iridescent seashell necklace
light|金色时刻|golden hour
frame|三分构图|rule of thirds
shot|远景|long shot",
@"scene|雨林溪流|stream in a rainforest
props|苔藓岩石|mossy rocks
light|斑驳光影|dappled light
style|低饱和|low color saturation
frame|广角|wide angle
paint|柔和笔触|soft brush strokes"};
   int count=0,autopicks=0,outside=0;
   foreach(var scene in scenes){
    var tags=match7(scene);show(scene.Split('\n')[0],tags);
    count+=tags.Count;autopicks+=tags.Count(a=>a.pick);outside+=tags.Count(a=>a.rank==3);
    ok(tags.Count(a=>a.pick)>=5,"independent scene basics");
   }
   report.Add("fixtures rows="+count+" auto="+autopicks+" outside="+outside);
   ok(match7(scenes[5]).Any(a=>a.rank==3&&a.en=="iridescent seashell necklace"),"unknown description retained");

  }catch(Exception ex){report.Add("FAIL "+ex);}
  File.WriteAllLines("match8.log",report);
 }
}

