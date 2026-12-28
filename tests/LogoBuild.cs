using System;
using System.IO;
using System.Drawing;
class LogoBuild{
 static void Main(){
    int[] sizes={16,20,24,32,40,48,64,96,128,256};
    using(var w=new BinaryWriter(File.Create("PrimarySwap.ico"))){
        w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
        int offset=6+sizes.Length*16;
        foreach(int n in sizes){
            using(var bmp=new Bitmap(n,n))using(var g=Graphics.FromImage(bmp))using(var m=new MemoryStream()){
                Skin.Mark(g,n);bmp.Save(m,System.Drawing.Imaging.ImageFormat.Png);var data=m.ToArray();
                w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);w.Write(data.Length);w.Write(offset);
                var pos=w.BaseStream.Position;w.BaseStream.Position=offset;w.Write(data);offset+=data.Length;w.BaseStream.Position=pos;
            }
        }
    }
 }
}
