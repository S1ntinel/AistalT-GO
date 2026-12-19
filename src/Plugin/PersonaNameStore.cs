using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using I2.Loc;
using InfantGod.Core.Localization;
using Newtonsoft.Json;
using UnityEngine;

namespace L1nkO.PersonaRenamer
{
    public sealed class PersonaSlot
    {
        public int Index { get; }
        public string TechName { get; }
        public string NameKey { get; }
        public string DefaultZhName { get; }
        public string DefaultZhTwName { get; }
        public string IconRelativePath { get; }

        public PersonaSlot(int index, string techName, string nameKey, string defaultZhName, string defaultZhTwName, string iconRelativePath)
        {
            Index = index;
            TechName = techName;
            NameKey = nameKey;
            DefaultZhName = defaultZhName;
            DefaultZhTwName = defaultZhTwName;
            IconRelativePath = iconRelativePath;
        }
    }

    public sealed class PersonaNameConfig
    {
        public string Empathy { get; set; } = "";
        public string Tech { get; set; } = "";
        public string Troll { get; set; } = "";
        public string Kitsch { get; set; } = "";

        // Optional Day1 persona card tagline overrides (empty = use built-in Option D localized taglines)
        public string TaglineEmpathy { get; set; } = "";
        public string TaglineTech { get; set; } = "";
        public string TaglineTroll { get; set; } = "";
        public string TaglineKitsch { get; set; } = "";
    }

