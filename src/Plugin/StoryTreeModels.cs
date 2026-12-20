using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace L1nkO.PersonaRenamer
{
    public sealed class StoryGraphData
    {
        [JsonProperty("version")] public int Version { get; set; }
        [JsonProperty("totalNodes")] public int TotalNodes { get; set; }
        [JsonProperty("routes")] public List<StoryRouteInfo> Routes { get; set; } = new List<StoryRouteInfo>();
        [JsonProperty("layouts")] public Dictionary<string, StorySubGroupLayout> Layouts { get; set; } = new Dictionary<string, StorySubGroupLayout>(StringComparer.Ordinal);
        [JsonProperty("nodes")] public List<StoryNodeData> Nodes { get; set; } = new List<StoryNodeData>();
    }

    public sealed class StoryRouteInfo
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("tier")] public string Tier { get; set; }
        [JsonProperty("iconChar")] public string IconChar { get; set; }
        [JsonProperty("count")] public int Count { get; set; }
        [JsonProperty("subGroups")] public List<StorySubGroupInfo> SubGroups { get; set; } = new List<StorySubGroupInfo>();
    }

    public sealed class StorySubGroupInfo
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("count")] public int Count { get; set; }
        [JsonProperty("character")] public string Character { get; set; }
    }

    public sealed class StorySubGroupLayout
    {
        [JsonProperty("width")] public float Width { get; set; }
        [JsonProperty("height")] public float Height { get; set; }
        [JsonProperty("routedEdges")] public List<StoryRoutedEdge> RoutedEdges { get; set; } = new List<StoryRoutedEdge>();
    }

    public sealed class StoryRoutedEdge
    {
        [JsonProperty("from")] public string From { get; set; }
        [JsonProperty("to")] public string To { get; set; }
        [JsonProperty("kind")] public string Kind { get; set; }
        [JsonProperty("points")] public List<float[]> Points { get; set; } = new List<float[]>();
    }

    public sealed class StoryNodeData
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("yarnTitle")] public string YarnTitle { get; set; }
        [JsonProperty("route")] public string Route { get; set; }
        [JsonProperty("subGroup")] public string SubGroup { get; set; }
        [JsonProperty("character")] public string Character { get; set; }
        [JsonProperty("cg")] public string Cg { get; set; }
        [JsonProperty("day")] public int Day { get; set; }
        [JsonProperty("kind")] public string Kind { get; set; }
        [JsonProperty("when")] public string When { get; set; }
        [JsonProperty("file")] public string File { get; set; }
        [JsonProperty("cleanLabel")] public string CleanLabel { get; set; }
        [JsonProperty("previewLineId")] public string PreviewLineId { get; set; }
        [JsonProperty("previewSpeaker")] public string PreviewSpeaker { get; set; }
        [JsonProperty("previewFallback")] public string PreviewFallback { get; set; }
        [JsonProperty("variants")] public int Variants { get; set; }
        [JsonProperty("choices")] public List<StoryChoiceData> Choices { get; set; } = new List<StoryChoiceData>();
        [JsonProperty("edges")] public List<StoryEdgeData> Edges { get; set; } = new List<StoryEdgeData>();
        [JsonProperty("x")] public float X { get; set; }
        [JsonProperty("y")] public float Y { get; set; }
        [JsonProperty("w")] public float W { get; set; }
        [JsonProperty("h")] public float H { get; set; }
        [JsonProperty("isSideLeaf")] public bool IsSideLeaf { get; set; }
        [JsonProperty("parentId")] public string ParentId { get; set; }
        [JsonProperty("col")] public float Col { get; set; }
        [JsonProperty("row")] public int Row { get; set; }
    }

    public sealed class StoryChoiceData
    {
        [JsonProperty("lineId")] public string LineId { get; set; }
        [JsonProperty("fallback")] public string Fallback { get; set; }
        [JsonProperty("target")] public string Target { get; set; }
        [JsonProperty("check")] public string Check { get; set; }
    }

    public sealed class StoryEdgeData
    {
        [JsonProperty("to")] public string To { get; set; }
        [JsonProperty("kind")] public string Kind { get; set; }
        [JsonProperty("choiceIndex")] public int ChoiceIndex { get; set; }
    }

    internal static class StoryGraphStore
    {
        internal static StoryGraphData Graph { get; private set; }
        internal static Dictionary<string, StoryNodeData> ById { get; private set; } = new Dictionary<string, StoryNodeData>(StringComparer.Ordinal);
        internal static Dictionary<string, List<StoryNodeData>> ByYarnTitle { get; private set; } = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);
        internal static Dictionary<string, List<StoryNodeData>> ByRoute { get; private set; } = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);
        internal static Dictionary<string, List<StoryNodeData>> ByRouteSubGroup { get; private set; } = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);
        internal static bool IsLoaded => Graph != null && Graph.Nodes != null && Graph.Nodes.Count > 0;

        internal static bool Load(string assemblyLocation, Action<string> log)
        {
            try
            {
                string jsonPath = ResolveGraphJsonPath(assemblyLocation);
                if (string.IsNullOrEmpty(jsonPath) || !File.Exists(jsonPath))
                {
                    log?.Invoke("[StoryTree] 未找到 story_graph.json: " + (jsonPath ?? "(null)"));
                    return false;
                }

                string raw = File.ReadAllText(jsonPath, System.Text.Encoding.UTF8);
                var data = JsonConvert.DeserializeObject<StoryGraphData>(raw);
                if (data == null || data.Nodes == null)
                {
                    log?.Invoke("[StoryTree] story_graph.json 反序列化为空。");
                    return false;
                }

                IndexGraph(data);
                log?.Invoke($"[StoryTree] 已加载剧情图谱 v{data.Version}: {data.Nodes.Count} 节点, {data.Routes.Count} 人物分线 ({jsonPath})");
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[StoryTree] 加载剧情图谱失败: " + ex.Message);
                return false;
            }
        }

        internal static void IndexGraph(StoryGraphData data)
        {
            Graph = data;
            ById = new Dictionary<string, StoryNodeData>(StringComparer.Ordinal);
            ByYarnTitle = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);
            ByRoute = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);
            ByRouteSubGroup = new Dictionary<string, List<StoryNodeData>>(StringComparer.Ordinal);

            if (data?.Nodes == null) return;

            foreach (var n in data.Nodes)
            {
                if (n == null || string.IsNullOrEmpty(n.Id)) continue;
                ById[n.Id] = n;

                if (!string.IsNullOrEmpty(n.YarnTitle))
                {
                    if (!ByYarnTitle.TryGetValue(n.YarnTitle, out var tlist))
                    {
                        tlist = new List<StoryNodeData>();
                        ByYarnTitle[n.YarnTitle] = tlist;
                    }
                    tlist.Add(n);
                }

                string r = n.Route ?? "main_story";
                if (!ByRoute.TryGetValue(r, out var rlist))
                {
                    rlist = new List<StoryNodeData>();
                    ByRoute[r] = rlist;
                }
                rlist.Add(n);

                string key = r + "|" + (n.SubGroup ?? "");
                if (!ByRouteSubGroup.TryGetValue(key, out var sglist))
                {
                    sglist = new List<StoryNodeData>();
                    ByRouteSubGroup[key] = sglist;
                }
                sglist.Add(n);
            }
        }

        private static string ResolveGraphJsonPath(string assemblyLocation)
        {
            if (!string.IsNullOrEmpty(assemblyLocation))
            {
                string pluginDir = Path.GetDirectoryName(assemblyLocation);
                if (!string.IsNullOrEmpty(pluginDir))
                {
                    string modRoot = Directory.GetParent(pluginDir)?.FullName;
                    if (!string.IsNullOrEmpty(modRoot))
                    {
                        string p = Path.Combine(modRoot, "Data", "story_graph.json");
                        if (File.Exists(p)) return p;
                    }
                    string sameDir = Path.Combine(pluginDir, "story_graph.json");
                    if (File.Exists(sameDir)) return sameDir;
                }
            }
            return null;
        }
    }

    internal static class StoryTreeLocalization
    {
        private static readonly string[] Languages =
        {
            "zh-CN", "zh-TW", "en", "ja", "ko", "ru", "de", "fr", "es-US", "pt-BR", "bg"
        };

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["menu_item"] = new[] { "剧情树", "劇情樹", "Flowchart", "フローチャート", "스토리 트리", "Сюжетное дерево", "Handlungsbaum", "Arbre narratif", "Árbol de historia", "Árvore de História", "Сюжетно дърво" },
            ["window_title"] = new[] { "剧情树 // FLOWCHART", "劇情樹 // FLOWCHART", "FLOWCHART // STORY TREE", "フローチャート // FLOWCHART", "스토리 트리 // FLOWCHART", "СЮЖЕТНОЕ ДЕРЕВО // FLOWCHART", "HANDLUNGSBAUM // FLOWCHART", "ARBRE NARRATIF // FLOWCHART", "ÁRBOL DE HISTORIA // FLOWCHART", "ÁRVORE DE HISTÓRIA // FLOWCHART", "СЮЖЕТНО ДЪРВО // FLOWCHART" },
            ["return_btn"] = new[] { "返回游戏", "返回遊戲", "Return", "ゲームに戻る", "돌아가기", "Вернуться", "Zurück", "Retour", "Volver", "Voltar", "Назад" },
            ["jump_snapshot"] = new[] { "场景跳转", "場景跳轉", "Scene Jump", "シーンジャンプ", "장면 이동", "Перейти к сцене", "Szenensprung", "Sauter à la scène", "Ir a la escena", "Ir para a cena", "Скок към сцена" },
            ["jump_force"] = new[] { "强跳场景 (调试)", "強跳場景 (除錯)", "Force Jump (Debug)", "強制ジャンプ (デバッグ)", "강제 이동 (디버그)", "Принуд. переход", "Erzw. Sprung (Debug)", "Saut forcé (Debug)", "Salto forzado (Debug)", "Pulo forçado (Debug)", "Принуд. скок (Debug)" },
            ["jump_locked"] = new[] { "未解锁 / 无快照", "未解鎖 / 無快照", "Locked / No Snapshot", "未開放 / スナップショットなし", "잠김 / 스냅샷 없음", "Закрыто / Нет снимка", "Gesperrt / Kein Snapshot", "Verrouillé / Sans instantané", "Bloqueado / Sin captura", "Bloqueado / Sem captura", "Заключено / Няма запис" },
            ["spoiler_on"] = new[] { "防剧透: 开", "防劇透: 開", "Spoiler Mask: ON", "ネタバレ防止: ON", "스포일러 방지: 켜짐", "Спойлеры: скрыты", "Spoilerschutz: AN", "Anti-spoiler : ON", "Antispoiler: SÍ", "Antispoiler: SIM", "Без спойлери: ВКЛ" },
            ["spoiler_off"] = new[] { "防剧透: 关", "防劇透: 關", "Spoiler Mask: OFF", "ネタバレ防止: OFF", "스포일러 방지: 꺼짐", "Спойлеры: открыты", "Spoilerschutz: AUS", "Anti-spoiler : OFF", "Antispoiler: NO", "Antispoiler: NÃO", "Без спойлери: ИЗКЛ" },
            ["force_on"] = new[] { "调试强跳: 开", "除錯強跳: 開", "Force Jump: ON", "強制ジャンプ: ON", "강제 이동: 켜짐", "Принуд. переход: ВКЛ", "Erzw. Sprung: AN", "Saut forcé : ON", "Salto forzado: SÍ", "Pulo forçado: SIM", "Принуд. скок: ВКЛ" },
            ["force_off"] = new[] { "调试强跳: 关", "除錯強跳: 關", "Force Jump: OFF", "強制ジャンプ: OFF", "강제 이동: 꺼짐", "Принуд. переход: ВЫКЛ", "Erzw. Sprung: AUS", "Saut forcé : OFF", "Salto forzado: NO", "Pulo forçado: NÃO", "Принуд. скок: ИЗКЛ" },
            ["locate_current"] = new[] { "定位当前", "定位目前", "Current", "現在地", "현재 위치", "Текущая", "Aktuell", "Actuel", "Actual", "Atual", "Текущ" },
            ["minimap"] = new[] { "小地图", "小地圖", "Mini-Map", "ミニマップ", "미니맵", "Мини-карта", "Minikarte", "Mini-carte", "Minimapa", "Minimapa", "Миникарта" },
            ["choices_header"] = new[] { "分支选项", "分支選項", "Choices", "選択肢", "선택지", "Выборы", "Auswahl", "Choix", "Opciones", "Escolhas", "Избори" },
            ["no_choices"] = new[] { "（此节点无分支选项）", "（此節點無分支選項）", "(No branching choices)", "（選択肢なし）", "(분기 선택지 없음)", "(Нет вариантов выбора)", "(Keine Auswahlmöglichkeiten)", "(Aucun choix)", "(Sin opciones)", "(Sem escolhas)", "(Няма избори)" },
            ["locked_hint"] = new[] { "尚未到达该节点。\n继续游玩或关闭「防剧透」即可预览。", "尚未到達該節點。\n繼續遊玩或關閉「防劇透」即可預覽。", "Not yet reached.\nKeep playing or turn off Spoiler Mask to preview.", "未到達のノードです。\nプレイを進めるか「ネタバレ防止」をオフにすると確認できます。", "아직 도달하지 않은 노드입니다。\n계속 플레이하거나 스포일러 방지를 끄면 미리 볼 수 있습니다.", "Узел ещё не открыт.\nПродолжайте игру или отключите защиту от спойлеров.", "Noch nicht erreicht.\nSpiele weiter oder deaktiviere den Spoilerschutz.", "Nœud non atteint.\nContinuez à jouer ou désactivez l’anti-spoiler.", "Nodo aún no alcanzado.\nSigue jugando o desactiva el antispoiler.", "Nó ainda não alcançado.\nContinue jogando ou desative o antispoiler.", "Все още не е достигнато.\nПродължете играта или изключете защитата от спойлери." },
            ["progress"] = new[] { "已探索 {0} / {1} ({2}%)", "已探索 {0} / {1} ({2}%)", "Explored {0} / {1} ({2}%)", "到達済 {0} / {1} ({2}%)", "탐색 {0} / {1} ({2}%)", "Открыто {0} / {1} ({2}%)", "Erkundet {0} / {1} ({2}%)", "Exploré {0} / {1} ({2}%)", "Explorado {0} / {1} ({2}%)", "Explorado {0} / {1} ({2}%)", "Открити {0} / {1} ({2}%)" },
            ["snap_ready"] = new[] { "已记录回溯快照，可满状态跳转", "已記錄回溯快照，可滿狀態跳轉", "Snapshot ready — full-state jump available", "スナップショット保存済・完全復元ジャンプ可能", "스냅샷 저장됨 — 전체 상태 이동 가능", "Снимок готов — доступен полный переход", "Snapshot bereit – Vollstatus-Sprung möglich", "Instantané prêt — saut complet disponible", "Captura lista — salto con estado completo", "Captura pronta — pulo com estado completo", "Има запис — възможен е пълен скок" },
            ["snap_missing"] = new[] { "暂无回溯快照（可开启「调试强跳」直接载入）", "暫無回溯快照（可開啟「除錯強跳」直接載入）", "No snapshot yet (enable Force Jump to load directly)", "スナップショット未記録（強制ジャンプONで直接移動可）", "스냅샷 없음 (강제 이동 켜기로 직접 진입 가능)", "Снимок ещё не записан (включите принуд. переход)", "Kein Snapshot (Erzw. Sprung zum Direktstart aktivieren)", "Aucun instantané (activez le saut forcé pour charger)", "Sin captura aún (activa Salto forzado para cargar)", "Sem captura ainda (ative Pulo forçado para carregar)", "Няма запис (включете Принуд. скок)" },
            ["jump_failed"] = new[] { "跳转失败: {0}", "跳轉失敗: {0}", "Jump failed: {0}", "ジャンプ失敗: {0}", "이동 실패: {0}", "Ошибка перехода: {0}", "Sprung fehlgeschlagen: {0}", "Échec du saut : {0}", "Error al saltar: {0}", "Falha ao pular: {0}", "Неуспешен скок: {0}" },
            ["overview_tip"] = new[] { "围绕主线核心人物与次要人物构建 · 点击卡片查看自上而下分支路线", "圍繞主線核心人物與次要人物構建 · 點擊卡片查看自上而下分支路線", "Organized by Core & Side Characters — click a card to open its flowchart", "主要キャラ・サブキャラ別に整理 · カードをクリックして分岐図を開く", "주요 인물 및 서브 인물 중심 구성 · 카드를 클릭해 분기 순서도 열기", "Структура по главным и побочным персонажам · нажмите на карточку", "Nach Haupt- & Nebenfiguren gegliedert · Karte für Diagramm anklicken", "Classé par personnages principaux et secondaires · cliquez une carte", "Organizado por personajes principales y secundarios · haz clic en una tarjeta", "Organizado por personagens principais e secundários · clique em um cartão", "Подредено по главни и странични герои · кликнете върху карта" },
            ["tier_main"] = new[] { "◆ 主线与核心人物", "◆ 主線與核心人物", "◆ MAIN STORY & CORE CAST", "◆ 共通・主要キャラクター", "◆ 메인 스토리 & 핵심 인물", "◆ ОСНОВНОЙ СЮЖЕТ И ГЛАВНЫЕ ГЕРОИ", "◆ HAUPTSTORY & KERNFIGUREN", "◆ TRAME PRINCIPALE & PERSONNAGES CLÉS", "◆ HISTORIA PRINCIPAL Y PROTAGONISTAS", "◆ HISTÓRIA PRINCIPAL E ELENCO CENTRAL", "◆ ОСНОВНА ИСТОРИЯ И ГЛАВНИ ГЕРОИ" },
            ["tier_side"] = new[] { "◇ 主要连麦与次要人物", "◇ 主要連麥與次要人物", "◇ FEATURED & SIDE CAST", "◇ 主要ゲスト・サブキャラクター", "◇ 주요 게스트 & 서브 인물", "◆ КЛЮЧЕВЫЕ И ПОБОЧНЫЕ ПЕРСОНАЖИ", "◇ WICHTIGE & NEBENFIGUREN", "◇ PERSONNAGES SECONDAIRES", "◇ PERSONAJES DESTACADOS Y SECUNDARIOS", "◇ PERSONAGENS DESTACADOS E SECUNDÁRIOS", "◇ ГОСТ-ГЕРОИ И СТРАНИЧНИ ПЕРСОНАЖИ" },
            ["kind_entry"] = new[] { "入口", "入口", "Entry", "導入", "도입", "Вход", "Start", "Début", "Inicio", "Início", "Начало" },
            ["kind_choice"] = new[] { "分支", "分支", "Choice", "分岐", "분기", "Выбор", "Wahl", "Choix", "Opción", "Escolha", "Избор" },
            ["kind_hub"] = new[] { "枢纽", "樞紐", "Hub", "ハブ", "허브", "Узел", "Hub", "Carrefour", "Centro", "Hub", "Възел" },
            ["kind_ending"] = new[] { "结局", "結局", "Ending", "エンド", "엔딩", "Финал", "Ende", "Fin", "Final", "Final", "Край" },
            ["kind_scene"] = new[] { "剧情", "劇情", "Scene", "シーン", "장면", "Сцена", "Szene", "Scène", "Escena", "Cena", "Сцена" },

            // Character-Centric Route Names
            ["route_overview"] = new[] { "人物总览", "人物總覽", "Overview", "オーバービュー", "인물 개요", "Обзор", "Übersicht", "Vue d’ensemble", "Resumen", "Visão Geral", "Преглед" },
            ["route_main_story"] = new[] { "主线共通", "主線共通", "Main Story", "共通ルート", "메인 공통", "Основной сюжет", "Hauptstory", "Trame commune", "Historia", "Principal", "Основна" },
            ["route_char_aistalt"] = new[] { "爱式塔", "愛式塔", "Aistalt", "アイスタル", "아이스탈트", "Айстальт", "Aistalt", "Aistalt", "Aistalt", "Aistalt", "Айсталт" },
            ["route_char_greta"] = new[] { "阿尔娃", "阿爾娃", "Greta", "グレタ", "그레타", "Грета", "Greta", "Greta", "Greta", "Greta", "Грета" },
            ["route_char_maogirl"] = new[] { "罗莎", "羅莎", "Rosa", "ローザ", "로사", "Роза", "Rosa", "Rosa", "Rosa", "Rosa", "Роза" },
            ["route_char_overseer"] = new[] { "米氏与监督", "米氏與監督", "Company & Overseers", "ミシオ・監督陣", "미시오 / 감독진", "Компания и Надзор", "Firma & Aufseher", "Compagnie & Superviseurs", "Compañía y Supervisores", "Empresa e Supervisores", "Компания и Надзор" },
            ["route_char_major"] = new[] { "主要连麦人物", "主要連麥人物", "Major Cast", "主要キャラクター", "주요 인물", "Основные герои", "Hauptfiguren", "Personnages majeurs", "Personajes principales", "Elenco Principal", "Главни герои" },
            ["route_char_minor"] = new[] { "次要人物", "次要人物", "Side Cast", "サブキャラ", "서브 인물", "Побочные герои", "Nebenfiguren", "Personnages secondaires", "Personajes secundarios", "Elenco Secundário", "Странични герои" },

            // SubGroup Act / Chapter Names
            ["sub_Main_Day1"] = new[] { "序章与第一日", "序章與第一日", "Prologue & Day 1", "プロローグ・1日目", "프롤로그 & 1일차", "Пролог и День 1", "Prolog & Tag 1", "Prologue & Jour 1", "Prólogo y Día 1", "Prólogo e Dia 1", "Пролог и Ден 1" },
            ["sub_Main_Days"] = new[] { "主线日程", "主線日程", "Main Schedule", "メイン日程", "메인 일정", "Основной график", "Hauptverlauf", "Programme principal", "Agenda principal", "Cronograma", "Основен график" },
            ["sub_Main_NewsEnds"] = new[] { "新闻与结局", "新聞與結局", "News & Endings", "ニュース・結末", "뉴스 & 엔딩", "Новости и финалы", "News & Enden", "Actus & Fins", "Noticias y Finales", "Notícias e Finais", "Новини и краища" },
            ["sub_Aistalt_Day"] = new[] { "日间对话", "日間對話", "Daytime", "昼の会話", "낮 대화", "Днём", "Tagsüber", "Journée", "Día", "Dia", "Днем" },
            ["sub_Aistalt_Night"] = new[] { "夜间对话", "夜間對話", "Nighttime", "夜の会話", "밤 대화", "Ночью", "Nachts", "Nuit", "Noche", "Noite", "Нощем" },
            ["sub_Greta_Act1"] = new[] { "第一幕·初遇", "第一幕·初遇", "Act I: Contact", "第1幕・出会い", "1막 · 첫 만남", "Акт I: Встреча", "Akt I: Kontakt", "Acte I : Rencontre", "Acto I: Encuentro", "Ato I: Encontro", "Акт I: Среща" },
            ["sub_Greta_Act2"] = new[] { "第二幕·访谈", "第二幕·訪談", "Act II: Interview", "第2幕・対談", "2막 · 대담", "Акт II: Интервью", "Akt II: Interview", "Acte II : Entretien", "Acto II: Entrevista", "Ato II: Entrevista", "Акт II: Интервю" },
            ["sub_Greta_Act3_Core"] = new[] { "第三幕·终局主线", "第三幕·終局主線", "Act III: Finale", "第3幕・終局", "3막 · 종국", "Акт III: Финал", "Akt III: Finale", "Acte III : Finale", "Acto III: Final", "Ato III: Final", "Акт III: Финал" },
            ["sub_Greta_Act3_Debate1"] = new[] { "辩论·愤怒与环保", "辯論·憤怒與環保", "Debate: Anger & Eco", "討論・怒りと環境", "토론 · 분노/환경", "Дебаты: Гнев/Эко", "Debatte: Wut & Öko", "Débat : Colère/Éco", "Debate: Ira/Eco", "Debate: Ira/Eco", "Дебат: Гняв/Еко" },
            ["sub_Greta_Act3_Debate2"] = new[] { "辩论·幽默与道德", "辯論·幽默與道德", "Debate: Wit & Morals", "討論・ユーモアと道徳", "토론 · 유머/도덕", "Дебаты: Юмор/Мораль", "Debatte: Witz & Moral", "Débat : Humour/Morale", "Debate: Humor/Moral", "Debate: Humor/Moral", "Дебат: Хумор/Морал" },
            ["sub_Greta_Proof"] = new[] { "举证质询", "舉證質詢", "Evidence Hub", "証拠追及", "증거 추궁", "Улики", "Beweisprüfung", "Preuves", "Pruebas", "Provas", "Доказателства" },
            ["sub_MaoGirl_Act1"] = new[] { "第一幕", "第一幕", "Act I", "第1幕", "1막", "Акт I", "Akt I", "Acte I", "Acto I", "Ato I", "Акт I" },
            ["sub_MaoGirl_Act2"] = new[] { "第二幕", "第二幕", "Act II", "第2幕", "2막", "Акт II", "Akt II", "Acte II", "Acto II", "Ato II", "Акт II" },

            // Fallback localized names for characters whose vanilla I2 keys are unfinished placeholders ("*的名字")
            ["char_Seer"] = new[] { "先知", "先知", "Seer", "予言者", "예언자", "Провидец", "Seher", "Voyant", "Vidente", "Vidente", "Прорицател" },
            ["char_Censored"] = new[] { "袭击者", "襲擊者", "Assailant", "襲撃者", "습격자", "Нападавший", "Angreifer", "Assaillant", "Asaltante", "Agressor", "Нападател" },

            // Independent Save-Isolated Scene Viewer UI (11 languages)
            ["viewer_badge"] = new[] { "独立浏览 · 不影响当前存档", "獨立瀏覽 · 不影響目前存檔", "Standalone Reader · Save-Safe", "独立閲覧 · セーブ影響なし", "독립 열람 · 세이브 무영향", "Отдельный просмотр · без влияния на сейв", "Unabhängige Ansicht · Speichersicher", "Lecture isolée · Sans impact sauvegarde", "Visor aislado · Sin afectar partida", "Leitor isolado · Não afeta o save", "Независим преглед · Без влияние на записа" },
            ["viewer_open_btn"] = new[] { "独立浏览剧情", "獨立瀏覽劇情", "Browse Scene", "シーンを閲覧", "장면 열람", "Открыть сцену", "Szene ansehen", "Lire la scène", "Ver escena", "Ver cena", "Преглед на сцена" },
            ["viewer_rewind_btn"] = new[] { "回溯快照", "回溯快照", "Rewind", "巻き戻し", "되감기", "Откат", "Zurück", "Rembobiner", "Rebobinar", "Voltar", "Върни" },
            ["viewer_back_tree"] = new[] { "返回剧情树", "返回劇情樹", "Back to Tree", "フローチャートへ", "트리에 돌아가기", "К дереву", "Zum Baum", "Retour arbre", "Volver al árbol", "Voltar à árvore", "Към дървото" },
            ["viewer_prev_scene"] = new[] { "上一场景", "上一場景", "Prev Scene", "前のシーン", "이전 장면", "Пред. сцена", "Vorh. Szene", "Scène préc.", "Escena ant.", "Cena ant.", "Пред. сцена" },
            ["viewer_prev_line"] = new[] { "上一句", "上一句", "Prev", "前へ", "이전", "Назад", "Zurück", "Préc.", "Ant.", "Ant.", "Назад" },
            ["viewer_next_line"] = new[] { "下一句", "下一句", "Next", "次へ", "다음", "Далее", "Weiter", "Suiv.", "Sig.", "Próx.", "Напред" },
            ["viewer_toggle_log"] = new[] { "全文模式", "全文模式", "Full Script", "全文表示", "전체 대본", "Весь текст", "Volltext", "Texte complet", "Guion completo", "Texto completo", "Пълен текст" },
            ["viewer_toggle_vn"] = new[] { "逐句模式", "逐句模式", "Line Mode", "通常表示", "한 줄 보기", "По строкам", "Zeilenmodus", "Mode dialogue", "Modo diálogo", "Modo diálogo", "Режим диалог" },
            ["viewer_next_scenes"] = new[] { "后续剧情", "後續劇情", "Next Scenes", "次の展開", "다음 전개", "Следующие сцены", "Nächste Szenen", "Scènes suivantes", "Siguientes escenas", "Próximas cenas", "Следващи сцени" },
            ["viewer_scene_end"] = new[] { "（本节点对话结束，可在右侧点击分支或后续剧情继续浏览）", "（本節點對話結束，可在右側點擊分支或後續劇情繼續瀏覽）", "(End of scene — select a choice or next scene on the right to continue)", "（このノードの会話は終了です。右側から分岐や次の展開を選んで続行できます）", "(이 노드의 대화가 끝났습니다. 오른쪽에서 분기나 다음 장면을 선택하세요)", "(Конец сцены — выберите ветку или следующую сцену справа)", "(Ende der Szene – wähle rechts eine Option oder nächste Szene)", "(Fin de scène — choisissez une branche ou la suite à droite)", "(Fin de la escena — elige una opción o siguiente escena a la derecha)", "(Fim da cena — escolha uma opção ou próxima cena à direita)", "(Край на сцената — изберете разклонение или следваща сцена вдясно)" },
            ["viewer_locked_hint"] = new[] { "未到达节点（关闭防剧透或开启调试强跳即可独立浏览）", "未到達節點（關閉防劇透或開啟除錯強跳即可獨立瀏覽）", "Not yet reached (disable Spoiler Mask or enable Force Jump to browse)", "未到達ノード（ネタバレ防止OFFまたは強制ジャンプONで閲覧可）", "미도달 노드 (스포일러 방지 해제 또는 강제 이동 켜기로 열람 가능)", "Узел не открыт (отключите спойлеры или включите принуд. переход)", "Noch nicht erreicht (Spoilerschutz aus oder Erzw. Sprung an)", "Nœud non atteint (désactivez l’anti-spoiler ou activez saut forcé)", "Nodo no alcanzado (desactiva antispoiler o activa salto forzado)", "Nó não alcançado (desative antispoiler ou ative pulo forçado)", "Недостигнат възел (изкл. спойлери или вкл. принуд. скок)" },
            ["viewer_empty"] = new[] { "（此节点仅包含分支选项，请从右侧选择进入）", "（此節點僅包含分支選項，請從右側選擇進入）", "(Choice hub — select a branch on the right)", "（選択肢ハブです。右側から分岐を選んでください）", "(분기 허브입니다. 오른쪽에서 선택지를 골라주세요)", "(Узел выбора — выберите ветку справа)", "(Auswahl-Hub – wähle rechts eine Option)", "(Carrefour de choix — sélectionnez une option à droite)", "(Nodo de opciones — elige una rama a la derecha)", "(Hub de escolhas — selecione um ramo à direita)", "(Възел за избор — изберете клон вдясно)" },
            ["viewer_step_hint"] = new[] { "Space / Enter 步进下一句 · ← 上一句 · 点击对话框亦可继续", "Space / Enter 步進下一句 · ← 上一句 · 點擊對話框亦可繼續", "Space / Enter: Next · ←: Prev · Click dialogue to advance", "Space / Enter：次へ · ←：戻る · 会話欄クリックでも進行", "Space / Enter: 다음 · ←: 이전 · 대화창 클릭으로도 진행", "Space / Enter: далее · ←: назад · или клик по диалогу", "Space / Enter: Weiter · ←: Zurück · oder Dialog anklicken", "Space / Enter : Suiv. · ← : Préc. · ou cliquer le dialogue", "Space / Enter: Siguiente · ←: Anterior · o clic en diálogo", "Space / Enter: Avançar · ←: Voltar · ou clique no diálogo", "Space / Enter: Напред · ←: Назад · или клик върху диалога" },
            ["mod_description"] = new[]
            {
                "用剧情树查看分支，独立回放剧情且不改变存档进度，自定义四个人格名称。包含直播界面优化，支持 11 种语言。",
                "用劇情樹查看分支，獨立回放劇情且不改變存檔進度，自訂四個人格名稱。包含直播介面最佳化，支援 11 種語言。",
                "Explore story branches with the flowchart, replay scenes without changing save progress, and rename all four personas. Includes streamer UI improvements and support for 11 languages.",
                "フローチャートで分岐を確認し、セーブの進行状況を変えずにシーンを再生できます。4つの人格名を変更でき、配信向けUIの改善と11言語対応を含みます。",
                "스토리 트리에서 분기를 확인하고 저장 진행도를 바꾸지 않고 장면을 다시 볼 수 있습니다. 네 가지 인격 이름을 변경할 수 있으며, 방송용 UI 개선과 11개 언어를 지원합니다.",
                "Изучайте развилки сюжета, пересматривайте сцены без изменения прогресса сохранения и переименовывайте все четыре персоны. Включает улучшения интерфейса для стримов и поддержку 11 языков.",
                "Entdecke Handlungszweige, spiele Szenen ohne Änderungen am Spielstand erneut ab und benenne alle vier Personas um. Enthält UI-Verbesserungen fürs Streaming und unterstützt 11 Sprachen.",
                "Explorez les branches du récit, rejouez les scènes sans modifier la progression de la sauvegarde et renommez les quatre personas. Inclut des améliorations d’interface pour le streaming et prend en charge 11 langues.",
                "Explora las ramas de la historia, vuelve a ver escenas sin cambiar el progreso guardado y cambia los nombres de las cuatro personas. Incluye mejoras de interfaz para directos y admite 11 idiomas.",
                "Explore as ramificações da história, reveja cenas sem alterar o progresso salvo e renomeie as quatro personas. Inclui melhorias de interface para transmissões ao vivo e oferece suporte a 11 idiomas.",
                "Разглеждайте разклоненията на сюжета, преглеждайте сцени без промяна на запазения напредък и преименувайте четирите персони. Включва подобрения на интерфейса за стрийминг и поддържа 11 езика."
            },
        };

        internal static bool HasKey(string key) => !string.IsNullOrEmpty(key) && Table.ContainsKey(key);

        internal static string Get(string key)
        {
            string lang = PersonaNameStore.GetCurrentLanguageCode();
            return Get(lang, key);
        }

        internal static string Get(string lang, string key)
        {
            if (string.IsNullOrEmpty(key) || !Table.TryGetValue(key, out var arr)) return key ?? "";
            int idx = Array.IndexOf(Languages, lang ?? "zh-CN");
            if (idx < 0 || idx >= arr.Length) idx = 0;
            return arr[idx];
        }

        internal static string RouteName(string routeId) => Get("route_" + (routeId ?? "overview"));

        internal static string KindName(string kind) => Get("kind_" + (string.IsNullOrEmpty(kind) ? "scene" : kind));
    }
}
