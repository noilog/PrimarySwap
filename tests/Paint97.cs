using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
class Selection{
 static int count,fullRedraws;
 static void Test(View v,int dpi){
  var handle=v.Handle;
  v.ResizeView(dpi);
  var list=v.Controls.OfType<ListBox>().Single();
  handle=list.Handle;
  int h=list.ItemHeight,w=list.Width,x=(int)(11*v.scale);
  var draw=typeof(ListBox).GetMethod("OnDrawItem",BindingFlags.Instance|BindingFlags.NonPublic);
  using(var img=new Bitmap(w,h*3))using(var gr=Graphics.FromImage(img)){
   Action<int,bool> paint=(i,sel)=>draw.Invoke(list,new object[]{new DrawItemEventArgs(gr,list.Font,new Rectangle(0,i*h,w,h),i,sel?DrawItemState.Selected:DrawItemState.None)});
   list.SelectedIndex=0;
   for(int i=0;i<3;i++)paint(i,i==0);
   InvalidateEventHandler log=(s,e)=>{if(e.InvalidRect.Contains(list.ClientRectangle))fullRedraws++;};
   list.Invalidated+=log;
   foreach(int next in new[]{1,2,0,2,1,0,1,2,1,0}){
    int prev=list.SelectedIndex;
    // Simulate drawing the deselected row before SelectedIndex changes.
    paint(prev,false);
    list.SelectedIndex=next;
    paint(next,true);
    for(int i=0;i<3;i++){
     if(img.GetPixel(x,h*i+h/2).ToArgb()!=(i==next?Skin.Tint:Skin.Card).ToArgb())
      throw new Exception(v.GetType().Name+" stale background at row "+i+" dpi="+dpi);
    }
    count++;
   }
   list.Invalidated-=log;
   using(var full=new Bitmap(w,list.Height)){
    list.DrawToBitmap(full,new Rectangle(Point.Empty,list.Size));
    for(int i=0;i<3;i++)if(full.GetPixel(x,h*i+h/2).ToArgb()!=(i==list.SelectedIndex?Skin.Tint:Skin.Card).ToArgb())throw new Exception("full repaint "+i);
   }
  }
 }
 [STAThread]static int Main(){
  Application.EnableVisualStyles();
  Catalog.Root=Path.Combine(Path.GetTempPath(),"SLDraw-"+Guid.NewGuid().ToString("N"));
  string path=Application.ExecutablePath;
  var games=Enumerable.Range(1,3).Select(i=>new Game{Name="Game "+i,Target=@"\\.\DISPLAY1",FileName=i==1?path:Path.Combine(Catalog.Root,i+".exe")}).ToList();
  try{
   Catalog.Save(games);
   for(int i=0;i<Skin.Names.Length;i++){
    Skin.Set(i);
    using(var f=new PrimarySwap(true))using(var p=new Picker(games)){
     if(!p.Check(path))return 2;
     foreach(int dpi in new[]{96,120,144,168,192}){Test(f,dpi);Test(p,dpi);}
    }
   }
   Console.WriteLine("PASS selection transitions: "+count+" full invalidations="+fullRedraws);return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{File.Delete(Path.Combine(Catalog.Root,"games-v09.xml"));Directory.Delete(Catalog.Root);}
 }
}
