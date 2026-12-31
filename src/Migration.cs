using System;
using System.IO;

partial class PrimarySwap {
    const string StartupName = "PrimarySwap.lnk";
    static readonly string[] LegacyFiles = {
        "games-v09.xml", "language.txt", "theme.txt", "history.txt",
        "updates-off.txt", "skip-update.txt", "skip-remove-confirmation.txt", "pending-v09.txt"
    };

    // Import before loading any preferences. A failed copy must never look like
    // a valid setting. On retry, files already committed take precedence.
    internal static void ImportSettings(string legacy, string root) {
        string done = Path.Combine(root, ".migration-v131");
        if (File.Exists(done)) return;
        Directory.CreateDirectory(root);
        foreach (string name in LegacyFiles) {
            string source = Path.Combine(legacy, name);
            string target = Path.Combine(root, name == "games-v09.xml" ? "games.xml" : name);
            if (File.Exists(target)) continue;
            FileAttributes attr;
            try { attr = File.GetAttributes(source); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if ((attr & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new IOException("設定ファイルを確認してください / Check settings file: " + source);
            string temp = Path.Combine(root, Guid.NewGuid().ToString("N") + ".tmp");
            try {
                File.Copy(source, temp);
                File.Move(temp, target);
            } finally {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
        // Deleting a preference (e.g. re-enabling updates) must not import it again.
        using (File.Open(done, FileMode.CreateNew, FileAccess.Write)) {}
    }

    internal static void ImportStartup(string folder, string exe) {
        if (String.IsNullOrEmpty(folder)) return;
        string oldPath = Path.Combine(folder, "ScreenLaunch-Watch.lnk");
        if (!File.Exists(oldPath)) return;
        dynamic old = Link(oldPath);
        string target = old.TargetPath;
        if (String.IsNullOrEmpty(target) || old.Arguments != "--tray") return;
        string name = Path.GetFileName(target);
        if (!Catalog.Same(target, exe) && !Catalog.Same(name, "PrimarySwap.exe")
            && !Catalog.Same(name, "ScreenLaunch.exe")) return;

        string dest = Path.Combine(folder, StartupName);
        if (!File.Exists(dest)) {
            dynamic current = Link(dest);
            current.TargetPath = exe;
            current.Arguments = "--tray";
            current.Save();
        }
        dynamic check = Link(dest);
        if (!File.Exists(dest) || !Catalog.Same(check.TargetPath, exe) || check.Arguments != "--tray")
            throw new IOException(Lang.English
                ? "Startup shortcut conflict. The old shortcut was kept. Check: " + dest
                : "自動起動の設定が競合したため、旧ショートカットを残しました。確認先　" + dest);
        File.Delete(oldPath);
    }
}
