using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

class Screens:Panel{
    public List<Display> all=new List<Display>();
    public string selected;
    public Action<string> select;
    public float zoom=1;
    public Screens(){DoubleBuffered=true;BackColor=Skin.Card;Cursor=Cursors.Hand;}
    public Rectangle[] Boxes(){
        if(all.Count==0)return new Rectangle[0];
        int x=all.Min(d=>d.m.x),y=all.Min(d=>d.m.y);
        double k=Math.Min((Width-2.0)/(all.Max(d=>d.m.x+d.m.width)-x),(Height-2.0)/(all.Max(d=>d.m.y+d.m.height)-y));
        int left=(int)((Width-k*(all.Max(d=>d.m.x+d.m.width)-x))/2),top=(int)((Height-k*(all.Max(d=>d.m.y+d.m.height)-y))/2);
        int pad=(int)(5*zoom);
        var boxes=all.Select(d=>new Rectangle(left+(int)((d.m.x-x)*k)+pad,top+(int)((d.m.y-y)*k)+pad,(int)(d.m.width*k)-2*pad,(int)(d.m.height*k)-2*pad)).ToArray();
        if(boxes.Any(b=>b.Width<45*zoom||b.Height<40*zoom)){
            int cols=Math.Min(all.Count,Math.Max(3,(int)Math.Ceiling(Math.Sqrt(all.Count*2)))),rows=(all.Count+cols-1)/cols;
            for(int i=0;i<all.Count;i++)boxes[i]=new Rectangle(i%cols*Width/cols+pad,i/cols*Height/rows+pad,Width/cols-2*pad,Height/rows-2*pad);
        }
        return boxes;
    }
    public static string Num(string n){return n==null?"–":n.Substring(n.LastIndexOf("DISPLAY",StringComparison.Ordinal)+7);}
    int hover=-1;
    protected override void OnMouseMove(MouseEventArgs e){
        int i=Array.FindIndex(Boxes(),r=>r.Contains(e.Location));
        if(i!=hover){hover=i;Invalidate();}
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseClick(MouseEventArgs e){
        base.OnMouseClick(e);if(e.Button!=MouseButtons.Left)return;
        int i=Array.FindIndex(Boxes(),r=>r.Contains(e.Location));if(i>=0)select(all[i].name);
    }
    protected override void OnPaint(PaintEventArgs e){
        var boxes=Boxes();var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        for(int i=0;i<boxes.Length;i++){
            var d=all[i];var r=boxes[i];bool chosen=d.name==selected;
            Skin.Box(g,r,12*zoom,i==hover?Skin.Tint:Skin.Screen,i==hover?Skin.Accent:chosen?Color.Transparent:Skin.Edge,chosen);
            if(chosen&&r.Width>90*zoom&&r.Height>68*zoom){
                float x=r.Right-21*zoom,y=r.Top+21*zoom;
                using(var p=new Pen(Color.White,2.2f*zoom)){
                    p.StartCap=p.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                    g.DrawLines(p,new PointF[]{new PointF(x-6*zoom,y),new PointF(x-2*zoom,y+4*zoom),new PointF(x+6*zoom,y-5*zoom)});
                }
            }
            var color=chosen?Color.White:Skin.Ink;
            string caption=chosen?(d.main&&r.Width>145*zoom?Lang.T("起動先・メイン"):Lang.T("起動先")):d.main?Lang.T("メイン"):"";
            int h=r.Height>=72*zoom&&r.Width>=64*zoom?(int)(26*zoom):0;
            using(var path=new System.Drawing.Drawing2D.GraphicsPath())
            using(var mat=new System.Drawing.Drawing2D.Matrix())
            using(var b=new SolidBrush(color)){
                path.AddString(Num(d.name),FontFamily.GenericSansSerif,1,100,Point.Empty,StringFormat.GenericDefault);
                var a=path.GetBounds();float z=Math.Min(Math.Min(27*zoom,(r.Height-h)*0.55f)/a.Height,r.Width*0.7f/a.Width);
                mat.Translate(r.Left+r.Width/2f,r.Top+(r.Height-h)/2f);mat.Scale(z,z);mat.Translate(-a.Left-a.Width/2,-a.Top-a.Height/2);path.Transform(mat);g.FillPath(b,path);
            }
            if(h>0)TextRenderer.DrawText(g,caption,Font,new Rectangle(r.Left,r.Top+r.Height/2+4,r.Width,h),color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        }
    }
}



