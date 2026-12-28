using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

class Display
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Device
    {
        public int size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string desc;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string key;
    }

    [StructLayout(LayoutKind.Explicit, Size = 220)]
    public struct Mode
    {
        [FieldOffset(68)]
        public short size;
        [FieldOffset(72)]
        public int fields;
        [FieldOffset(76)]
        public int x;
        [FieldOffset(80)]
        public int y;
        [FieldOffset(172)]
        public int width;
        [FieldOffset(176)]
        public int height;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string name, int i, ref Device d, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string name, int i, ref Mode m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsEx(string name, ref Mode m, IntPtr h, uint flags, IntPtr p);
    [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW")]
    static extern int Commit(IntPtr a, IntPtr b, IntPtr c, uint f, IntPtr p);
    public string name;
    public Mode m;
    public bool main;
    public override string ToString()
    {
        return name.Substring(4) + "     " + m.width + " × " + m.height + "     (" + m.x + ", " + m.y + ")" + (main ? Lang.T("    現在のメイン") : "");
    }

    public static List<Display> Read()
    {
        var all = new List<Display>();
        var d = new Device
        {
            size = Marshal.SizeOf(typeof(Device))
        };
        for (int i = 0; EnumDisplayDevices(null, i, ref d, 0); i++)
        {
            if ((d.flags & 1) == 0 || (d.flags & 8) != 0)
                continue;
            var m = new Mode
            {
                size = 220
            };
            if (!EnumDisplaySettings(d.name, -1, ref m))
                throw new Exception(Lang.T("画面情報を取得できません。"));
            all.Add(new Display { name = d.name, m = m, main = (d.flags & 4) != 0 });
        }

        if (all.Count(x => x.main) != 1)
            throw new Exception(Lang.T("メイン画面を確認できません。"));
        return all;
    }

    public static Mode Shift(Mode m, Mode origin)
    {
        m.x -= origin.x;
        m.y -= origin.y;
        m.fields = 32;
        return m;
    }

    public static void Apply(List<Display> all, Display target)
    {
        foreach (var d in all.OrderByDescending(x => x == target))
        {
            var m = Shift(d.m, target.m);
            int code = ChangeDisplaySettingsEx(d.name, ref m, IntPtr.Zero, d == target ? 0x10000011u : 0x10000001u, IntPtr.Zero);
            if (code != 0)
                throw new Exception(Lang.T("画面位置の設定に失敗しました (") + code + ")");
        }

        if (Commit(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero) != 0 || Read().Single(x => x.main).name != target.name)
            throw new Exception(Lang.T("メイン画面の切り替えを確認できませんでした。"));
    }
}

