using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Studio {
 // Use the same oriented image as the mask editor, independent of viewport size.
 static Rectangle fit34(Size image,Size viewport){
  double factor=Math.Min(viewport.Width/(double)image.Width,viewport.Height/(double)image.Height);
  int w=(int)(factor*image.Width),h=(int)(factor*image.Height);
  return new Rectangle((viewport.Width-w)/2,(viewport.Height-h)/2,w,h);
 }
 static bool usable34(int[] p,Size size){
  if(p==null||p.Length!=6)return false;
  double x=(p[2]-p[0])*size.Width*.001,y=(p[3]-p[1])*size.Height*.001;
  double mx=(2*p[4]-p[0]-p[2])*size.Width*.0005,my=(2*p[5]-p[1]-p[3])*size.Height*.0005;
  double n=x*x+y*y,side=(mx*x+my*y)/n,down=(my*x-mx*y)/n;
  return n>=1296&&Math.Sqrt(n)<=size.Width*.72&&x>=.45*Math.Sqrt(n)&&Math.Abs(side)<=.55&&down>.23&&down<1.34&&my>0;
 }
 int[] mark34(Form parent,Bitmap scene,int[] current){
  if(scene==null)return null;
  using(var dialog=new Form{Text="五官定位 · 按画面左右标记",Font=Font,BackColor=bg,Size=parent.Size,MinimumSize=new Size(px(600),px(410)),StartPosition=FormStartPosition.CenterParent}){
   var shell=grid(dialog,new float[]{100},new float[]{-52,100,-50});
   var message=label(shell,"");
   var view=put(shell,new PictureBox{Image=scene,SizeMode=PictureBoxSizeMode.Zoom,Cursor=Cursors.Cross});
   var bar=grid(shell,new float[]{26,22,22,30},new float[]{100});
   var data=new List<int>(current??new int[0]);
   var reset=btn(bar,"重新标记",()=>{});
   var undo=btn(bar,"撤销一点",()=>{});
   dialog.CancelButton=btn(bar,"取消",()=>dialog.Close());
   var done=btn(bar,"应用五官位置",()=>{dialog.DialogResult=DialogResult.OK;dialog.Close();},true);
   Action refresh=()=>{
    done.Enabled=usable34(data.ToArray(),scene.Size);undo.Enabled=data.Count>0;
    message.Text=data.Count==6?(done.Enabled?"请核对双眼和嘴部中心。左键可重新开始，右键撤销。":"定位不可靠，请按画面从左到右点双眼，再点嘴部。小脸可仅用提示词。"):
      "请点"+new[]{"画面左侧的眼睛中心","画面右侧的眼睛中心","嘴部中心"}[data.Count/2]+" · 右键撤销";
    view.Invalidate();
   };
   reset.Click+=(o,e)=>{data.Clear();refresh();};
   undo.Click+=(o,e)=>{if(data.Count>=2)data.RemoveRange(data.Count-2,2);refresh();};
   view.MouseClick+=(o,e)=>{
    if(e.Button==MouseButtons.Right){undo.PerformClick();return;}
    Rectangle fit=fit34(scene.Size,view.ClientSize);
    if(e.Button!=MouseButtons.Left||!fit.Contains(e.Location))return;
    if(data.Count==6)data.Clear();
    data.Add((int)Math.Round(1000.0*(e.X-fit.X)/fit.Width));data.Add((int)Math.Round(1000.0*(e.Y-fit.Y)/fit.Height));refresh();
   };
   view.Paint+=(o,e)=>{
    Rectangle fit=fit34(scene.Size,view.ClientSize);
    using(var pen=new Pen(Color.Aqua,2)){
     for(int i=0;i<data.Count;i+=2){
      float x=fit.Left+fit.Width*data[i]/1000f,y=fit.Top+fit.Height*data[i+1]/1000f;
      e.Graphics.DrawEllipse(Pens.Black,x-8,y-8,16,16);
      e.Graphics.DrawEllipse(pen,x-6,y-6,12,12);
      e.Graphics.DrawString((1+i/2).ToString(),Font,Brushes.Black,x+9,y-11);
      e.Graphics.DrawString((1+i/2).ToString(),Font,Brushes.Aqua,x+8,y-12);
     }
    }
   };
   refresh();
   return dialog.ShowDialog(parent)==DialogResult.OK?data.ToArray():null;
  }
 }
}
