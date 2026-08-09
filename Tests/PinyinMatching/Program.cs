using System;
using System.Diagnostics;
using System.Text;
using DevModeQoL.Localization;

namespace DevModeQoL
{
    /// <summary>Stands in for the plugin's logger so the files under test compile on their own.</summary>
    internal static class Plugin
    {
        internal static readonly StubLog Log = new StubLog();

        internal sealed class StubLog
        {
            public void LogWarning(object message)
            {
                Console.WriteLine("WARN: " + message);
            }
        }
    }

    internal static class Program
    {
        private static int failures;

        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("table available : " + PinyinTable.IsAvailable);
            Console.WriteLine("readings stored : " + PinyinTable.CoveredCharacters);
            Console.WriteLine();

            FullSyllablesInitialsAndMixtures();
            SeveralReadingsPerCharacter();
            RetroflexInitials();
            LatinAndSeparators();
            NamesWithoutHan();

            Console.WriteLine();
            KeystrokeCost();
            WorstCase();

            Console.WriteLine();
            Console.WriteLine(failures == 0 ? "ALL PASS" : failures + " FAILURES");
            return failures == 0 ? 0 : 1;
        }

        /// <summary>The four ways a chinese keyboard is actually typed.</summary>
        private static void FullSyllablesInitialsAndMixtures()
        {
            // 手枪 = shou qiang
            Hit("手枪", "shouqiang", "sq", "shouq", "sqiang", "shouqia", "qiang", "q", "s");
            Miss("手枪", "abc", "sx", "shu", "shouqiangx", "qs");

            // 绷带 = beng dai
            Hit("绷带", "bengdai", "bd", "bengd", "bda");
            Miss("绷带", "bg", "db");

            // 医疗包 = yi liao bao
            Hit("医疗包", "yiliaobao", "ylb", "yliao", "liaobao", "yl");
            Miss("医疗包", "ybl");
        }

        /// <summary>A character read several ways is found under any of its readings.</summary>
        private static void SeveralReadingsPerCharacter()
        {
            // 霰 xian/san, 弹 dan/tan, 枪 qiang
            Hit("霰弹枪", "xiandanqiang", "xdq", "sdq", "xtq", "stq", "xiandq");
            Miss("霰弹枪", "xqd");

            // 长 zhang/chang
            Hit("长剑", "changjian", "zhangjian", "cj", "zj");

            // 重 zhong/chong
            Hit("重机枪", "zhongjiqiang", "chongjiqiang", "zjq", "cjq");
            Miss("重机枪", "zqj");

            // A u-umlaut syllable is spelled both ways in practice
            Hit("绿箭", "lvjian", "lujian", "lj");
        }

        /// <summary>zh, ch and sh are abbreviated to one letter but also typed in full.</summary>
        private static void RetroflexInitials()
        {
            Hit("手枪", "shq");
            Hit("重机枪", "zhjq", "chjq", "zhongjq");
            Hit("长剑", "zhj", "chj");
        }

        /// <summary>Latin and digits are typed; brackets and spaces are stepped over.</summary>
        private static void LatinAndSeparators()
        {
            Hit("9毫米手枪", "9hmsq", "hmsq", "haomi", "sq");
            Miss("9毫米手枪", "8hmsq");

            Hit("医疗 包", "ylb", "yiliaobao");
            Hit("手枪（改）", "sq", "shouqiang");
        }

        /// <summary>A name with no han characters is left to plain substring search.</summary>
        private static void NamesWithoutHan()
        {
            AssertNoPinyinName("Bandage");
            AssertNoPinyinName("9mm");
            AssertNoPinyinName("");
        }

        /// <summary>Rough cost of one keystroke over a spawn menu sized list.</summary>
        private static void KeystrokeCost()
        {
            string[] names =
            {
                "手枪", "霰弹枪", "重机枪", "医疗包", "绷带", "长剑", "步枪", "狙击枪",
                "防弹衣", "止痛药", "手榴弹", "燃烧瓶", "维修工具包", "护目镜", "战术背心"
            };

            PinyinName[] prepared = new PinyinName[500];
            for (int i = 0; i < prepared.Length; i++)
            {
                prepared[i] = PinyinName.Create(names[i % names.Length]);
            }

            string[] queries = { "s", "sq", "shou", "shouq", "shouqiang", "zjq", "x" };

            Stopwatch watch = Stopwatch.StartNew();
            for (int pass = 0; pass < 100; pass++)
            {
                foreach (string query in queries)
                {
                    for (int i = 0; i < prepared.Length; i++)
                    {
                        prepared[i].Matches(query);
                    }
                }
            }

            watch.Stop();
            double perKeystroke = watch.Elapsed.TotalMilliseconds / (100.0 * queries.Length);
            Console.WriteLine("500 names, one keystroke : " + perKeystroke.ToString("F3") + " ms");

            if (perKeystroke > 5.0)
            {
                Fail("a keystroke costs " + perKeystroke.ToString("F3") + " ms over 500 names");
            }
        }

        /// <summary>
        /// The search walks every reading of every character, so it is worth knowing that a long
        /// name of characters with several readings cannot make it run away.
        /// </summary>
        private static void WorstCase()
        {
            foreach (string character in new[] { "行", "乐", "重" })
            {
                string name = string.Empty.PadRight(64, character[0]);
                PinyinName spoken = PinyinName.Create(name);

                string query = string.Empty;
                while (query.Length < 128)
                {
                    query += PinyinTable.GetReadings(character[0])[0];
                }

                query += "zzz";

                Stopwatch watch = Stopwatch.StartNew();
                spoken.Matches(query);
                watch.Stop();

                Console.WriteLine("64 of " + character + ", " + query.Length + " char query : "
                    + watch.Elapsed.TotalMilliseconds.ToString("F2") + " ms");

                if (watch.Elapsed.TotalMilliseconds > 250)
                {
                    Fail("worst case took " + watch.ElapsedMilliseconds + " ms");
                }
            }
        }

        private static void Hit(string name, params string[] queries)
        {
            PinyinName spoken = Prepare(name);
            if (spoken == null)
            {
                return;
            }

            foreach (string query in queries)
            {
                if (!spoken.Matches(query))
                {
                    Fail(name + " should match \"" + query + "\"");
                }
            }
        }

        private static void Miss(string name, params string[] queries)
        {
            PinyinName spoken = Prepare(name);
            if (spoken == null)
            {
                return;
            }

            foreach (string query in queries)
            {
                if (spoken.Matches(query))
                {
                    Fail(name + " should not match \"" + query + "\"");
                }
            }
        }

        private static PinyinName Prepare(string name)
        {
            PinyinName spoken = PinyinName.Create(name);
            if (spoken == null)
            {
                Fail(name + ": expected a pinyin name, got none");
            }

            return spoken;
        }

        private static void AssertNoPinyinName(string name)
        {
            if (PinyinName.Create(name) != null)
            {
                Fail("\"" + name + "\": expected no pinyin name");
            }
        }

        private static void Fail(string message)
        {
            failures++;
            Console.WriteLine("  FAIL " + message);
        }
    }
}