    public static class PersonaNameStore
    {
        public static readonly PersonaSlot[] Slots =
        {
            new PersonaSlot(0, "Empathy", "Empathy_name", "共情", "共情", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Empathy.png"),
            new PersonaSlot(1, "Tech",    "Tech_name",    "技术", "技術", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Tech.png"),
            new PersonaSlot(2, "Troll",   "Troll_name",   "键政", "鍵政", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Troll.png"),
            new PersonaSlot(3, "Kitsch",  "Kitsch_name",  "媚俗", "媚俗", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Kitsch.png"),
        };

        // Built-in default persona names per supported language [langCode -> [Empathy, Tech, Troll, Kitsch]]
        private static readonly Dictionary<string, string[]> DefaultNamesByLang =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-CN"] = new[] { "共情", "技术", "键政", "媚俗" },
                ["zh-TW"] = new[] { "共情", "技術", "鍵政", "媚俗" },
                ["en"]    = new[] { "Empathy", "Tech", "Troll", "Kitsch" },
                ["ja"]    = new[] { "共感", "技術", "鍵政", "キッチュ" },
                ["ko"]    = new[] { "공감", "테크", "트롤", "키치" },
                ["ru"]    = new[] { "Эмпатия", "Техно", "Полит", "Кич" },
                ["de"]    = new[] { "Empathie", "Tech", "Troll", "Kitsch" },
                ["fr"]    = new[] { "Empathie", "Tech", "Troll", "Kitsch" },
                ["es-US"] = new[] { "Empatía", "Tech", "Troll", "Kitsch" },
                ["pt-BR"] = new[] { "Empatia", "Tech", "Troll", "Kitsch" },
                ["bg"]    = new[] { "Емпатия", "Технология", "Политика", "Кич" },
            };

        // Localized right-hand initial persona tag in AISTALT.exe MindMap header ("<CustomName> // <InitialPersonaTag>").
        // Always language-adapted to the current UI language and never replaced with custom persona names.
        private static readonly Dictionary<string, string[]> MindMapInitialPersonaTagsByLang =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-CN"] = new[] { "共情", "技术", "键政", "媚俗" },
                ["zh-TW"] = new[] { "共情", "技術", "鍵政", "媚俗" },
                ["en"]    = new[] { "EMPATHY", "TECHNOLOGY", "TROLL", "KITSCH" },
                ["ja"]    = new[] { "共感", "技術", "鍵政", "キッチュ" },
                ["ko"]    = new[] { "공감", "테크", "트롤", "키치" },
                ["ru"]    = new[] { "ЭМПАТИЯ", "ТЕХНО", "ПОЛИТ", "КИЧ" },
                ["de"]    = new[] { "EMPATHIE", "TECH", "TROLL", "KITSCH" },
                ["fr"]    = new[] { "EMPATHIE", "TECH", "TROLL", "KITSCH" },
                ["es-US"] = new[] { "EMPATÍA", "TECH", "TROLL", "KITSCH" },
                ["pt-BR"] = new[] { "EMPATIA", "TECH", "TROLL", "KITSCH" },
                ["bg"]    = new[] { "ЕМПАТИЯ", "ТЕХНОЛОГИЯ", "ПОЛИТИКА", "КИЧ" },
            };

        // All known localized UI persona labels across all 11 FairyGUI XML & I2 tables per slot
        // Includes uppercase gray sub-labels (n32_sy51) such as the original typo "KTISCH" (9 langs), "КТИШ"/"ТЕХ"/"ТРОЛЛЬ" (ru), and "TECNOLOGIA" (pt-BR).
        private static readonly string[][] AllKnownUiAliasesPerSlot =
        {
            new[] { "共情", "共感", "Empathy", "Empathie", "Empatía", "Empatia", "공감", "Эмпатия", "эмпатии", "Емпатия", "емпатия", "Съпричастност" },
            new[] { "技术", "技術", "Tech", "Technique", "Técnica", "Technik", "Tecnología", "Tecnologia", "テック", "테크", "기술", "Техно", "техно", "Тех", "Техника", "Технология", "технология" },
            new[] { "键政", "鍵政", "Troll", "Trolling the internet", "トロール", "ネット政治", "트롤", "키정(Keyboard Politics)", "키정", "Полит", "полит", "Политика", "политика", "Тролль", "Сетевая политика", "Tastaturpolitik", "Politique clavier", "Política", "Politicagem", "Политически коментар онлайн" },
            new[] { "媚俗", "媚俗(Kitsch)", "Kitsch", "Ktisch", "キッチュ", "키치", "Кич", "кич", "кича", "Китч", "Ктиш" },
        };

        // Skill-check banner templates across all 11 languages (bc571c51qfms1n)
        private static readonly string[] SkillCheckBannerPrefixes =
        {
            "Проверка на ",
            "Проверка ",
            "Jet d'",
            "Jet de ",
            "Teste de ",
            "Verificación de ",
        };

        private static readonly string[] SkillCheckBannerSuffixes =
        {
            " Check",
            "-Probe",
            " 판정",
            "判定",
            "检定",
            "檢定",
        };

        // Option D taglines across all 11 supported languages:
        // zh-CN: 倾听共鸣，柔和控场 / 理性分析，严谨核查 / 犀利吐槽，直击痛点 / 轻松娱乐，氛围拉满
        private static readonly Dictionary<string, string[]> OptionDTaglinesByLang =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-CN"] = new[]
                {
                    "倾听共鸣，柔和控场",
                    "理性分析，严谨核查",
                    "犀利吐槽，直击痛点",
                    "轻松娱乐，氛围拉满",
                },
                ["zh-TW"] = new[]
                {
                    "傾聽共鳴，柔和控場",
                    "理性分析，嚴謹核查",
                    "犀利吐槽，直擊痛點",
                    "輕鬆娛樂，氛圍拉滿",
                },
                ["en"] = new[]
                {
                    "Deep Listening, Gentle Control",
                    "Rational Analysis, Rigorous Fact-Check",
                    "Sharp Roasts, Right to the Point",
                    "Lighthearted Fun, Maximum Vibes",
                },
                ["ja"] = new[]
                {
                    "傾聴と共鳴、穏やかな場回し",
                    "理性的な分析、厳密な検証",
                    "鋭いツッコミ、核心を突く",
                    "気楽なエンタメ、盛り上げ全開",
                },
                ["ko"] = new[]
                {
                    "경청과 공감, 부드러운 진행",
                    "이성적 분석, 철저한 검증",
                    "날카로운 일침, 정곡 찌르기",
                    "가벼운 재미, 분위기 최고조",
                },
                ["ru"] = new[]
                {
                    "Чуткий отклик, мягкий контроль",
                    "Рациональный анализ, строгая проверка",
                    "Острая ирония, точно в цель",
                    "Лёгкое веселье, максимум драйва",
                },
                ["de"] = new[]
                {
                    "Einfühlsam zuhören, sanft moderieren",
                    "Rationale Analyse, strenge Prüfung",
                    "Scharfe Kritik, direkt ins Schwarze",
                    "Lockere Unterhaltung, volle Stimmung",
                },
                ["fr"] = new[]
                {
                    "Écoute empathique, maîtrise douce",
                    "Analyse rationnelle, vérification stricte",
                    "Répliques incisives, droit au but",
                    "Divertissement léger, ambiance au max",
                },
                ["es-US"] = new[]
                {
                    "Escucha empática, control suave",
                    "Análisis racional, verificación rigurosa",
                    "Crítica mordaz, directo al punto",
                    "Diversión ligera, ambiente al máximo",
                },
                ["pt-BR"] = new[]
                {
                    "Escuta empática, controle suave",
                    "Análise racional, verificação rigorosa",
                    "Crítica afiada, direto ao ponto",
                    "Diversão leve, astral lá em cima",
                },
                ["bg"] = new[]
                {
                    "Съпричастно слушане, мек контрол",
                    "Рационален анализ, строга проверка",
                    "Остър коментар, точно в целта",
                    "Леко забавление, максимално настроение",
                },
            };

        // Original Day1 persona-card taglines across all 11 FairyGUI language XMLs (bc571c51sy512p-n34_sy51-texts_0..3)
        private static readonly string[][] OriginalTaglinesPerSlot =
        {
            new[] { "Cyber Saint, Online Emotional Manipulation", "Cyber-Heilige, online rührend", "Madona cibernética, apelo emocional online", "Sainte-Marie cybernétique, pathos en direct", "Santa cibernética, incitando emociones en línea", "Кибер света майка, онлайн разчувства", "Киберсвятая，манипулирующая эмоциями в сети", "サイバー聖母、オンラインで扇情", "賽博聖母，在線煽情", "赛博圣母，在线煽情", "사이버 성모，온라인 감정 선동" },
            new[] { "Code spaghetti, pourvu que ça tourne", "Esculpir la montaña de mierda, con que funcione vale", "Esculpir uma montanha de bosta, o importante é rodar", "Program Spaghetti, Just Make It Run", "Scheißberg schnitzen, Hauptsache es läuft", "Скульптура на дерьме，лишь бы работало", "Украсяване на лайна, стига да работи", "クソ山彫刻、動けばそれでよし", "屎山雕花，能跑就行", "똥산 조각，돌아가기만 하면 됨" },
            new[] { "Internet Trolls, Full Force Attack", "Internet-Trolls, alle ausrücken", "Troll de Internet, ataque total", "Trolls da internet, ataque total", "Trolls du web, attaque générale", "Интернет-тролли，все атакуют", "Мрежов трол, пълна атака", "ネット荒らし、全軍出撃", "網絡巨魔，全軍出擊", "网络巨魔，全军出击", "인터넷 트롤，전군 출격" },
            new[] { "Less Talk, More Money", "Menos palabrería, más oro", "Moins de blabla, plus de fric", "Pare de besteira, solte o dinheiro", "Weniger Gerede, mehr Goldmünzen ausgeben", "Меньше слов，больше денег", "По-малко приказки, повече монети", "少說廢話，多爆金幣", "少说废话，多爆金币", "無駄口はやめて、もっと金を吐き出せ", "쓸데없는 말 줄이고，돈 더 털어" },
        };

        private static readonly Dictionary<string, string> SettingsTitleByLang =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-CN"] = "人格名称",
                ["zh-TW"] = "人格名稱",
                ["en"]    = "Persona Names",
                ["ja"]    = "人格名",
                ["ko"]    = "인격 이름",
                ["ru"]    = "Имена модулей",
                ["de"]    = "Persona-Namen",
                ["fr"]    = "Noms de persona",
                ["es-US"] = "Nombres de persona",
                ["pt-BR"] = "Nomes de persona",
                ["bg"]    = "Имена на модули",
            };

