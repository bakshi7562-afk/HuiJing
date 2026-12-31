using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio{
 void testRC25(){
  var log=new List<string>();
  Action<bool,string> ok=(v,s)=>log.Add((v?"PASS ":"FAIL ")+s);
  try{
   previewing=true;Directory.CreateDirectory(dir);
   var data=J().Deserialize<D>("{\"people23\":0,\"inventory25\":{\"agree\":0,\"view\":\"spread\",\"objects\":[[\"画面左侧的草莓蛋糕\",\"strawberry cake on the left\"],[\"原图头饰\",\"headpiece in the foreground\"],[\"西装\",\"tuxedo on the left\"]],\"light\":[[\"月光\",\"moonlight\"]],\"style\":[[\"插画\",\"illustration\"]]}}");
   var quick=decode18(data);
   ok(quick[9][1]=="no humans"&&quick[8][1]=="close-up of assorted objects","unoccupied scene and spread");
   ok(quick[3][1]=="strawberry cake on the left","object zones exclude wearables");
   ok(quick[4][1]=="moonlight"&&quick[6][1]=="illustration","quick lighting and medium");
   data["people23"]=2;ok(!decode18(data).ContainsKey(9),"no count for disagreement");
   string raw="review11|visual|1\npeople23|2|ok\nagree25|2|ok\n";
   var pair=match7(raw+"gaze|微笑|smile\ncheck8|gaze|Y|smile\nverify|pose|左侧的人向右伸臂|person on the left extending arm to the right\ncheck8|pose|Y|person on the left extending arm to the right\n");
   ok(pair.Any(t=>t.pick&&t.i==9&&t.en=="two people"),"pair composition");
   ok(pair.Any(t=>t.pick&&t.i==1&&t.en.Contains("person on the left")),"side-specific action retained");
   ok(pair.Any(t=>t.i==2&&!t.pick),"no default single-face expression on pair");
   ok(!match7(raw.Replace("agree25","old")).Any(t=>t.pick),"count needs a second reading");
   ok(!match7("partial18|1|1\n"+raw).Any(t=>t.pick),"partial result never confirms count");
   ok(count25(4)[1]=="group of people"&&count25(-1)==null&&count25(1)==null,"count sentinel and unknown");
   ok(!match7(raw.Replace("|2|","|0|")+"pose|站立|standing\ncheck8|pose|Y|standing").Any(t=>t.pick),"contradictory person cue holds empty scene");
   string prop="verify|props|画面左侧的巧克力蛋糕|chocolate cake on the left\ncheck8|props|Y|chocolate cake on the left\nreview11|visual|1";
   ok(match7(prop).Any(t=>t.pick&&t.zh.Contains("左侧")&&t.en.Contains("left")),"Chinese zone matched to English");
   ok(!match7(prop.Replace("左侧","右侧")).Any(t=>t.pick),"opposite Chinese zone not selected");
   ok(!match7(prop.Replace("|Y|","|U|")).Any(t=>t.pick),"uncertain object not selected");
   var outside=new Tag7{rank=3,i=3,source="复查",verdict="Y",pairOk13=true,reviewRequired=true,zh="前景的青瓷水壶",en="celadon pitcher in the foreground",why="看图支持 · 库外"};
   ok(extra25(outside)&&!automatic11(outside),"optional verified outside detail");
   outside.pairOk13=false;ok(!extra25(outside),"optional detail needs bilingual vote");
   outside.pairOk13=true;outside.blocked=true;ok(!extra25(outside),"blocked details never offered");
   role=modelFile=protectedWords="";custom.Clear();selected.Clear();smart=true;
   refEn=new string[15];refEn[9]="no humans";refEn[8]="close-up of assorted objects";refEn[3]="cakes, pastries, strawberry cake on the left, cream cake in the center, chocolate cake on the right";
   string p=positive();
   ok(p.Contains("assorted cakes and pastries")&&p.Contains("no humans")&&p.Contains("strawberry cake on the left"),"preserve visible assortment");
   ok(!split(p).Contains("cakes")&&!p.Contains("close-up of assorted objects"),"retire duplicate generic tokens");
   ok(krea().Contains("object counts")&&!krea().Contains("character's"),"still life refinement");
   role="fixture_role";ok(!positive().Contains("no humans"),"character replacement takes priority");
   role="";refEn[9]="two people";custom.Text="solo";ok(!positive().Contains("two people")&&positive().Contains("solo"),"manual subject count takes priority");
   custom.Clear();refEn[1]="both people holding hands, holding hands, person on the left extending arm to the right";
   ok(!positive().Contains("both people holding hands")&&positive().Contains("person on the left"),"remove redundant interaction only");
   string picture=Path.Combine(dir,"vertical.png");
   using(var bm=new System.Drawing.Bitmap(90,160))bm.Save(picture,System.Drawing.Imaging.ImageFormat.Png);
   sourceImage=picture;ok(bestSize14()==4,"vertical non-face reference keeps aspect ratio");
   var previous=home;
   try{
    home=Path.Combine(dir,"test-models");var model=Path.Combine(home,@"models\controlnet\controlnet-canny-sdxl-1.0-fp16.safetensors");
    refEn[9]="no humans";refEn[1]="";name="";appliedKey11=sourceKey9(picture);mask84="";
    ok(defaults22(false)[2]=="0","missing contour model never auto-enabled");
    Directory.CreateDirectory(Path.GetDirectoryName(model));File.WriteAllText(model,"fixture");
    ok(defaults22(false)[2]=="2"&&defaults22(true)[2]=="0","dense still life uses SDXL contours only");
    name="fixture";ok(!autoStill25()&&!positive().Contains("no humans"),"role without model path suppresses no humans");
    name="";custom.Text="full body";ok(!autoStill25(),"manual framing wins");
    custom.Clear();appliedKey11="changed";ok(!autoStill25(),"do not reuse changed image");
   }finally{home=previous;}
   smart=false;ok(bestSize14()==0,"manual mode ignores aspect suggestion");
  }catch(Exception ex){log.Add("FAIL "+ex.ToString());}
  File.WriteAllLines("testRC25.log",log);Environment.ExitCode=log.Any(s=>s.StartsWith("FAIL"))?1:0;
 }
}
