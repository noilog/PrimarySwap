using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
class Crash{
    static int Main(string[] args){
        try{if(args.Length==0){
            var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"SLCrash-"+Guid.NewGuid().ToString("N")));
            using(var child=Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"\""+temp.FullName+"\""){UseShellExecute=false,CreateNoWindow=true})){
                if(!child.WaitForExit(10000)||child.ExitCode==0)return 2;
            }
            Console.WriteLine("files "+temp.GetFiles().Length);Catalog.Root=temp.FullName;
            var a=new Display{name=@"\\.\DISPLAY1",m=new Display.Mode{x=-1920,width=1920,height=1080}};
            var b=new Display{name=@"\\.\DISPLAY2",main=true,m=new Display.Mode{width=1920,height=1080}};
            bool restored=false;
            Recovery.Check(()=>new List<Display>{a,b},(all,d)=>restored=d.name==@"\\.\DISPLAY1",s=>true);
            if(!restored)return 3;
            temp.Delete();Console.WriteLine("PASS recovery after child process kill");return 0;
        }
        Catalog.Root=args[0];
        var w=new Watcher{Persist=true,Read=()=>new List<Display>{new Display{name=@"\\.\DISPLAY1",main=true,m=new Display.Mode{width=1920,height=1080}},new Display{name=@"\\.\DISPLAY2",m=new Display.Mode{x=1920,width=1920,height=1080}}},Apply=(all,d)=>{}};
        w.Tick(new Dictionary<uint,Game>{{1,new Game{Target=@"\\.\DISPLAY2"}}});
        Process.GetCurrentProcess().Kill();return 0;}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message);return 4;}
    }
}