        private static readonly Dictionary<string, string> SettingsResetByLang =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-CN"] = "重置",
                ["zh-TW"] = "重置",
                ["en"]    = "Reset",
                ["ja"]    = "リセット",
                ["ko"]    = "초기화",
                ["ru"]    = "Сброс",
                ["de"]    = "Reset",
                ["fr"]    = "Réinit.",
                ["es-US"] = "Reiniciar",
                ["pt-BR"] = "Redefinir",
                ["bg"]    = "Нулиране",
            };

        // Exact I2 keys whose entire translation represents a single persona name across all 11 languages
        private static readonly Dictionary<string, int> ExactPersonaNameI2Keys =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Empathy_name"]             = 0,
                ["Protocol_Empathy_20_Name"] = 0,
                ["Song_Empathy_To_Hate_Name"] = 0,

                ["Tech_name"]                = 1,
                ["Protocol_Tech_20_Name"]    = 1,
                ["Song_Tech_To_Control_Name"] = 1,

                ["Troll_name"]               = 2,
                ["Protocol_Troll_20_Name"]   = 2,
                ["Song_Troll_In_Body_Name"]  = 2,

                ["Kitsch_name"]              = 3,
                ["Protocol_Kitsch_20_Name"]  = 3,
                ["Song_Kitsch_On_Sublime_Name"] = 3,
            };

        // Initial protocol I2 keys ("共情" in zh, "Initial Empathy Protocol" in en, etc.)
        private static readonly Dictionary<string, int> InitialProtocolNameI2Keys =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Protocol_Initial_Empathy_Name"] = 0,
                ["Protocol_Initial_Tech_Name"]    = 1,
                ["Protocol_Initial_Troll_Name"]   = 2,
                ["Protocol_Initial_Kitsch_Name"]  = 3,
            };

        // Allowlisted I2 keys that explicitly refer to the 4 Persona Modules/Attributes in zh-CN / zh-TW.
        // Workstation tooltips (InteractItem_*, Deco_*), News_*, LLM_*, etc. are strictly excluded.
        private static readonly HashSet<string> AllowlistedChinesePersonaDescI2Keys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Empathy_desc",
                "Tech_desc",
                "Troll_desc",
                "Kitsch_desc",
                "DisableEmpathy_Desc",
                "DisableTech_Desc",
                "DisableTroll_Desc",
                "DisableKitsch_Desc",
                "Goods_Protocol_Chameleon_effect",
                "Goods_Protocol_CodeBase_effect",
                "Goods_Protocol_DirtyTaslk_effect",
                "Goods_Protocol_FaceCapture_effect",
                "Goods_Protocol_PoliticBase_effect",
                "Goods_Protocol_PoliticBase_name",
                "Protocol_Minor_PoliticBase_Name",
                "Memory_Tech_Star_Desc",
                "Protocol_LoveRobot_Comment_Empathy",
                "Topic_Data_desc",
                "Topic_Data_2_desc",
                "DDOS_StaticEcho_Desc",
                "SkillCheck_Fail",
                "SkillCheck_Success",
            };

        // Ordinary Chinese compound suffixes/prefixes where "技术"/"技術" means "technology/technical/technician", NOT the Tech persona module
        private static readonly string[] ExcludedTechSuffixes =
        {
            "人员", "人員", "员", "員", "宅", "上", "性", "力", "部", "债", "債",
            "问题", "問題", "支持", "含量", "故障", "指标", "指標", "磋商",
            "顾问", "顧問", "革命", "狂人", "升级", "升級", "迭代", "优化", "優化",
            "乐观", "樂觀", "奇迹", "奇蹟", "官僚", "进步", "進步", "门槛", "門檻",
            "限制", "引进", "引進", "人才", "资产", "資產", "复合", "複合",
            "巨头", "巨頭", "价值", "價值", "手段", "漏洞", "笑话", "笑話",
            "黑色", "文档", "文檔", "投放", "方面", "框架", "大佬", "实力", "實力",
            "大牛", "美术", "美術", "总监", "總監", "点满", "點滿", "导向", "導向",
            "学习", "學習", "分析", "资本", "資本", "工种", "工種", "变量", "變量",
            "发展", "發展", "爆发", "爆發", "锁死", "鎖死",
        };

        private static readonly string[] ExcludedTechPrefixes =
        {
            "信息", "科学", "科學", "协议", "協議", "控制", "实体化", "實體化",
            "捕捉", "解构", "解構", "回溯", "远程", "遠程", "电焊", "電焊",
            "能源", "高", "低", "新", "旧", "舊", "搞", "懂", "没", "沒",
            "会啥", "會啥", "受膏者的", "现行的", "現行的", "所谓的", "所謂的",
            "年前的", "最潮的", "什么", "什麼",
        };

        private static readonly string[] ExplicitPersonaModuleSuffixes =
        {
            "模块", "模塊", "属性", "屬性", "检定", "檢定", "协议", "協議", "碎片",
        };

        private static readonly object Sync = new object();
        private static string _configPath;
        private static PersonaNameConfig _config = new PersonaNameConfig();
        private static readonly string[] _customNamesByIndex = { "", "", "", "" };
        private static readonly string[] _customTaglinesByIndex = { "", "", "", "" };
        private static readonly Dictionary<string, string> _byTech = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static bool _hasAnyCustomName;

        public static event Action Changed;

        public static string ConfigPath => _configPath;

        public static void Initialize(string dataDirectory)
        {
            lock (Sync)
            {
                if (!string.IsNullOrEmpty(dataDirectory))
                {
                    Directory.CreateDirectory(dataDirectory);
                    _configPath = Path.Combine(dataDirectory, "persona_names.json");
                }
                LoadInternal();
            }
        }

        public static void Reload()
        {
            lock (Sync)
            {
                LoadInternal();
            }
            Changed?.Invoke();
        }

        public static string GetCurrentLanguageCode()
        {
            try
            {
                if (LanguageManager.Instance != null)
                {
                    string lm = LanguageManager.Instance.GetCurrentLanguage();
                    if (!string.IsNullOrWhiteSpace(lm))
                    {
                        return NormalizeLanguageCode(lm);
                    }
                }
            }
            catch
            {
                // Ignore before LanguageManager initializes.
            }

            try
            {
                string pref = PlayerPrefs.GetString("GameLanguage", string.Empty);
                if (!string.IsNullOrWhiteSpace(pref))
                {
                    return NormalizeLanguageCode(pref);
                }
            }
            catch
            {
                // Ignore if called off main thread.
            }

            try
            {
                string i2 = LocalizationManager.CurrentLanguageCode;
                if (!string.IsNullOrWhiteSpace(i2))
                {
                    return NormalizeLanguageCode(i2);
                }
            }
            catch
            {
                // Ignore before I2 initializes.
            }

            return "zh-CN";
        }

        public static bool IsChineseLanguage(string langCode = null)
        {
            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            return string.Equals(norm, "zh-CN", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(norm, "zh-TW", StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeLanguageCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "zh-CN";
            string s = raw.Trim().ToLowerInvariant().Replace('_', '-');
            switch (s)
            {
                case "zh":
                case "zh-cn":
                case "zhcn":
                case "chinese":
                case "chinese (simplified)":
                    return "zh-CN";
                case "zh-tw":
                case "zhtw":
                case "zh-hant":
                case "chinese (traditional)":
                    return "zh-TW";
                case "en":
                case "en-us":
                case "english":
                    return "en";
                case "ja":
                case "ja-jp":
                case "japanese":
                    return "ja";
                case "ko":
                case "ko-kr":
                case "korean":
                    return "ko";
                case "ru":
                case "ru-ru":
                case "russian":
                    return "ru";
                case "de":
                case "de-de":
                case "german":
                    return "de";
                case "fr":
                case "fr-fr":
                case "french":
                    return "fr";
                case "es":
                case "es-us":
                case "esus":
                case "spanish":
                    return "es-US";
                case "pt":
                case "pt-br":
                case "ptbr":
                case "portuguese":
                    return "pt-BR";
                case "bg":
                case "bg-bg":
                case "bulgarian":
                    return "bg";
                default:
                    return "en";
            }
        }

        public static string GetSettingsRowTitle(string langCode = null)
        {
            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            return SettingsTitleByLang.TryGetValue(norm, out var title) ? title : "Persona Names";
        }

        public static string GetSettingsResetLabel(string langCode = null)
        {
            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            return SettingsResetByLang.TryGetValue(norm, out var label) ? label : "Reset";
        }

        public static string GetDefaultPersonaName(int slotIndex, string langCode = null)
        {
            if (slotIndex < 0 || slotIndex >= Slots.Length) return string.Empty;
            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            if (DefaultNamesByLang.TryGetValue(norm, out var arr) && slotIndex < arr.Length)
            {
                return arr[slotIndex];
            }
            return DefaultNamesByLang["en"][slotIndex];
        }

        public static string GetDefaultPersonaName(string techName, string langCode = null)
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                if (string.Equals(Slots[i].TechName, techName, StringComparison.OrdinalIgnoreCase))
                {
                    return GetDefaultPersonaName(i, langCode);
                }
            }
            return techName ?? string.Empty;
        }

        public static string GetMindMapInitialPersonaTag(int slotIndex, string langCode = null)
        {
            if (slotIndex < 0 || slotIndex >= Slots.Length) return string.Empty;
            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            if (MindMapInitialPersonaTagsByLang.TryGetValue(norm, out var arr) && slotIndex < arr.Length)
            {
                return arr[slotIndex];
            }
            return MindMapInitialPersonaTagsByLang["en"][slotIndex];
        }

        public static string GetCustomNameByIndex(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 4) return string.Empty;
            lock (Sync)
            {
                return _customNamesByIndex[slotIndex];
            }
        }

        public static string GetCustomName(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return string.Empty;
            lock (Sync)
            {
                return _byTech.TryGetValue(techName, out var val) ? val : string.Empty;
            }
        }

        public static bool TryGetByTechName(string techName, out string customName)
        {
            customName = null;
            if (string.IsNullOrEmpty(techName)) return false;
            lock (Sync)
            {
                if (_byTech.TryGetValue(techName, out var val) && !string.IsNullOrEmpty(val))
                {
                    customName = val;
                    return true;
                }
            }
            return false;
        }

        public static string GetEffectiveTagline(int slotIndex, string langCode = null)
        {
            if (slotIndex < 0 || slotIndex >= 4) return string.Empty;

            lock (Sync)
            {
                string custom = _customTaglinesByIndex[slotIndex];
                if (!string.IsNullOrEmpty(custom))
                {
                    return custom;
                }
            }

            string norm = NormalizeLanguageCode(langCode ?? GetCurrentLanguageCode());
            if (OptionDTaglinesByLang.TryGetValue(norm, out var arr) && slotIndex < arr.Length)
            {
                return arr[slotIndex];
            }
            return OptionDTaglinesByLang["en"][slotIndex];
        }

        /// <summary>Returns slot index if text is exactly one of the original Day1 taglines (any language), else -1.</summary>
        public static int MatchOriginalTagline(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            string t = text.Trim();
            for (int s = 0; s < OriginalTaglinesPerSlot.Length; s++)
            {
                var arr = OriginalTaglinesPerSlot[s];
                for (int i = 0; i < arr.Length; i++)
                {
                    if (string.Equals(t, arr[i], StringComparison.Ordinal)) return s;
                }
            }
            return -1;
        }

        public static string[] GetKnownUiAliases(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= AllKnownUiAliasesPerSlot.Length) return Array.Empty<string>();
            return AllKnownUiAliasesPerSlot[slotIndex];
        }

        public static void SetCustomName(string techName, string value, bool persistToDisk = true)
        {
            var cleaned = (value ?? string.Empty).Trim();
            if (cleaned.Length > 16) cleaned = cleaned.Substring(0, 16);

            bool modified = false;
            lock (Sync)
            {
                switch (techName)
                {
                    case "Empathy":
                        if (_config.Empathy != cleaned) { _config.Empathy = cleaned; modified = true; }
                        break;
                    case "Tech":
                        if (_config.Tech != cleaned) { _config.Tech = cleaned; modified = true; }
                        break;
                    case "Troll":
                        if (_config.Troll != cleaned) { _config.Troll = cleaned; modified = true; }
                        break;
                    case "Kitsch":
                        if (_config.Kitsch != cleaned) { _config.Kitsch = cleaned; modified = true; }
                        break;
                }

                if (modified)
                {
                    RebuildCacheLocked();
                }

                if (persistToDisk)
                {
                    SaveInternalLocked();
                }
            }

            if (modified)
            {
                Changed?.Invoke();
            }
        }

        public static void ResetAll()
        {
            lock (Sync)
            {
                _config = new PersonaNameConfig();
                RebuildCacheLocked();
                SaveInternalLocked();
            }
            Changed?.Invoke();
        }

        public static bool HasAnyCustomName()
        {
            return _hasAnyCustomName;
        }

        /// <summary>
        /// Transforms an I2 Localization lookup without corrupting workstation (InteractItem_*/Deco_*),
        /// news, or ordinary non-persona entries.
        /// </summary>
        public static bool TryTransformI2Translation(string term, string currentResult, out string transformed)
        {
            transformed = currentResult;
            if (string.IsNullOrEmpty(term) || string.IsNullOrEmpty(currentResult) || !_hasAnyCustomName)
            {
                return false;
            }

            // 1. Exact persona name keys (all 11 languages)
            if (ExactPersonaNameI2Keys.TryGetValue(term, out int slotIndex))
            {
                string custom = GetCustomNameByIndex(slotIndex);
                if (!string.IsNullOrEmpty(custom))
                {
                    transformed = custom;
                    return true;
                }
                return false;
            }

            // 2. Initial protocol keys ("共情" in Chinese, "Initial Empathy Protocol" in English, etc.)
            if (InitialProtocolNameI2Keys.TryGetValue(term, out int initSlot))
            {
                string custom = GetCustomNameByIndex(initSlot);
                if (string.IsNullOrEmpty(custom)) return false;

                transformed = ReplaceKnownUiAliasForSlot(currentResult, initSlot, custom, fallbackToFullReplace: IsChineseLanguage());
                return !string.Equals(transformed, currentResult, StringComparison.Ordinal);
            }

            // 3. Allowlisted persona-module descriptions (zh-CN / zh-TW only)
            if (AllowlistedChinesePersonaDescI2Keys.Contains(term) && IsChineseLanguage())
            {
                transformed = ReplaceChinesePersonaMarkupText(currentResult);
                return !string.Equals(transformed, currentResult, StringComparison.Ordinal);
            }

            return false;
        }

        public static string ReplaceKnownUiAliasForSlot(string source, int slotIndex, string customName, bool fallbackToFullReplace = false)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(customName)) return source;

            var aliases = GetKnownUiAliases(slotIndex);
            string bestAlias = null;
            for (int i = 0; i < aliases.Length; i++)
            {
                string alias = aliases[i];
                if (source.IndexOf(alias, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (bestAlias == null || alias.Length > bestAlias.Length)
                    {
                        bestAlias = alias;
                    }
                }
            }

            if (bestAlias != null)
            {
                return ReplaceIgnoreCase(source, bestAlias, customName);
            }

            return fallbackToFullReplace ? customName : source;
        }

        /// <summary>
        /// Replaces UI label text across all 11 languages for MindMap headers ("Empathy // EMPATHY")
        /// and exact standalone persona tab/filter titles without touching unrelated prose.
        /// </summary>
        public static bool ContainsAnyUiPersonaLabel(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();

            int slashIdx = trimmed.IndexOf(" // ", StringComparison.Ordinal);
            string head = slashIdx > 0 ? trimmed.Substring(0, slashIdx).Trim() : trimmed;

            if (MatchExactAliasSlot(head) >= 0)
            {
                return true;
            }

            if (TrySplitSkillCheckBanner(trimmed, out _, out _, out _))
            {
                return true;
            }

            if (IsChineseLanguage())
            {
                for (int s = 0; s < Slots.Length; s++)
                {
                    if (ContainsChineseNameWithExplicitSuffix(trimmed, Slots[s].DefaultZhName) ||
                        ContainsChineseNameWithExplicitSuffix(trimmed, Slots[s].DefaultZhTwName))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static string ReplaceUiPersonaLabel(string template)
        {
            if (string.IsNullOrEmpty(template)) return template;

            int slashIdx = template.IndexOf(" // ", StringComparison.Ordinal);
            if (slashIdx > 0)
            {
                string prefix = template.Substring(0, slashIdx).Trim();
                int slot = MatchExactAliasSlot(prefix);
                if (slot >= 0)
                {
                    string custom = _hasAnyCustomName ? GetCustomNameByIndex(slot) : string.Empty;
                    string left = !string.IsNullOrEmpty(custom) ? custom : GetDefaultPersonaName(slot);
                    string right = GetMindMapInitialPersonaTag(slot);
                    return left + " // " + right;
                }
            }

            if (!_hasAnyCustomName) return template;

            string trimmed = template.Trim();
            int exactSlot = MatchExactAliasSlot(trimmed);
            if (exactSlot >= 0)
            {
                string custom = GetCustomNameByIndex(exactSlot);
                return string.IsNullOrEmpty(custom) ? template : custom;
            }

            if (TrySplitSkillCheckBanner(trimmed, out string bannerPrefix, out int bannerSlot, out string bannerSuffix))
            {
                string custom = GetCustomNameByIndex(bannerSlot);
                return string.IsNullOrEmpty(custom) ? template : (bannerPrefix + custom + bannerSuffix);
            }

            if (IsChineseLanguage())
            {
                string result = template;
                for (int s = 0; s < Slots.Length; s++)
                {
                    string custom = GetCustomNameByIndex(s);
                    if (string.IsNullOrEmpty(custom)) continue;
                    result = ReplaceChineseNameWithExplicitSuffix(result, Slots[s].DefaultZhName, custom);
                    if (Slots[s].DefaultZhTwName != Slots[s].DefaultZhName)
                    {
                        result = ReplaceChineseNameWithExplicitSuffix(result, Slots[s].DefaultZhTwName, custom);
                    }
                }
                return result;
            }

            return template;
        }

        private static int MatchExactAliasSlot(string token)
        {
            if (string.IsNullOrEmpty(token)) return -1;
            for (int s = 0; s < AllKnownUiAliasesPerSlot.Length; s++)
            {
                var aliases = AllKnownUiAliasesPerSlot[s];
                for (int i = 0; i < aliases.Length; i++)
                {
                    if (string.Equals(token, aliases[i], StringComparison.OrdinalIgnoreCase))
                    {
                        return s;
                    }
                }
            }
            return -1;
        }

        private static bool TrySplitSkillCheckBanner(string trimmed, out string prefix, out int slotIndex, out string suffix)
        {
            prefix = string.Empty;
            suffix = string.Empty;
            slotIndex = -1;
            if (string.IsNullOrEmpty(trimmed)) return false;

            for (int i = 0; i < SkillCheckBannerPrefixes.Length; i++)
            {
                string p = SkillCheckBannerPrefixes[i];
                if (trimmed.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    string rest = trimmed.Substring(p.Length).Trim();
                    int slot = MatchExactAliasSlot(rest);
                    if (slot >= 0)
                    {
                        prefix = trimmed.Substring(0, p.Length);
                        slotIndex = slot;
                        suffix = string.Empty;
                        return true;
                    }
                }
            }

            for (int i = 0; i < SkillCheckBannerSuffixes.Length; i++)
            {
                string s = SkillCheckBannerSuffixes[i];
                if (trimmed.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                {
                    string head = trimmed.Substring(0, trimmed.Length - s.Length).Trim();
                    int slot = MatchExactAliasSlot(head);
                    if (slot >= 0)
                    {
                        prefix = string.Empty;
                        slotIndex = slot;
                        suffix = trimmed.Substring(trimmed.Length - s.Length);
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool ContainsChineseNameWithExplicitSuffix(string text, string name)
        {
            int from = 0;
            while (true)
            {
                int idx = text.IndexOf(name, from, StringComparison.Ordinal);
                if (idx < 0) return false;
                int after = idx + name.Length;
                for (int i = 0; i < ExplicitPersonaModuleSuffixes.Length; i++)
                {
                    if (StartsWithAt(text, after, ExplicitPersonaModuleSuffixes[i])) return true;
                }
                from = after;
            }
        }

        // Static UI prose (e.g. "技术检定") only: replace name only when followed by 模块/属性/检定/协议/碎片.
        private static string ReplaceChineseNameWithExplicitSuffix(string text, string name, string replacement)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(name, StringComparison.Ordinal) < 0) return text;
            var sb = new StringBuilder(text.Length + 8);
            int from = 0;
            while (from < text.Length)
            {
                int idx = text.IndexOf(name, from, StringComparison.Ordinal);
                if (idx < 0) break;
                int after = idx + name.Length;
                bool hit = false;
                for (int i = 0; i < ExplicitPersonaModuleSuffixes.Length; i++)
                {
                    if (StartsWithAt(text, after, ExplicitPersonaModuleSuffixes[i])) { hit = true; break; }
                }
                sb.Append(text, from, idx - from);
                sb.Append(hit ? replacement : name);
                from = after;
            }
            if (from < text.Length) sb.Append(text, from, text.Length - from);
            return sb.ToString();
        }

        // Module-activation aliases per slot for non-Chinese dialogue/option lines that explicitly contain a localized "module" keyword
        // (e.g., Day1/Day2 Tutorial_ModuleOnline "Empathy module online" / "Kitsch Module Online", Nerd_1_Attack_Round "Bring the X module back online")
        private static readonly string[] LocalizedModuleKeywords =
        {
            "module", "modul", "módulo", "modulo", "モジュール", "모듈", "модул", "模块", "模塊"
        };

        private static readonly string[][] ModuleActivationAliasesPerSlot =
        {
            new[] { "емпатичния", "емпатия", "Empathy", "Empathie", "Empatía", "Empatia", "エンパシー", "共感", "공감", "Эмпатии", "Эмпатия", "эмпатии", "эмпатия" },
            new[] { "технически", "Технология", "Technologie", "Tecnología", "Tecnologia", "Tech", "テック", "技術", "기술", "테크", "техно", "Техно" },
            new[] { "Key Opinion Leader (Troll)", "политически коментари", "Trolling", "Troll", "トロール", "트롤", "Полит", "полит", "Политика", "политика" },
            new[] { "масова култура", "популизъм", "Kitsch", "キッチュ", "키치", "Кича", "Кич", "кича", "кич" },
        };

        /// <summary>
        /// Dialogue plain-text replacement: full Chinese replacement (with compound-word protection for "技术"/"技術"),
        /// plus safe module-activation replacement across all 11 languages when a localized "module" keyword is present.
        /// </summary>
        public static string ReplaceDialoguePlainText(string input)
        {
            if (string.IsNullOrEmpty(input) || !_hasAnyCustomName)
            {
                return input;
            }
            if (IsChineseLanguage())
            {
                return ReplaceChinesePersonaPlainSegment(input);
            }
            return ReplaceLocalizedModuleReference(input);
        }

        /// <summary>
        /// Dialogue markup-text replacement: preserves &lt;...&gt;, {...}, and [...] tags.
        /// </summary>
        public static string ReplaceDialogueMarkupText(string input)
        {
            if (string.IsNullOrEmpty(input) || !_hasAnyCustomName)
            {
                return input;
            }
            if (IsChineseLanguage())
            {
                return ReplaceChinesePersonaMarkupText(input);
            }
            return ReplaceLocalizedModuleReference(input);
        }

        public static string ReplaceLocalizedModuleReference(string input)
        {
            if (string.IsNullOrEmpty(input) || !_hasAnyCustomName) return input;
            if (!ContainsLocalizedModuleKeyword(input)) return input;

            string result = input;
            for (int slot = 0; slot < ModuleActivationAliasesPerSlot.Length; slot++)
            {
                string custom = GetCustomNameByIndex(slot);
                if (string.IsNullOrEmpty(custom)) continue;

                var aliases = ModuleActivationAliasesPerSlot[slot];
                for (int i = 0; i < aliases.Length; i++)
                {
                    string alias = aliases[i];
                    int idx = FindModuleAliasMatch(result, alias);
                    if (idx >= 0)
                    {
                        result = result.Substring(0, idx) + custom + result.Substring(idx + alias.Length);
                        break;
                    }
                }
            }
            return result;
        }

        private static bool ContainsLocalizedModuleKeyword(string text)
        {
            for (int i = 0; i < LocalizedModuleKeywords.Length; i++)
            {
                if (text.IndexOf(LocalizedModuleKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static int FindModuleAliasMatch(string text, string alias)
        {
            int from = 0;
            bool asciiAlias = IsAsciiLetter(alias[0]) && IsAsciiLetter(alias[alias.Length - 1]);
            while (from < text.Length)
            {
                int idx = text.IndexOf(alias, from, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return -1;

                bool leftOk = idx == 0 || !IsWordChar(text[idx - 1]);
                int after = idx + alias.Length;
                bool rightOk = after >= text.Length || !IsWordChar(text[after]) ||
                    (!asciiAlias) ||
                    (after + 5 <= text.Length && string.Compare(text, after, "modul", 0, 5, StringComparison.OrdinalIgnoreCase) == 0);

                if (leftOk && rightOk)
                {
                    return idx;
                }
                from = idx + 1;
            }
            return -1;
        }

        private static bool IsAsciiLetter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

        private static string ReplaceChinesePersonaPlainSegment(string segment)
        {
            if (string.IsNullOrEmpty(segment)) return segment;

            string empathyCustom, techCustom, trollCustom, kitschCustom;
            lock (Sync)
            {
                empathyCustom = _customNamesByIndex[0];
                techCustom    = _customNamesByIndex[1];
                trollCustom   = _customNamesByIndex[2];
                kitschCustom  = _customNamesByIndex[3];
            }

            string result = segment;

            if (!string.IsNullOrEmpty(empathyCustom) && !string.Equals(empathyCustom, "共情", StringComparison.Ordinal))
            {
                if (result.IndexOf("共情", StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace("共情", empathyCustom);
                }
            }

            if (!string.IsNullOrEmpty(trollCustom))
            {
                if (!string.Equals(trollCustom, "键政", StringComparison.Ordinal) && result.IndexOf("键政", StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace("键政", trollCustom);
                }
                if (!string.Equals(trollCustom, "鍵政", StringComparison.Ordinal) && result.IndexOf("鍵政", StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace("鍵政", trollCustom);
                }
            }

            if (!string.IsNullOrEmpty(kitschCustom) && !string.Equals(kitschCustom, "媚俗", StringComparison.Ordinal))
            {
                if (result.IndexOf("媚俗", StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace("媚俗", kitschCustom);
                }
            }

            if (!string.IsNullOrEmpty(techCustom))
            {
                if (!string.Equals(techCustom, "技术", StringComparison.Ordinal) && result.IndexOf("技术", StringComparison.Ordinal) >= 0)
                {
                    result = ReplaceTechWithCompoundGuard(result, "技术", techCustom);
                }
                if (!string.Equals(techCustom, "技術", StringComparison.Ordinal) && result.IndexOf("技術", StringComparison.Ordinal) >= 0)
                {
                    result = ReplaceTechWithCompoundGuard(result, "技術", techCustom);
                }
            }

            return result;
        }

        private static string ReplaceTechWithCompoundGuard(string text, string techWord, string replacement)
        {
            int searchFrom = 0;
            int wordLen = techWord.Length;
            StringBuilder sb = null;

            while (searchFrom < text.Length)
            {
                int idx = text.IndexOf(techWord, searchFrom, StringComparison.Ordinal);
                if (idx < 0)
                {
                    break;
                }

                if (IsOrdinaryTechCompound(text, idx, wordLen))
                {
                    if (sb != null)
                    {
                        sb.Append(text, searchFrom, idx + wordLen - searchFrom);
                    }
                    searchFrom = idx + wordLen;
                    continue;
                }

                if (sb == null)
                {
                    sb = new StringBuilder(text.Length + 16);
                    if (searchFrom > 0)
                    {
                        sb.Append(text, 0, searchFrom);
                    }
                }

                sb.Append(text, searchFrom, idx - searchFrom);
                sb.Append(replacement);
                searchFrom = idx + wordLen;
            }

            if (sb == null)
            {
                return text;
            }

            if (searchFrom < text.Length)
            {
                sb.Append(text, searchFrom, text.Length - searchFrom);
            }
            return sb.ToString();
        }

        private static bool IsOrdinaryTechCompound(string text, int idx, int wordLen)
        {
            int afterIdx = idx + wordLen;

            // Explicit persona suffixes ("技术模块", "技术属性", "技术检定", "技术协议", "技术碎片") always count as Persona
            for (int i = 0; i < ExplicitPersonaModuleSuffixes.Length; i++)
            {
                if (StartsWithAt(text, afterIdx, ExplicitPersonaModuleSuffixes[i]))
                {
                    return false;
                }
            }

            for (int i = 0; i < ExcludedTechSuffixes.Length; i++)
            {
                if (StartsWithAt(text, afterIdx, ExcludedTechSuffixes[i]))
                {
                    return true;
                }
            }

            for (int i = 0; i < ExcludedTechPrefixes.Length; i++)
            {
                if (EndsWithBefore(text, idx, ExcludedTechPrefixes[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool StartsWithAt(string text, int pos, string sub)
        {
            if (pos + sub.Length > text.Length) return false;
            return string.CompareOrdinal(text, pos, sub, 0, sub.Length) == 0;
        }

        private static bool EndsWithBefore(string text, int endPos, string sub)
        {
            int start = endPos - sub.Length;
            if (start < 0) return false;
            return string.CompareOrdinal(text, start, sub, 0, sub.Length) == 0;
        }

        private static string ReplaceChinesePersonaMarkupText(string input)
        {
            if (string.IsNullOrEmpty(input) || !_hasAnyCustomName) return input;

            if (input.IndexOf("共情", StringComparison.Ordinal) < 0 &&
                input.IndexOf("技术", StringComparison.Ordinal) < 0 &&
                input.IndexOf("技術", StringComparison.Ordinal) < 0 &&
                input.IndexOf("键政", StringComparison.Ordinal) < 0 &&
                input.IndexOf("鍵政", StringComparison.Ordinal) < 0 &&
                input.IndexOf("媚俗", StringComparison.Ordinal) < 0)
            {
                return input;
            }

            var sb = new StringBuilder(input.Length + 16);
            int idx = 0;
            int len = input.Length;
            while (idx < len)
            {
                char ch = input[idx];
                if (ch == '<' || ch == '{' || ch == '[')
                {
                    char close = ch == '<' ? '>' : (ch == '{' ? '}' : ']');
                    int end = input.IndexOf(close, idx + 1);
                    if (end > idx)
                    {
                        sb.Append(input, idx, end - idx + 1);
                        idx = end + 1;
                        continue;
                    }
                }

                int nextTag = FindNextTagStart(input, idx);
                string segment = nextTag < 0 ? input.Substring(idx) : input.Substring(idx, nextTag - idx);
                sb.Append(ReplaceChinesePersonaPlainSegment(segment));
                idx = nextTag < 0 ? len : nextTag;
            }
            return sb.ToString();
        }

        private static int FindNextTagStart(string text, int startIndex)
        {
            for (int i = startIndex; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' || c == '{' || c == '[')
                {
                    return i;
                }
            }
            return -1;
        }

        private static string ReplaceIgnoreCase(string source, string oldValue, string newValue)
        {
            int idx = source.IndexOf(oldValue, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return source;
            return source.Substring(0, idx) + newValue + source.Substring(idx + oldValue.Length);
        }

        private static void LoadInternal()
        {
            try
            {
                if (!string.IsNullOrEmpty(_configPath) && File.Exists(_configPath))
                {
                    var json = File.ReadAllText(_configPath, Encoding.UTF8);
                    _config = JsonConvert.DeserializeObject<PersonaNameConfig>(json) ?? new PersonaNameConfig();
                }
                else
                {
                    _config = new PersonaNameConfig();
                    SaveInternalLocked();
                }
            }
            catch
            {
                _config = new PersonaNameConfig();
            }

            RebuildCacheLocked();
        }

        private static void SaveInternalLocked()
        {
            if (string.IsNullOrEmpty(_configPath)) return;
            try
            {
                var json = JsonConvert.SerializeObject(_config, Formatting.Indented);
                File.WriteAllText(_configPath, json, new UTF8Encoding(false));
            }
            catch
            {
                // Ignore disk write failure to avoid crashing settings UI.
            }
        }

        private static void RebuildCacheLocked()
        {
            _byTech.Clear();

            _customNamesByIndex[0] = (_config.Empathy ?? string.Empty).Trim();
            _customNamesByIndex[1] = (_config.Tech ?? string.Empty).Trim();
            _customNamesByIndex[2] = (_config.Troll ?? string.Empty).Trim();
            _customNamesByIndex[3] = (_config.Kitsch ?? string.Empty).Trim();

            _customTaglinesByIndex[0] = (_config.TaglineEmpathy ?? string.Empty).Trim();
            _customTaglinesByIndex[1] = (_config.TaglineTech ?? string.Empty).Trim();
            _customTaglinesByIndex[2] = (_config.TaglineTroll ?? string.Empty).Trim();
            _customTaglinesByIndex[3] = (_config.TaglineKitsch ?? string.Empty).Trim();

            bool any = false;
            for (int i = 0; i < Slots.Length; i++)
            {
                string val = _customNamesByIndex[i];
                _byTech[Slots[i].TechName] = val;
                if (!string.IsNullOrEmpty(val))
                {
                    any = true;
                }
            }
            _hasAnyCustomName = any;
        }
    }
}
