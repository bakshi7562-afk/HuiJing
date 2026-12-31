using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 static void module14(string folder){
  resource18(folder,"runtime20");
  using(var src=typeof(Studio).Assembly.GetManifestResourceStream("zones15"))
  using(var dst=File.Create(Path.Combine(folder,"zones15.py")))src.CopyTo(dst);
  using(var src=typeof(Studio).Assembly.GetManifestResourceStream("portrait14"))
  using(var dst=File.Create(Path.Combine(folder,"portrait14.py")))src.CopyTo(dst);
 }
 // All raw coordinates are in the oriented image, measured from the top left.
 const string mark14="@face14:";
 D marks14;
 bool guard14=true;
 static D measurement14(D observation){
  if(observation==null||!observation.ContainsKey("marks"))return null;
  var pts=observation["marks"] as D;
  if(pts==null||pts.Keys.Except(new[]{"x","y","chin","span","aspect","hand15","dy16","keep16","focus16","redraw18"}).Any()||!markOptions16(pts)||pts.ContainsKey("aspect")&&(!(pts["aspect"] is int)||(int)pts["aspect"]<=0)||pts.ContainsKey("hand15")&&box15(pts)==null||new[]{"x","y","chin","span"}.Any(k=>!pts.ContainsKey(k)||!(pts[k] is int)||(int)pts[k]<0||(int)pts[k]>1000))return null;
  int x=(int)pts["x"],y=(int)pts["y"],chin=(int)pts["chin"],span=(int)pts["span"];
  return y>0&&chin>y&&span>0&&span<=2*Math.Min(x,1000-x)?pts:null;
 }
 static string measureLabel14(D m){
  return m==null?"未定位双眼与下巴 · 可手动设定面部条件":string.Format("双眼中心 {0:0.#}% / {1:0.#}%   ·   下巴纵坐标 {2:0.#}%   ·   眼线到下巴 {3:0.#}%",(int)m["x"]/10d,(int)m["y"]/10d,(int)m["chin"]/10d,((int)m["chin"]-(int)m["y"])/10d);
 }
 static D read14(string raw){
  var rows=raw.Split('\n').Select(x=>x.Trim()).ToArray();
  if(!rows.Contains("review11|visual|1"))return null;
  var data=rows.Where(x=>x.StartsWith("portrait14|1|")).ToArray();
  if(data.Length!=1||data[0].Length>1024)return null;
  try{
   var d=J().Deserialize<D>(data[0].Split('|').Last());var m=measurement14(d);
   if(m==null||(int)m["chin"]-(int)m["y"]<146)return null;
   if(m.ContainsKey("redraw18")||m.ContainsKey("keep16")||m.ContainsKey("focus16"))return null;
   if(d.ContainsKey("dy16")&&d["dy16"] is int&&Math.Abs((long)(int)d["dy16"])<=800)m["dy16"]=d["dy16"];
   var hand=box15(d);
   if(hand!=null&&get(d,"hands")=="1")m["hand15"]=hand;
   return d;
  }catch{return null;}
 }
 D prepare14(string[] plan){
  if(plan[3]!="@05")return null;
  var tags=J().Deserialize<string[]>(plan[4]).Skip(42).Where(t=>t!=null&&t.StartsWith(mark14)).ToArray();
  if(tags.Length==0)return null;
  if(tags.Length!=1||tags[0].Length>8192)throw new InvalidDataException("面部设置重复或不完整");
  var d=J().Deserialize<D>(tags[0].Substring(mark14.Length));
  if(d==null||!d.ContainsKey("guard")||!(d["guard"] is bool)||d.ContainsKey("marks")&&(measurement14(d)==null||get(d,"source")==""))
   throw new InvalidDataException("面部位置记录无效，请核对方案");
  return d;
 }
 IEnumerable<string> withFace14(IEnumerable<string> z){
  if(marks14==null&&guard14)return z;
  var data=new D{{"guard",guard14}};
  if(marks14!=null&&appliedKey11!=""){data["marks"]=marks14;data["source"]=appliedKey11;}
  return z.Concat(new[]{mark14+J().Serialize(data)});
 }
 // Exact label, value, English. No model text is inserted into this table.
 static readonly string[][] choices14={
  new[]{"景别","shot","面部大特写|extreme|extreme close-up","面部特写|face|facial close-up","头肩特写|shoulders|head and shoulders close-up"},
  new[]{"眼睛","eyes","双眼睁开|open|open eyes","眯眼|narrow|squinting","双眼闭合|closed|closed eyes","单眼闭合|wink|wink"},
  new[]{"嘴型","mouth","微笑|smile|slight smile","自然放松|neutral|relaxed mouth","嘟嘴|pout|pouting","张嘴|open|open mouth"},
  new[]{"视线","gaze","直视镜头|viewer|looking at viewer","移开视线|away|looking away"},
  new[]{"可见手数","hands","只见一只手|1|only one hand visible","可见双手|2|both hands visible","手在画外|0|hands out of frame"},
  new[]{"触脸动作","contact","轻抚脸颊|touch|hand lightly touching cheek","手掌托脸|support|cheek resting on palm","拳头托腮|fist|chin resting on fist","双手挤脸|squeeze|both hands squeezing cheeks"},
  new[]{"接触位置","side","画面左侧|left|hand at cheek on image left","画面右侧|right|hand at cheek on image right","左右两侧|both|hands on both cheeks"}
 };
 static int field14(string kind){return kind=="shot"?8:kind=="eyes"||kind=="mouth"||kind=="gaze"?2:1;}
 static string[] exact14(string kind,string code){
  return choices14.First(t=>t[1]==kind).Skip(2).Select(s=>s.Split('|')).FirstOrDefault(a=>a[1]==code);
 }
 static string kind14(string word){
  var k=canon8(plain6(word));
  foreach(var group in choices14)foreach(var pair in group.Skip(2))
   if(k==canon8(pair.Split('|')[2]))return group[1];
  if(shot9(k))return "shot";
  if(rx(k,@"\b(eyes (open|closed|shut)|(?:open|closed|half closed|half lidded|narrowed) eyes|winking|squinting)\b"))return "eyes";
  if(rx(k,@"\b(smiling|smile|pouting|pout|puffed cheeks|parted lips|mouth open|frown|grin|closed mouth)\b"))return "mouth";
  if(rx(k,@"\b(looking (at|to|away|up|down|left|right)|gazing|eye contact)\b"))return "gaze";
  if(rx(k,@"\b(palm facing|cheek squeeze|squeezing cheeks|cupping face|holding face)\b")||contact61(k))return "contact";
  if(rx(k,@"\b(visible hands|both hands visible|one hand visible|hands hidden|hands outside|hands not visible)\b"))return "hands";
  return "";
 }
 static bool mismatch14(string zh,string k){
  return rx(zh,"轻抚|轻触|手靠脸颊")&&rx(k,"resting on (hand|palm)|squeez|support")||
    rx(zh,"用手支着脸颊|手掌托脸|手撑脸")&&rx(k,"hand on cheek|lightly touching|squeez")||
    rx(zh,"睁眼|睁开")&&rx(k,"closed eyes|squint")||rx(zh,"闭眼|闭合")&&rx(k,"open eyes")||
    rx(zh,"单手|一只手")&&rx(k,"both hands|two hands")||rx(zh,"双手|两只手")&&rx(k,"only one hand");
 }
 static void overlay14(List<Tag7> items,string raw){
  var d=read14(raw);if(d==null)return;
  var m=measurement14(d);int gap=(int)m["chin"]-(int)m["y"];
  bool extreme=get(d,"shot")=="extreme"&&gap>=285;
  bool touching=get(d,"side")!=""||d.ContainsKey("extra")||get(d,"hands")=="1"||extreme;
  foreach(var group in choices14){
   string k=group[1],v=get(d,k);
   if(k=="shot"&&!extreme)continue;
   var spec=exact14(k,v);
   if((k=="side"||k=="contact")&&get(d,"hands")!="1"&&get(d,"hands")!="2")spec=null;
   if(k=="gaze"&&get(d,"eyes")!="open")spec=null;
   if(spec==null&&!(k=="contact"&&touching||k=="eyes"&&v=="not_open"||k=="hands"&&d.ContainsKey("extra")))continue;
   int field=field14(k);
   foreach(var a in items.Where(a=>!a.blocked&&a.i!=7&&a.i!=13&&kind14(a.en)==k)){
    if(a.rank<2)a.rank=1;
    a.pairOk13=false;
    a.why="与面部复核重叠或存疑";
   }
   if(spec==null)continue;
   var word=spec[2];var same=items.Where(a=>a.i==field&&canon8(a.en)==canon8(word)).ToArray();
   if(same.Any(a=>a.verdict=="N"||a.verdict=="C"||a.verdict=="U"||a.blocked||a.why=="中英不符"))continue;
   foreach(var a in same)items.Remove(a);
   items.Add(new Tag7{i=field,zh=spec[0],en=word,key=semantic9(word),group="面部核对",axis=k,rank=0,foundation=true,
    raw=measureLabel14(m)+"  ·  "+spec[0]+"（模型估计，请看图核对）",source="面部核对",why=k=="shot"?"比例与取景":"面部复核",reviewRequired=true,verdict="Y"});
  }
 }
 bool face14(){return smart&&rx(canon8(crop9()),@"\b(extreme close up|facial close up|face close up)\b");}
 bool extreme14(){return face14()&&rx(canon8(crop9()),@"\bextreme close up\b");}
 bool autoFace14(){return face14()&&guard14&&File.Exists(sourceImage)&&mask84=="";}
 static bool torso14(string t){
  return rx(canon8(plain6(t)),@"^(?:(?:white|red|black|blue|pink|gold|green|purple|yellow|short|long|detached|bare|puffy|sleeveless|frilled|off shoulder|chest|large|small|lace|strapless) )*(?:dress|bow|sleeves?|bare shoulders|shirt|bodice|corset|jacket|skirt|blouse|torso|chest|upper body|arms?|cleavage|waist|gloves?)$");
 }
 // Resolve against actual enabled words. Custom terms win over reference suggestions.
 D targets14(){
  var d=new D();
  if(!face14()||!guard14)return d;
  var own=split(manual6());var auto=split(refs);
  foreach(var group in choices14.Skip(1)){
   var kind=group[1];
   var terms=own.Where(t=>kind14(t)==kind).ToArray();
   if(terms.Length==0)terms=auto.Where(t=>kind14(t)==kind).ToArray();
   var codes=group.Skip(2).Select(s=>s.Split('|')).Where(p=>terms.Any(t=>canon8(plain6(t))==canon8(p[2]))).ToArray();
   if(codes.Length==1)d[kind]=kind=="hands"?(object)int.Parse(codes[0][1]):codes[0][1];
  }
  if(own.Any(t=>kind14(t)=="contact"||kind14(t)=="side")){
   if(!own.Any(t=>kind14(t)=="side"))d.Remove("side");
   if(!own.Any(t=>kind14(t)=="hands"))d.Remove("hands");
  }
  if(get(d,"eyes")=="closed")d.Remove("gaze");
  if(get(d,"hands")=="0"){d.Remove("contact");d.Remove("side");}
  if(marks14!=null&&manualShot6()==""&&!own.Any(t=>view9(t)=="placement"))d["marks"]=marks14;
  return d;
 }
 IEnumerable<string> negatives14(){
  if(smart&&guard14&&get(countTargets19(),"moon")=="1"){yield return "multiple moons";yield return "duplicate moon";}
  if(!face14()||!guard14)yield break;
  var d=targets14();
  if(extreme14()&&cropFilter){yield return "upper body";yield return "wide shot";yield return "full body";}
  if(get(d,"eyes")=="open"){yield return "closed eyes";yield return "squinting";yield return "wink";}
  if(get(d,"mouth")=="smile"){yield return "pouting";yield return "puffed cheeks";}
  if(get(d,"hands")=="1"){yield return "both hands on cheeks";yield return "extra hands";}
  if(get(d,"contact")=="touch"){yield return "cheek squeeze";yield return "head resting on hand";}
 }
 int bestSize14(){
  double aspect=0;
  if(autoFace14()&&marks14!=null&&marks14.ContainsKey("aspect"))aspect=(int)marks14["aspect"]/1000d;
  else if(smart&&refs!=""&&mask84==""&&File.Exists(sourceImage)){
   try{
    using(var stream=File.Open(sourceImage,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
    using(var im=Image.FromStream(stream,false,false)){
     aspect=(double)im.Width/im.Height;
     if(im.PropertyIdList.Contains(274)){
      int rotation=BitConverter.ToUInt16(im.GetPropertyItem(274).Value,0);
      if(rotation>=5&&rotation<=8)aspect=1/aspect;
     }
    }
   }catch(Exception){return 0;}
  }
  if(aspect<=0)return 0;
  return Enumerable.Range(0,sizesRC10.Length).OrderBy(i=>{
   var wh=sizesRC10[i].Split('×').Select(int.Parse).ToArray();
   return Math.Abs(Math.Log(aspect*wh[1]/wh[0]));
  }).First();
 }
 // ComfyUI ImageScale / crop=center keeps the central strip. Check against
 // coordinates on that strip, never against a stretched full-frame reference.
 static D map14(D m,int width,int height){
  if(m==null||!m.ContainsKey("aspect")||width<=0||height<=0)return m;
  double ratio=(int)m["aspect"]/1000d*height/width;
  double sx=Math.Max(1,ratio),sy=Math.Max(1,1/ratio);
  var copy=new D();
  foreach(var k in new[]{"x","y","chin","span"}){
   double mid=k=="span"?0:500;
   double value=mid+((int)m[k]-mid)*(k=="x"||k=="span"?sx:sy);
   if(value<0||value>1000)return null;
   copy[k]=(int)Math.Round(value);
  }
  return measurement14(new D{{"marks",copy}});
 }
 void attach14(D job,bool correct){
  if(smart&&guard14&&mask84==""&&File.Exists(sourceImage)&&string.Equals(get(job,"reference"),sourceImage,StringComparison.OrdinalIgnoreCase)){
   var count=countTargets19();if(count.Count>0)job["counts19"]=count;
  }
  if(!autoFace14()||!string.Equals(get(job,"reference"),sourceImage,StringComparison.OrdinalIgnoreCase))return;
  var target=targets14();
  if(target.Count==0)return;
  requireSource11(sourceImage,appliedKey11);
  int w,h;
  if(target.ContainsKey("marks")&&get(job,"canny")=="True"&&get(job,"turbo4")!="True"&&get(job,"pose83")==""&&get(job,"adaptive")!="True"&&get(job,"depth10")!="True"&&
      int.TryParse(get(job,"width"),out w)&&int.TryParse(get(job,"height"),out h)){
   var mapped=map14(marks14,w,h);
   if(mapped==null)throw new InvalidDataException("所选画幅会裁掉双眼或下巴，请换接近参考图的尺寸，或在智能引擎关闭面部约束。");
   target["marks"]=mapped;
  }
  if(target.ContainsKey("marks")){
   var points=new D((D)target["marks"]);points.Remove("hand15");points.Remove("focus16");points.Remove("keep16");points.Remove("redraw18");
   points.Remove("dy16");
   if(marks14.ContainsKey("dy16")&&marks14.ContainsKey("aspect")){
    double rise=(int)marks14["dy16"],run=(int)marks14["span"]*(int)marks14["aspect"]/1000d;
    target["tilt16"]=Math.Round(Math.Atan2(rise,run)*180/Math.PI,1);
   }target["marks"]=points;
   if(get(target,"hands")=="1"&&box15(marks14)!=null&&get(target,"side")!=""&&get(target,"contact")!="")job["hand15"]=box15(marks14);
   var original=new D(marks14);original.Remove("hand15");original.Remove("keep16");original.Remove("redraw18");original.Remove("focus16");job["sourceMarks15"]=original;
   job["review15"]=true;
   if(get(target,"hands")=="1"&&get(target,"side")!="")job["detail16"]=true;
  }
  job["portrait14"]=target;
  job["adjust14"]=correct;
 }
}

partial class Studio {
 void portraitEditor14(Form parent,Image image,TextBox[] zh,TextBox[] eng,CheckBox[] boxes,D measured,bool test=false,Action<D> commit=null){
  measured=measured==null?null:new D(measured);
  using(var w=new Form{Text="面部核对  ·  方位按画面左右",BackColor=bg,Font=Font,StartPosition=FormStartPosition.CenterParent,Size=new Size(Math.Min(px(1150),parent.Width),Math.Min(px(680),parent.Height))}){
   var page=grid(w,new float[]{100},new float[]{-50,100,-54});
   Action suggest16=()=>{};
   var toolbar16=grid(page,new float[]{73,27},new float[]{100});
   var status16=label(toolbar16,measureLabel14(measured));
   var body=grid(page,new float[]{58,42},new float[]{100});
   var photo14=put(body,new PictureBox{Image=image,SizeMode=PictureBoxSizeMode.Zoom});
   var handBox=select15(photo14,box15(measured));
   btn(toolbar16,"定位与保留 / 重绘",()=>{
    if(image==null){status16.Text="请先选择参考图并等待预览加载";return;}
    var next=calibrateDialog16(w,image,measured);
    if(!object.ReferenceEquals(next,measured)&&next!=null){measured=next;suggest16();}
    status16.Text=measureLabel14(measured)+" · 保留 "+regions16(measured).Length+" / 重绘 "+redraw18(measured).Length;
    photo14.Invalidate();
   },true);
   photo14.Paint+=(o,e)=>{
    if(image==null||measured==null)return;
    paintRedraw18(e.Graphics,fit15(photo14.ClientSize,image.Size),redraw18(measured));
    paint16(e.Graphics,fit15(photo14.ClientSize,image.Size),measured,regions16(measured),new Point[0],false);
   };
   var right=grid(body,new float[]{100},new float[]{12,12,12,12,12,12,12,16});
   var pick=new ComboBox[choices14.Length];
   for(int i=0;i<pick.Length;i++){
    var group=choices14[i];var row=grid(right,new float[]{32,68},new float[]{100});
    label(row,group[0]);var list=pick[i]=put(row,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
    int index=field14(group[1]);
    list.Items.Add("沿用当前内容");list.Items.Add("清除本项");
    foreach(var s in group.Skip(2)){
     var f=s.Split('|');list.Items.Add(f[0]);
     if(boxes[index].Checked&&split(eng[index].Text).Any(t=>canon8(plain6(t))==canon8(f[2])))list.Items[0]="当前 · "+f[0];
    }
    list.SelectedIndex=0;
   }
   suggest16=()=>{
    if(pick[0].SelectedIndex==0&&(!boxes[8].Checked||!split(eng[8].Text).Any(t=>kind14(t)=="shot")))
     pick[0].SelectedIndex=(int)measured["chin"]-(int)measured["y"]>=285?2:3;
   };
   var hint=label(right,"圆点为双眼，虚线为下巴。左键框单手，右键清除。缺少定位可点上方按钮。");
   var bar=grid(page,new float[]{40,26,34},new float[]{100});
   label(bar,"仅更新改动的选项，请核对英文栏。");
   btn(bar,"取消",()=>w.Close());
   var apply=btn(bar,"更新参考词",()=>{
    var updated=eng.Select(t=>split(t.Text).ToList()).ToArray();var edited=new HashSet<int>();
    for(int i=0;i<pick.Length;i++){
     int n=pick[i].SelectedIndex;if(n<1)continue;
     var g=choices14[i];int index=field14(g[1]);
     updated[index].RemoveAll(t=>kind14(t)==g[1]);
     if(n>=2)updated[index].Add(g[n].Split('|')[2]);edited.Add(index);
    }
    var all=updated[1].Concat(updated[2]).Select(id6).ToList();
    if(all.Contains("hands out of frame")&&all.Any(t=>kind14(t)=="contact"||kind14(t)=="side")||
       all.Contains("only one hand visible")&&all.Any(t=>t.StartsWith("both hands")||t=="hands on both cheeks")||
       all.Contains("closed eyes")&&all.Any(t=>kind14(t)=="gaze")){
     hint.Text="选项有冲突，请核对手数与动作、眼睛与视线，或清除冲突项。";return;
    }
    foreach(var index in edited){
     var words=updated[index];
     eng[index].Text=string.Join(", ",words);
     zh[index].Text=string.Join("，",words.Select(t=>{
      var f=choices14.SelectMany(g=>g.Skip(2)).Select(s=>s.Split('|')).FirstOrDefault(a=>a[2]==t);
      return f==null?cn(t):f[0];
     }));
     boxes[index].Checked=words.Count>0;
    }
    if(measured!=null){
     var box=handBox();
     if(box==null)measured.Remove("hand15");else measured["hand15"]=box;
     if(commit!=null)commit(measured);
    }
    w.Close();
   },true);
   if(test){w.Opacity=0;w.ShowInTaskbar=false;w.Shown+=(o,e)=>{foreach(var q in pick)q.SelectedIndex=2;apply.PerformClick();};}
   w.ShowDialog(parent);photo14.Image=null;
  }
 }
}
