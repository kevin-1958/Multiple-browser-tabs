using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace MultiBrowser
{
    public static class Store
    {
        /// <summary>仅用于离线预览/测试时重定向数据目录，正常运行保持 null</summary>
        public static string DataOverride;

        private static string resolvedDir;
        private static string fallbackNote;

        /// <summary>数据目录不是首选位置时的说明文字（正常为 null）</summary>
        public static string FallbackNote { get { return fallbackNote; } }

        /// <summary>首选数据目录：%AppData%\MultiBrowser</summary>
        public static string PrimaryDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultiBrowser"); }
        }

        public static string DataDir
        {
            get
            {
                if (!string.IsNullOrEmpty(DataOverride)) return DataOverride;
                if (resolvedDir == null) resolvedDir = ResolveDataDir();
                return resolvedDir;
            }
        }

        /// <summary>按优先级挑选一个可写的数据目录，避免“访问被拒绝”直接把功能卡死</summary>
        private static string ResolveDataDir()
        {
            string primary = PrimaryDir;
            List<string> plan = new List<string>();
            string env = Environment.GetEnvironmentVariable("MULTIBROWSER_DATA");
            if (!string.IsNullOrEmpty(env)) plan.Add(env);
            if (!Contains(plan, primary)) plan.Add(primary);

            string exeDir = null;
            try { exeDir = Path.GetDirectoryName(Application.ExecutablePath); }
            catch { }
            if (!string.IsNullOrEmpty(exeDir))
            {
                string p = Path.Combine(exeDir, "MultiBrowserData");
                if (!Contains(plan, p)) plan.Add(p);
            }
            string common = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "MultiBrowser");
            if (!Contains(plan, common)) plan.Add(common);

            // 第一轮：找可写目录
            for (int i = 0; i < plan.Count; i++)
            {
                if (CanWrite(plan[i]))
                {
                    if (i > 0)
                    {
                        fallbackNote = "数据目录已切换到：" + plan[i];
                        Log("数据目录切换到 " + plan[i]);
                    }
                    return plan[i];
                }
            }

            // 第二轮：即使不可写，也优先选已有 data.json 的目录，至少让用户看到原有配置
            for (int i = 0; i < plan.Count; i++)
            {
                if (HasData(plan[i]))
                {
                    fallbackNote = "数据目录无法写入，改动可能保存失败：" + plan[i];
                    Log("数据目录只读 " + plan[i]);
                    return plan[i];
                }
            }

            fallbackNote = "找不到可写的数据目录：" + plan[0];
            return plan[0];
        }

        private static bool Contains(List<string> list, string dir)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], dir, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static bool HasData(string dir)
        {
            try { return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "data.json")); }
            catch { return false; }
        }

        /// <summary>目录是否可创建文件（只做一次轻量写入测试）</summary>
        public static bool CanWrite(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
                byte[] data = new byte[] { 65 };
                using (FileStream fs = new FileStream(probe, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    fs.Write(data, 0, data.Length);
                }
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        public static string DataFile
        {
            get { return Path.Combine(DataDir, "data.json"); }
        }

        public static string DefaultRoot
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "MultiBrowser", "Profiles");
            }
        }

        public static AppData Load()
        {
            AppData d = null;
            try
            {
                if (File.Exists(DataFile))
                {
                    string json = File.ReadAllText(DataFile, Encoding.UTF8);
                    d = Deserialize(json);
                }
            }
            catch (Exception ex)
            {
                Log("读取配置失败: " + ex.Message);
                d = null;
            }
            if (d == null) d = new AppData();
            Normalize(d);
            return d;
        }

        public static void Normalize(AppData d)
        {
            if (d.Categories == null) d.Categories = new List<Category>();
            if (string.IsNullOrEmpty(d.Root) || d.Root.Trim().Length == 0) d.Root = DefaultRoot;
            for (int i = 0; i < d.Categories.Count; i++)
            {
                Category c = d.Categories[i];
                if (c.Configs == null) c.Configs = new List<ProfileConfig>();
                if (c.Index < 1) c.Index = 1;
                if (c.Index > 99) c.Index = 99;
                if (string.IsNullOrEmpty(c.Name)) c.Name = "分类-" + c.Index.ToString("D2");
                for (int k = 0; k < c.Configs.Count; k++)
                {
                    ProfileConfig p = c.Configs[k];
                    if (p.Seq < 1) p.Seq = 1;
                    if (string.IsNullOrEmpty(p.Name)) p.Name = "配置" + p.Seq;
                    if (string.IsNullOrEmpty(p.Dir))
                        p.Dir = Rules.DirFor(d.Root, Rules.Number(c.Index, p.Seq));
                }
            }
        }

        public static void Save(AppData d)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                string json = Serialize(d);
                string tmp = DataFile + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(DataFile)) File.Delete(DataFile);
                File.Move(tmp, DataFile);
            }
            catch (Exception ex)
            {
                Log("保存配置失败(" + DataDir + "): " + ex.Message);
                MessageBox.Show("保存配置失败：" + ex.Message +
                                "\r\n\r\n目标目录：" + DataDir +
                                "\r\n可点右上角齿轮 →「数据目录设置」换一个可写目录。",
                                "多开浏览器配置管理器",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public static string Serialize(AppData d)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppData));
            using (MemoryStream ms = new MemoryStream())
            {
                ser.WriteObject(ms, d);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static AppData Deserialize(string json)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppData));
            using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (AppData)ser.ReadObject(ms);
            }
        }

        public static void Log(string msg)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.AppendAllText(Path.Combine(DataDir, "app.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine,
                    Encoding.UTF8);
            }
            catch { }
        }

        /// <summary>创建配置，返回 null 表示分类已满</summary>
        public static ProfileConfig CreateConfig(AppData d, Category cat, string name)
        {
            int seq = cat.NextSeq();
            if (seq == 0) return null;
            ProfileConfig p = new ProfileConfig();
            p.Seq = seq;
            p.Name = name;
            p.Created = DateTime.Now.Ticks;
            p.Dir = Rules.DirFor(d.Root, Rules.Number(cat.Index, seq));
            cat.Configs.Add(p);
            cat.Configs.Sort(delegate(ProfileConfig a, ProfileConfig b) { return a.Seq.CompareTo(b.Seq); });
            return p;
        }

        public static void DeleteProfileData(ProfileConfig p)
        {
            try
            {
                if (p != null && !string.IsNullOrEmpty(p.Dir) && Directory.Exists(p.Dir))
                {
                    Directory.Delete(p.Dir, true);
                }
            }
            catch (Exception ex)
            {
                Log("删除数据目录失败: " + ex.Message);
                MessageBox.Show("数据目录删除失败（浏览器可能正在运行）：" + ex.Message,
                                "多开浏览器配置管理器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
