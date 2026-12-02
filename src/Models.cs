using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace MultiBrowser
{
    /// <summary>单个浏览器配置（一个独立账号环境）</summary>
    [DataContract]
    public class ProfileConfig
    {
        /// <summary>分类内序号 1..999</summary>
        [DataMember(Order = 1)]
        public int Seq = 1;

        [DataMember(Order = 2)]
        public string Name = "";

        /// <summary>--user-data-dir 指向的绝对目录</summary>
        [DataMember(Order = 3)]
        public string Dir = "";

        [DataMember(Order = 4)]
        public long Created = 0;

        /// <summary>追加在命令行后面的自定义参数（每个配置固定保存）</summary>
        [DataMember(Order = 5)]
        public string ExtraArgs = "";

        /// <summary>上次本程序启动该配置的进程号，用于“只关闭自己启动的浏览器”</summary>
        [DataMember(Order = 6)]
        public int LastPid = 0;

        /// <summary>上次启动的进程启动时间（Ticks），防止 PID 被系统复用后误杀</summary>
        [DataMember(Order = 7)]
        public long LastPidStart = 0;
    }

    /// <summary>分类，最多 99 个，序号 01..99</summary>
    [DataContract]
    public class Category
    {
        [DataMember(Order = 1)]
        public int Index = 1;

        [DataMember(Order = 2)]
        public string Name = "";

        [DataMember(Order = 3)]
        public List<ProfileConfig> Configs = new List<ProfileConfig>();

        public ProfileConfig Find(int seq)
        {
            for (int i = 0; i < Configs.Count; i++)
            {
                if (Configs[i].Seq == seq) return Configs[i];
            }
            return null;
        }

        public int NextSeq()
        {
            for (int s = 1; s <= 999; s++)
            {
                if (Find(s) == null) return s;
            }
            return 0;
        }

        public string NumberOf(ProfileConfig cfg)
        {
            return Rules.Number(Index, cfg.Seq);
        }
    }

    [DataContract]
    public class AppData
    {
        [DataMember(Order = 1)]
        public int Version = 1;

        /// <summary>新建配置时使用的数据根目录</summary>
        [DataMember(Order = 2)]
        public string Root = "";

        /// <summary>选中的浏览器可执行文件</summary>
        [DataMember(Order = 3)]
        public string BrowserPath = "";

        [DataMember(Order = 4)]
        public List<Category> Categories = new List<Category>();

        /// <summary>启动前：若该配置自己的浏览器还在跑，先关掉（默认开）</summary>
        [DataMember(Order = 5)]
        public bool KillOwnBeforeLaunch = true;

        /// <summary>启动前：关闭所有该浏览器进程，包括用户日常使用的（默认关，危险）</summary>
        [DataMember(Order = 6)]
        public bool KillAllBeforeLaunch = false;

        /// <summary>界面语言：zh / en</summary>
        [DataMember(Order = 7)]
        public string Language = "zh";

        public Category Find(int index)
        {
            for (int i = 0; i < Categories.Count; i++)
            {
                if (Categories[i].Index == index) return Categories[i];
            }
            return null;
        }

        public Category FindByName(string name)
        {
            for (int i = 0; i < Categories.Count; i++)
            {
                if (string.Equals(Categories[i].Name, name, StringComparison.OrdinalIgnoreCase)) return Categories[i];
            }
            return null;
        }

        public int NextIndex()
        {
            for (int i = 1; i <= 99; i++)
            {
                if (Find(i) == null) return i;
            }
            return 0;
        }

        public int TotalConfigs()
        {
            int n = 0;
            for (int i = 0; i < Categories.Count; i++) n += Categories[i].Configs.Count;
            return n;
        }
    }

    /// <summary>编号规则：01001 / 02001 ...</summary>
    public static class Rules
    {
        public const int MaxCategories = 99;
        public const int MaxConfigsPerCategory = 999;

        public static string Number(int catIndex, int seq)
        {
            return (catIndex * 1000 + seq).ToString("D5");
        }

        public static string DirFor(string root, string number)
        {
            string r = (root == null) ? "" : root.TrimEnd('\\', '/');
            if (r.Length == 0) r = Store.DefaultRoot;
            return System.IO.Path.Combine(r, number);
        }

        /// <summary>取名字首字作为头像字符</summary>
        public static string Initial(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            string s = name.Trim();
            if (s.Length == 0) return "?";
            return s.Substring(0, 1).ToUpperInvariant();
        }
    }
}
