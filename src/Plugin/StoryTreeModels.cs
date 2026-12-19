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
        [JsonProperty("nodes")] public List<StoryNodeData> Nodes { get; set; } = new List<StoryNodeData>();
    }

    public sealed class StoryRouteInfo
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("count")] public int Count { get; set; }
        [JsonProperty("subGroups")] public List<StorySubGroupInfo> SubGroups { get; set; } = new List<StorySubGroupInfo>();
    }

    public sealed class StorySubGroupInfo
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("count")] public int Count { get; set; }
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
        [JsonProperty("previewLineId")] public string PreviewLineId { get; set; }
        [JsonProperty("previewSpeaker")] public string PreviewSpeaker { get; set; }
        [JsonProperty("previewFallback")] public string PreviewFallback { get; set; }
        [JsonProperty("choices")] public List<StoryChoiceData> Choices { get; set; } = new List<StoryChoiceData>();
        [JsonProperty("edges")] public List<StoryEdgeData> Edges { get; set; } = new List<StoryEdgeData>();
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
                log?.Invoke($"[StoryTree] 已加载剧情图谱: {data.Nodes.Count} 节点, {data.Routes.Count} 分线 ({jsonPath})");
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

                string r = n.Route ?? "main_days";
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
                    // Plugins/L1nkO.PersonaRenamer.dll -> Data/story_graph.json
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
            ["locked_hint"] = new[] { "尚未到达该节点。\n继续游玩或关闭「防剧透」即可预览。", "尚未到達該節點。\n繼續遊玩或關閉「防劇透」即可預覽。", "Not yet reached.\nKeep playing or turn off Spoiler Mask to preview.", "未到達のノードです。\nプレイを進めるか「ネタバレ防止」をオフにすると確認できます。", "아직 도달하지 않은 노드입니다.\n계속 플레이하거나 스포일러 방지를 끄면 미리 볼 수 있습니다.", "Узел ещё не открыт.\nПродолжайте игру или отключите защиту от спойлеров.", "Noch nicht erreicht.\nSpiele weiter oder deaktiviere den Spoilerschutz.", "Nœud non atteint.\nContinuez à jouer ou désactivez l’anti-spoiler.", "Nodo aún no alcanzado.\nSigue jugando o desactiva el antispoiler.", "Nó ainda não alcançado.\nContinue jogando ou desative o antispoiler.", "Все още не е достигнато.\nПродължете играта или изключете защитата от спойлери." },
            ["progress"] = new[] { "已探索 {0} / {1} ({2}%)", "已探索 {0} / {1} ({2}%)", "Explored {0} / {1} ({2}%)", "到達済 {0} / {1} ({2}%)", "탐색 {0} / {1} ({2}%)", "Открыто {0} / {1} ({2}%)", "Erkundet {0} / {1} ({2}%)", "Exploré {0} / {1} ({2}%)", "Explorado {0} / {1} ({2}%)", "Explorado {0} / {1} ({2}%)", "Открити {0} / {1} ({2}%)" },
            ["snap_ready"] = new[] { "已记录回溯快照，可满状态跳转", "已記錄回溯快照，可滿狀態跳轉", "Snapshot ready — full-state jump available", "スナップショット保存済・完全復元ジャンプ可能", "스냅샷 저장됨 — 전체 상태 이동 가능", "Снимок готов — доступен полный переход", "Snapshot bereit – Vollstatus-Sprung möglich", "Instantané prêt — saut complet disponible", "Captura lista — salto con estado completo", "Captura pronta — pulo com estado completo", "Има запис — възможен е пълен скок" },
            ["snap_missing"] = new[] { "暂无回溯快照（可开启「调试强跳」直接载入节点）", "暫無回溯快照（可開啟「除錯強跳」直接載入節點）", "No snapshot recorded yet (enable Force Jump to load node directly)", "スナップショット未記録（強制ジャンプONで直接移動可）", "스냅샷 없음 (강제 이동 켜기로 직접 진입 가능)", "Снимок ещё не записан (включите принуд. переход)", "Kein Snapshot (Erzw. Sprung zum Direktstart aktivieren)", "Aucun instantané (activez le saut forcé pour charger)", "Sin captura aún (activa Salto forzado para cargar)", "Sem captura ainda (ative Pulo forçado para carregar)", "Няма запис (включете Принуд. скок за директно зареждане)" },
            ["jump_busy"] = new[] { "正在跳转场景…", "正在跳轉場景…", "Jumping to scene...", "シーンジャンプ中…", "장면 이동 중…", "Переход к сцене…", "Springe zur Szene…", "Changement de scène…", "Saltando a la escena…", "Pulando para a cena…", "Преминаване към сцена…" },
            ["jump_failed"] = new[] { "跳转失败: {0}", "跳轉失敗: {0}", "Jump failed: {0}", "ジャンプ失敗: {0}", "이동 실패: {0}", "Ошибка перехода: {0}", "Sprung fehlgeschlagen: {0}", "Échec du saut : {0}", "Error al saltar: {0}", "Falha ao pular: {0}", "Неуспешен скок: {0}" },
            ["overview_tip"] = new[] { "点击任意路线卡片进入对应分支流程图", "點擊任意路線卡片進入對應分支流程圖", "Click any route card to open its branching flowchart", "ルートカードをクリックして分岐フローチャートを開く", "경로 카드를 클릭해 분기 순서도를 여세요", "Нажмите на карточку ветки, чтобы открыть схему", "Klicke auf eine Route, um ihr Flussdiagramm zu öffnen", "Cliquez sur une route pour ouvrir son organigramme", "Haz clic en una ruta para abrir su diagrama", "Clique em uma rota para abrir seu fluxograma", "Кликнете върху маршрут, за да отворите схемата му" },
            ["kind_entry"] = new[] { "入口", "入口", "Entry", "導入", "도입", "Вход", "Start", "Début", "Inicio", "Início", "Начало" },
            ["kind_choice"] = new[] { "分支", "分支", "Choice", "分岐", "분기", "Выбор", "Wahl", "Choix", "Opción", "Escolha", "Избор" },
            ["kind_hub"] = new[] { "枢纽", "樞紐", "Hub", "ハブ", "허브", "Узел", "Hub", "Carrefour", "Centro", "Hub", "Възел" },
            ["kind_ending"] = new[] { "结局", "結局", "Ending", "エンド", "엔딩", "Финал", "Ende", "Fin", "Final", "Final", "Край" },
            ["kind_logic"] = new[] { "系统", "系統", "System", "システム", "시스템", "Система", "System", "Système", "Sistema", "Sistema", "Система" },
            ["kind_scene"] = new[] { "剧情", "劇情", "Scene", "シーン", "장면", "Сцена", "Szene", "Scène", "Escena", "Cena", "Сцена" },

            // Route Tab Names
            ["route_overview"] = new[] { "总览", "總覽", "Overview", "オーバービュー", "전체 개요", "Обзор", "Übersicht", "Vue d’ensemble", "Resumen", "Visão Geral", "Общ преглед" },
            ["route_main_days"] = new[] { "主线日历", "主線日曆", "Main / Days", "共通・日程", "메인 / 일정", "Основная", "Hauptstory", "Trame commune", "Historia", "Principal", "Основна" },
            ["route_main_news"] = new[] { "新闻与结局", "新聞與結局", "News & Ends", "ニュース・結末", "뉴스 / 엔딩", "Новости / Финал", "News & Enden", "Actus & Fins", "Noticias / Fin", "Notícias / Fim", "Новини / Край" },
            ["route_election"] = new[] { "大选线", "大選線", "Election", "選挙ルート", "선거 루트", "Выборы", "Wahl-Route", "Élections", "Elecciones", "Eleições", "Избори" },
            ["route_desert"] = new[] { "荒域线", "荒域線", "Desert", "荒域ルート", "황역 루트", "Пустошь", "Ödland", "Désert", "Desierto", "Deserto", "Пустош" },
            ["route_overseer"] = new[] { "监督与米氏", "監督與米氏", "Overseer", "監督・ミシオ", "감독 / 미시오", "Мисио / Надзор", "Aufseher", "Superviseur", "Supervisor", "Supervisor", "Надзорник" },
            ["route_leftwing"] = new[] { "左翼线", "左翼線", "Left Wing", "左翼ルート", "좌파 루트", "Левые", "Linke", "Gauche", "Izquierda", "Esquerda", "Левица" },
            ["route_idol_report"] = new[] { "偶像与记者", "偶像與記者", "Idol & Press", "アイドル・記者", "아이돌 / 기자", "Айдол / Пресса", "Idol & Presse", "Idole & Presse", "Ídolo y Prensa", "Ídolo e Imprensa", "Идол / Преса" },
            ["route_minor"] = new[] { "支线人物", "支線人物", "Side Cast", "サブキャラ", "서브 인물", "Побочные", "Nebenfiguren", "Secondaires", "Secundarios", "Secundários", "Странични" },
        };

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
