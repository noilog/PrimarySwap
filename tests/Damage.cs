using System;
using System.IO;
using System.Collections.Generic;
class Damage{
 static void Main(){
  Catalog.Root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
  string path=Path.Combine(Catalog.Root,"games-v09.xml");
  foreach(string broken in new[]{"<broken","<ArrayOfGame><Game/></ArrayOfGame>","<ArrayOfGame><Game><Name>A</Name><FileName>C:\\dummy.exe</FileName><Seconds>9999999</Seconds></Game></ArrayOfGame>"}){
   File.WriteAllText(path,broken);
   if(Catalog.CheckData(q=>false)||File.ReadAllText(path)!=broken)throw new Exception();
   if(!Catalog.CheckData(q=>true)||File.Exists(path)||Catalog.Load().Count!=0)throw new Exception();
   var files=Directory.GetFiles(Catalog.Root,"*.bak");
   if(files.Length!=1||File.ReadAllText(files[0])!=broken)throw new Exception();File.Delete(files[0]);
  }
  var pending=Path.Combine(Catalog.Root,"pending-v09.txt");File.WriteAllText(pending,"bad");
  try{Recovery.Check(null,null,q=>false);throw new Exception();}catch(OperationCanceledException){}
  if(File.ReadAllText(pending)!="bad")throw new Exception();
  Recovery.Check(null,null,q=>true);
  if(File.Exists(pending))throw new Exception();
  var backup=Directory.GetFiles(Catalog.Root,"*.bak")[0];if(File.ReadAllText(backup)!="bad")throw new Exception();
  File.Delete(backup);Directory.Delete(Catalog.Root);Console.WriteLine("PASS corruption");
 }
}
