using System;
using System.Windows.Forms;
using System.Drawing;
partial class Studio{
 class SoftCombo:ComboBox{
  public SoftCombo(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=px(23);Cursor=Cursors.Hand;}
  protected override void OnDrawItem(DrawItemEventArgs e){
   if(e.Index<0||e.Index>=Items.Count)return;
   bool sel=(e.State&DrawItemState.Selected)!=0;
   using(var b=new SolidBrush(sel?slate:tone(41)))e.Graphics.FillRectangle(b,e.Bounds);
   ink(e.Graphics," "+GetItemText(Items[e.Index]),Font,sel?mint:ForeColor,e.Bounds,false);
  }
  protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if((m.Msg==15||(m.Msg==791||m.Msg==792))&&Parent!=null&&IsHandleCreated){
    using(var g=(m.Msg==791||m.Msg==792)&&m.WParam!=IntPtr.Zero?Graphics.FromHdc(m.WParam):CreateGraphics()){
     using(var surface=new SolidBrush(Parent.BackColor))g.FillRectangle(surface,ClientRectangle);
     pill(g,ClientRectangle,px(10),tone(47),Focused?mint:tone(68));
     ink(g,Text,Font,Enabled?ForeColor:subtle,new Rectangle(px(9),0,Width-px(37),Height),false);
     icon(g,"\uE70D",subtle,new Rectangle(Width-px(25),0,px(20),Height));
    }
   }
  }
 }
 class SoftMeter:Control{
  int val;public int Value{get{return val;}set{val=Math.Max(0,Math.Min(100,value));Invalidate();}}
  public SoftMeter(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(Parent.BackColor);var r=new Rectangle(1,(Height-px(6))/2,Width-2,px(6));
   pill(e.Graphics,r,px(3),tone(57),Color.Transparent);r.Width=r.Width*val/100;pill(e.Graphics,r,px(3),mint,Color.Transparent);
  }
 }
 class Tick:CheckBox{
  public Tick(){DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;using(var surface=new SolidBrush(Parent.BackColor))g.FillRectangle(surface,ClientRectangle);var r=new Rectangle(2,(Height-px(15))/2,px(15),px(15));
   pill(g,r,px(5),Checked?mint:tone(44),Focused&&ShowFocusCues?tone(241):Checked?mint:tone(121));if(Checked)using(var f=new Font("Segoe UI",9,FontStyle.Bold))ink(g,"✓",f,tone(27),r,true);
   ink(g,Text,Font,Enabled?ForeColor:subtle,new Rectangle(px(23),0,Width-px(23),Height),false);
  }
  public override Size GetPreferredSize(Size s){var d=base.GetPreferredSize(s);return new Size(d.Width+px(15),d.Height+px(6));}
 }
}


