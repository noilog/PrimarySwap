using System;
using System.Windows.Forms;
using System.Reflection;
using System.IO;
using System.Drawing;
class ExitTest {
 [STAThread] static int Main(){
  Application.EnableVisualStyles();
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  Catalog.Root=Path.Combine(Path.GetTempPath(),"quit-"+Guid.NewGuid().ToString("N"));
  var fields=BindingFlags.NonPublic|BindingFlags.Instance;
  try{
   for(int n=0;n<4;n++){
    var menu=new ContextMenuStrip();
    var tray=new NotifyIcon{Visible=false,ContextMenuStrip=menu};
    using(var f=new PrimarySwap(true)){
     var handle=f.Handle;
     typeof(PrimarySwap).GetField("tray",fields).SetValue(f,tray);
     typeof(PrimarySwap).GetMethod("Status",fields).Invoke(f,null);
     var quit=menu.Items.Add("Exit",null,delegate{typeof(PrimarySwap).GetField("quit",fields).SetValue(f,true);f.Close();});
     if(n==1){typeof(PrimarySwap).GetField("explainedTray",fields).SetValue(f,true);f.Close();if(f.IsDisposed)return 4;}
     if(n==2)tray.ContextMenuStrip=null;
     if(n==3)f.Dispose();else quit.PerformClick();
     if(!f.IsDisposed)return 5;
    }
    if(n!=2&&!menu.IsDisposed)return 6;
    menu.Dispose();
    Console.WriteLine("PASS case "+n);
   }
   return 0;
  }catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
 }
}
