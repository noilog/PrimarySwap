using System;
using System.Reflection;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
class RenameTest{
 static BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Get(object v,string n){return v.GetType().GetField(n,flags).GetValue(v);}
 static void Invoke(object v,string n,object value){v.GetType().GetMethod(n,flags).Invoke(v,new[]{value});}
 static void Key(Control c,Keys key){typeof(Control).GetMethod("OnKeyDown",flags).Invoke(c,new object[]{new KeyEventArgs(key)});}
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 [STAThread] static int Main(){
  Application.EnableVisualStyles();
  Catalog.Root=Path.Combine(Path.GetTempPath(),"SLrename-"+Guid.NewGuid().ToString("N"));
  var data=new List<Game>();
  for(int i=0;i<8;i++)data.Add(new Game{Name="Game "+i,FileName=Path.Combine(Catalog.Root,i+".exe"),Target=@"\\.\DISPLAY2",Seconds=8});
  Catalog.Save(data);
  try{
   using(var f=new PrimarySwap(true)){
    var hwnd=f.Handle;var list=(ListBox)Get(f,"list");hwnd=list.Handle;
    var menu=(ContextMenuStrip)Get(f,"actions");
    Assert(menu.Items.Count==6&&menu.Items[0].Text=="名前を変更"&&menu.Items[1].Text=="ゲームの設定"&&menu.Items[2].Text=="起動中の名前を取得"&&menu.Items[4].Text=="登録を削除","menu");
    foreach(int dpi in new[]{96,120,144,168,192}){
      f.ResizeView(dpi);list.SelectedIndex=0;list.TopIndex=0;
      Invoke(list,"OnMouseDown",new MouseEventArgs(MouseButtons.Right,1,20,list.ItemHeight+10,0));
      Assert(list.SelectedIndex==1,"right click selection");
      Key(list,Keys.F2);var box=(TextBox)Get(f,"nameBox");
      Assert(box.Text=="Game 1"&&box.Left>=list.Left&&box.Right<=list.Right&&box.Top>=list.Top+list.ItemHeight,"F2");
      box.Text="cancel";Key(box,Keys.Escape);
      Assert(Catalog.Load()[1].Name=="Game 1"&&Get(f,"renaming")==null,"cancel");
      Invoke(list,"OnMouseDoubleClick",new MouseEventArgs(MouseButtons.Left,2,20,2*list.ItemHeight+10,0));
      Assert(list.SelectedIndex==2&&Get(f,"renaming")!=null,"double");
      box.Text="  青空物語 "+dpi+"  ";Key(box,Keys.Enter);
      var snapshot=Catalog.Load();
      Assert(snapshot[2].Name=="青空物語 "+dpi&&snapshot[2].Target==data[2].Target&&snapshot[2].Seconds==8&&snapshot[2].FileName==data[2].FileName&&snapshot[1].Name=="Game 1","save");
      list.SelectedIndex=7;Key(list,Keys.F2);Assert(box.Bottom<=list.Bottom&&box.Top>=list.Top,"scrolled");
      box.Text="  ";Key(box,Keys.Enter);Assert(Get(f,"renaming")!=null,"blank");Key(box,Keys.Escape);
      Invoke(f,"StartName","取得名");Assert(box.Text=="取得名","proposal");Key(box,Keys.Escape);
      Assert(Catalog.Load()[7].Name=="Game 7","proposal cancel");
      Console.WriteLine("PASS "+dpi);
    }
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{File.Delete(Path.Combine(Catalog.Root,"games-v09.xml"));Directory.Delete(Catalog.Root);}
 }
}
