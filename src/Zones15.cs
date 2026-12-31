using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio {
 static int[] box15(D data){
  if(data==null||!data.ContainsKey("hand15"))return null;
  var values=data["hand15"] as IList;
  if(values==null||values.Count!=4||values.Cast<object>().Any(x=>!(x is int)||(int)x<0||(int)x>1000))return null;
  var a=values.Cast<int>().ToArray();
  return a[2]-a[0]>=12&&a[3]-a[1]>=12?a:null;
 }
 bool ready15(){
  if(!autoFace14()||marks14==null||stale11())return false;
  var t=targets14();
  if(!t.ContainsKey("marks"))return false;
  if(get(t,"hands")=="0")return true;
  if(get(t,"hands")!="1"||get(t,"contact")==""||box15(marks14)==null)return false;
  int mid=(box15(marks14)[0]+box15(marks14)[2])/2;
  return get(t,"side")== (mid<(int)marks14["x"]?"left":"right");
 }
 void enable15(D data){
  if(!ready15()||!data.ContainsKey("portrait14")||get(data,"turbo4")=="True"||data.ContainsKey("mask84"))
   throw new InvalidDataException("特写分区需要有效的 SDXL 面部特写和定位。请重新解析，在面部核对确认手数、动作和画面方位，框选单手。双手或不明手势可用中轮廓。");
  data["zones15"]=true;
  if(get(marks14,"focus16")=="True")data["focus16"]=true;
  var regions=regions16(marks14);
  if(regions.Length>0)data["keep16"]=regions;
  var redraw=redraw18(marks14);if(redraw.Length>0)data["redraw18"]=redraw;
 }
 static RectangleF fit15(Size size,Size img){
  if(size.Width<=0||size.Height<=0||img.Width<=0||img.Height<=0)return RectangleF.Empty;
  float k=Math.Min((float)size.Width/img.Width,(float)size.Height/img.Height);
  return new RectangleF((size.Width-img.Width*k)/2,(size.Height-img.Height*k)/2,img.Width*k,img.Height*k);
 }
 static Point norm15(RectangleF r,Point p){
  return new Point(Math.Max(0,Math.Min(1000,(int)Math.Round((p.X-r.X)*1000/r.Width))),
                   Math.Max(0,Math.Min(1000,(int)Math.Round((p.Y-r.Y)*1000/r.Height))));
 }
 // A local selection is committed only when the parent dialog is accepted.
 Func<int[]> select15(PictureBox panel,int[] initial,bool protect=false,Func<bool> enabled=null){
  var value=initial;
  Func<RectangleF> canvas=()=>panel.Image==null?RectangleF.Empty:fit15(panel.ClientSize,panel.Image.Size);
  Point start=Point.Empty;bool active=false;panel.Cursor=Cursors.Cross;
  panel.MouseDown+=(sender,e)=>{
   if(enabled!=null&&!enabled())return;
   if(e.Button==MouseButtons.Right){active=false;panel.Capture=false;value=null;panel.Invalidate();return;}
   var r=canvas();
   if(e.Button!=MouseButtons.Left||!r.Contains(e.Location))return;
   start=norm15(r,e.Location);active=true;panel.Capture=true;
  };
  Action<Point> update=end=>{
   var r=canvas();if(!active||r.IsEmpty)return;
   Point p=norm15(r,end);
   value=new[]{Math.Min(start.X,p.X),Math.Min(start.Y,p.Y),Math.Max(start.X,p.X),Math.Max(start.Y,p.Y)};panel.Invalidate();
  };
  panel.MouseMove+=(sender,e)=>update(e.Location);
  panel.MouseUp+=(sender,e)=>{if(!active)return;update(e.Location);active=false;panel.Capture=false;if(box15(new D{{"hand15",value}})==null)value=null;panel.Invalidate();};
  panel.MouseCaptureChanged+=(o,e)=>{if(!panel.Capture)active=false;};
  panel.Paint+=(sender,e)=>{
   var r=canvas();if(value==null||r.IsEmpty)return;
   float l=r.Left+value[0]*r.Width/1000,t=r.Top+value[1]*r.Height/1000;
   float w=(value[2]-value[0])*r.Width/1000,h=(value[3]-value[1])*r.Height/1000;
   Color tint=protect?Color.Gold:mint;
   using(var b=new SolidBrush(Color.FromArgb(42,tint)))e.Graphics.FillRectangle(b,l,t,w,h);
   using(var p=new Pen(Color.FromArgb(150,Color.Black),4))e.Graphics.DrawRectangle(p,l,t,w,h);
   using(var p=new Pen(tint,2))e.Graphics.DrawRectangle(p,l,t,w,h);
  };
  return ()=>box15(new D{{"hand15",value}});
 }
 D repairDialog15(Form parent,Image image){
  D selection=null;
  using(var w=new Form{Text="手脸细修  ·  SDXL",BackColor=bg,Font=Font,StartPosition=FormStartPosition.CenterParent,Size=parent.Size}){
   var page=grid(w,new float[]{100},new float[]{-52,100,-62});
   var hint=label(page,"左键框选手和手腕（绿）。按住 Shift 拖框保护眼睛等细节（金）。右键清当前框，原图保留。");
   var pic=put(page,new PictureBox{Image=image,SizeMode=PictureBoxSizeMode.Zoom});
   Func<bool> shift=()=> (Control.ModifierKeys & Keys.Shift)!=0;
   var read=select15(pic,null,false,()=>!shift());
   var keep=select15(pic,null,true,shift);
   var bar=grid(page,new float[]{35,25,18,22},new float[]{100});
   var mode=put(bar,new SoftCombo{DropDownStyle=ComboBoxStyle.DropDownList});
   mode.Items.AddRange(new[]{"修复手指和手腕","去除多余的手","按参考轮廓去手","Impact · 自动修脸","Impact · 自动修手"});mode.SelectedIndex=0;
   string manual17=hint.Text;
   mode.SelectedIndexChanged+=(o,e)=>hint.Text=mode.SelectedIndex<3?manual17:"仅连接 8188  ·  自动处理所有检出目标，不用手绘框。需要避开眼睛或其他区域时请用手动模式。";
   var variants=put(bar,new Tick{Text="生成 3 张对比",Checked=false});
   btn(bar,"取消",()=>w.Close());
   btn(bar,"生成修复图",()=>{
    if(mode.SelectedIndex>2){
     if(read()!=null||keep()!=null){hint.Text="已画修复区或保护区，请选手动修复，或右键及 Shift + 右键清框后再自动细修。";return;}
     selection=new D{{"reference",false},{"count",variants.Checked?3:1},{"action",mode.SelectedIndex==3?"face17":"hand17"}};w.Close();return;
    }
    var rect=read();
    if(rect==null||(rect[2]-rect[0])*(rect[3]-rect[1])>360000){hint.Text="请先框选一只手，范围不要超过画面 36%。";return;}
    if(mode.SelectedIndex==2&&(!File.Exists(sourceImage)||stale11()||mask84!="")){
     hint.Text="请先应用未变化的构图参考图并关闭局部换角，或选择普通去手。";return;
    }
    selection=new D{{"reference",mode.SelectedIndex==2},{"count",variants.Checked?3:1},{"rect",rect},{"action",mode.SelectedIndex>0?"erase":"fix"}};if(keep()!=null)selection["protect"]=keep();w.Close();
   },true);
   w.ShowDialog(parent);pic.Image=null;
  }
  return selection;
 }
}
