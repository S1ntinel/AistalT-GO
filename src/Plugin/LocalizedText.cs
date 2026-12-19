using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace L1nkO.PersonaRenamer
{
    internal static class LocalizedText
    {
        private static readonly string[] Languages = new[] { "zh-CN", "zh-TW", "en", "ja", "ko", "ru", "de", "fr", "es-US", "pt-BR", "bg" };
        private static readonly string[] Days = new[] { "Day{0}", "Day{0}", "Day{0}", "{0}日目", "{0}일차", "День {0}", "Tag {0}", "Jour {0}", "Día {0}", "Dia {0}", "Ден {0}" };
        private static readonly string[][] Frames = {
            new[] { ">>> 初始化RTMPE……", ">>> 创建连线ID……", ">>> 连线成功", "2秒后退出……", "1秒后退出……", "成功！", "失败！" },
            new[] { ">>> 初始化RTMPE……", ">>> 建立連線ID……", ">>> 連線成功", "2秒後退出……", "1秒後退出……", "成功！", "失敗！" },
            new[] { ">>> Initializing RTMPE...", ">>> Creating connection ID...", ">>> Connected", "Exiting in 2 seconds...", "Exiting in 1 second...", "Success!", "Failure!" },
            new[] { ">>> RTMPEを初期化中……", ">>> 接続IDを作成中……", ">>> 接続成功", "2秒後に終了……", "1秒後に終了……", "成功！", "失敗！" },
            new[] { ">>> RTMPE 초기화……", ">>> 연결 ID 생성 중……", ">>> 연결 성공", "2초 후 종료……", "1초 후 종료……", "성공！", "실패!" },
            new[] { ">>> Инициализация RTMPE……", ">>> Создание ID соединения……", ">>> Соединение установлено", "Выход через 2 секунды……", "Выход через 1 секунду……", "Успех！", "Неудача!" },
            new[] { ">>> Initialisiere RTMPE...", ">>> Verbindungs-ID wird erstellt...", ">>> Verbindung hergestellt", "Beenden in 2 Sekunden...", "Beenden in 1 Sekunde...", "Erfolg!", "Fehlschlag!" },
            new[] { ">>> Initialisation de RTMPE…", ">>> Création de l’identifiant de connexion…", ">>> Connexion établie", "Sortie dans 2 secondes…", "Sortie dans 1 seconde…", "Succès !", "Échec !" },
            new[] { ">>> Inicializando RTMPE…", ">>> Creando ID de conexión…", ">>> Conexión establecida", "Saliendo en 2 segundos…", "Saliendo en 1 segundo…", "¡Éxito!", "¡Fallo!" },
            new[] { ">>> Inicializando RTMPE...", ">>> Criando ID de conexão...", ">>> Conexão estabelecida", "Saindo em 2 segundos...", "Saindo em 1 segundo...", "Sucesso!", "Falha!" },
            new[] { ">>> Инициализиране на RTMPE……", ">>> Създаване на ID за връзка……", ">>> Успешно свързване", "Изход след 2 секунди……", "Изход след 1 секунда……", "Успех!", "Неуспех!" },
        };
        private static readonly string[][] Labels = {
            new[] { "返回", "存档槽", "无存档", "将删除此存档。", "确认", "取消", "继续", "加载", "删除", "排序", "保存", "存档名称", "自动存档", "资料终端" },
            new[] { "返回", "存檔槽", "無存檔", "將刪除此存檔。", "確認", "取消", "繼續", "載入", "刪除", "排序", "儲存", "存檔名稱", "自動存檔", "資料終端" },
            new[] { "Back", "Slot", "No save", "This save will be deleted.", "Confirm", "Cancel", "Continue", "Load", "Delete", "Sort", "Save", "Save name", "Autosave", "Data terminal" },
            new[] { "戻る", "スロット", "データなし", "このセーブデータを削除します。", "確認", "キャンセル", "続ける", "ロード", "削除", "並べ替え", "セーブ", "セーブ名", "オートセーブ", "資料端末" },
            new[] { "뒤로", "슬롯", "저장 데이터 없음", "이 저장 데이터를 삭제합니다.", "확인", "취소", "계속", "불러오기", "삭제", "정렬", "저장", "저장 이름", "자동 저장", "자료 단말기" },
            new[] { "Назад", "Слот", "Нет сохранения", "Это сохранение будет удалено.", "Подтвердить", "Отмена", "Продолжить", "Загрузить", "Удалить", "Сортировка", "Сохранить", "Имя сохранения", "Автосохранение", "Терминал данных" },
            new[] { "Zurück", "Platz", "Kein Spielstand", "Dieser Spielstand wird gelöscht.", "Bestätigen", "Abbrechen", "Fortsetzen", "Laden", "Löschen", "Sortieren", "Speichern", "Spielstandname", "Autospeicherung", "Datenterminal" },
            new[] { "Retour", "Emplacement", "Aucune sauvegarde", "Cette sauvegarde sera supprimée.", "Confirmer", "Annuler", "Continuer", "Charger", "Supprimer", "Trier", "Sauvegarder", "Nom de sauvegarde", "Sauvegarde auto", "Terminal de données" },
            new[] { "Volver", "Ranura", "Sin partida", "Se eliminará esta partida.", "Confirmar", "Cancelar", "Continuar", "Cargar", "Eliminar", "Ordenar", "Guardar", "Nombre de partida", "Guardado automático", "Terminal de datos" },
            new[] { "Voltar", "Espaço", "Sem dados", "Este jogo salvo será excluído.", "Confirmar", "Cancelar", "Continuar", "Carregar", "Excluir", "Ordenar", "Salvar", "Nome do jogo salvo", "Salvamento automático", "Terminal de dados" },
            new[] { "Назад", "Слот", "Няма запис", "Този запис ще бъде изтрит.", "Потвърди", "Отказ", "Продължи", "Зареди", "Изтрий", "Сортирай", "Запази", "Име на записа", "Автоматичен запис", "Терминал за данни" },
        };
        private static readonly string[] TrashMailContents = {
            "[邮件已删除]", "[郵件已刪除]", "[Email Deleted]", "[メール削除済み]", "[삭제된 메일]",
            "[Письмо удалено]", "[E-Mail gelöscht]", "[E-mail supprimé]", "[Correo eliminado]", "[E-mail excluído]", "[Имейлът е изтрит]"
        };
        private static readonly string[] TrashMailNames = {
            "[已删除]", "[已刪除]", "[deleted]", "[削除済み]", "[삭제됨]",
            "[удалено]", "[gelöscht]", "[supprimé]", "[eliminado]", "[excluído]", "[изтрито]"
        };
        private static readonly string[] RollDicePrompts = {
            "[点击投掷]", "[點擊投擲]", "[Click to roll]", "[クリックして振る]", "[클릭하여 굴리기]",
            "[Нажмите для броска]", "[Zum Würfeln klicken]", "[Cliquer pour lancer]", "[Clic para lanzar]", "[Clique para rolar]", "[Кликни за хвърляне]"
        };
        private static readonly string[] LoadingLabels = {
            "加载中", "載入中", "Loading", "読み込み中", "로딩 중",
            "Загрузка", "Wird geladen", "Chargement", "Cargando", "Carregando", "Зареждане"
        };
        private static readonly string[] GoodsProtocolPrDescs = {
            "应对危机时很有用！怎么危机的您先别管……",
            "應對危機時很有用！怎麼危機的您先別管……",
            "Very handy in a crisis! Never mind how the crisis started...",
            "危機対応にとても便利！どんな危機かは気にしないで……",
            "위기 대응에 아주 유용해요! 무슨 위기인지는 일단 묻지 마세요……",
            "Очень полезно при кризисе! А откуда взялся кризис — лучше не спрашивайте…",
            "Sehr nützlich in Krisenzeiten! Fragen Sie lieber nicht, woher die Krise kommt…",
            "Très utile en cas de crise ! Ne demandez pas d’où vient la crise…",
            "¡Muy útil en una crisis! Mejor no preguntes cómo empezó la crisis…",
            "Muito útil numa crise! Melhor nem perguntar como a crise começou…",
            "Много полезно при кризи! Каква е кризата — по-добре не питайте…"
        };
        private static readonly string[] ShortCutQuestNames = {
            "任务", "任務", "Quest", "クエスト", "퀘스트",
            "Задания", "Aufgaben", "Quêtes", "Misiones", "Missões", "Задачи"
        };
        private static readonly string[] ShortCutMapNames = {
            "地图", "地圖", "Map", "マップ", "지도",
            "Карта", "Karte", "Carte", "Mapa", "Mapa", "Карта"
        };
        private static readonly string[] Quest92Descs = {
            "艾恩瑞斯……艾恩瑞斯……艾恩瑞斯……人人都在说这人的名字，但没人说得清楚92年11月6日，艾恩瑞斯从高塔一跃解千愁的前因后果。留下来的只有支离破碎的记忆和一双双睁圆的眼睛——“这个太敏感啦”！也许知道他恶行的人都会被意识形态警察抓走除罪，他也许我们遇到了一个可怕的逆模因（哇哦！），也许压根就没啥惊天动地的大事……",
            "艾恩瑞斯……艾恩瑞斯……艾恩瑞斯……人人都在說這人的名字，但沒人說得清楚92年11月6日，艾恩瑞斯從高塔一躍解千愁的前因後果。留下來的只有支離破碎的記憶和一雙雙睜圓的眼睛——「這個太敏感啦」！也許知道他惡行的人都會被意識形態警察抓走除罪，也許我們遇到了一個可怕的逆模因（哇哦！），也許壓根就沒啥驚天動地的大事……",
            "Aenris... Aenris... Aenris... Everyone keeps saying that name, yet nobody can explain what really led Aenris to leap from the tower on November 6, '92. All that remains are fragmented memories and wide-eyed whispers—\"That's way too sensitive!\" Maybe anyone who knew his crimes was hauled away by the Ideology Police for Purgation, maybe we've stumbled onto a terrifying antimeme (whoa!), or maybe there was never any earth-shattering secret at all...",
            "アエンリス……アエンリス……アエンリス……誰もがその名を口にするのに、92年11月6日にアエンリスが高塔から身を投げた経緯をまともに語れる者は誰もいない。残されているのは断片的な記憶と大きく見開かれた目——「それはセンシティブすぎるよ」！彼の悪行を知る者はみなイデオロギー警察に連行されて除罪されたのか、恐ろしい反ミームに遭遇したのか（わお！）、それとも最初から大した事件などなかったのか……",
            "아엔리스…… 아엔리스…… 아엔리스…… 모두가 그 이름을 입에 올리지만, 92년 11월 6일 아엔리스가 높은 탑에서 몸을 던진 전말을 제대로 설명할 수 있는 사람은 아무도 없다. 남아 있는 것은 조각난 기억과 휘둥그레진 눈빛뿐——「그건 너무 민감하잖아」! 그의 악행을 아는 자들은 모두 이데올로기 경찰에 끌려가 제죄당한 것일까, 아니면 끔찍한 항밈(와우!)을 마주한 것일까, 아니면 애초에 별일도 없었던 것일까……",
            "Аэнрис… Аэнрис… Аэнрис… Все повторяют это имя, но никто не может толком объяснить, что именно заставило Аэнриса шагнуть с башни 6 ноября 92-го года. Остались лишь обрывки воспоминаний и широко раскрытые глаза — «Это слишком чувствительная тема!» Может, всех знавших о его злодеяниях забрала идеологическая полиция на очищение, может, мы столкнулись с жутким антимемом (ого!), а может, ничего грандиозного вообще и не было…",
            "Aenris … Aenris … Aenris … Alle reden über diesen Namen, aber niemand kann wirklich erklären, warum Aenris am 6. November ’92 vom Turm sprang. Übrig geblieben sind nur zerbrochene Erinnerungen und weit aufgerissene Augen – „Das ist viel zu heikel!“ Vielleicht holt die Ideologiepolizei jeden ab, der von seinen Taten weiß, vielleicht sind wir auf ein schreckliches Antimem gestoßen (wow!), oder vielleicht war da überhaupt nichts Weltbewegendes …",
            "Aenris… Aenris… Aenris… Tout le monde répète ce nom, mais personne n'arrive à expliquer ce qui a vraiment poussé Aenris à sauter de la tour le 6 novembre 92. Il ne reste que des souvenirs brisés et des yeux écarquillés — « C’est trop sensible ! » Peut-être que quiconque connaissait ses méfaits a été embarqué par la police idéologique pour purgation, peut-être faisons-nous face à un terrible antimème (ouah !), ou peut-être n’y a-t-il jamais rien eu d’extraordinaire…",
            "Aenris… Aenris… Aenris… Todo el mundo pronuncia ese nombre, pero nadie sabe explicar qué ocurrió realmente el 6 de noviembre del 92 cuando Aenris saltó desde la torre. Solo quedan recuerdos fragmentados y ojos muy abiertos: «¡Eso es demasiado delicado!». Quizá la policía ideológica se llevó a todos los que conocían sus crímenes, quizá dimos con un terrible antimeme (¡guau!), o quizá nunca pasó nada tan monumental…",
            "Aenris… Aenris… Aenris… Todo mundo fala esse nome, mas ninguém sabe explicar o que realmente levou Aenris a pular da torre em 6 de novembro de 92. Só restaram memórias fragmentadas e olhos arregalados — “Isso é sensível demais!” Talvez quem sabia dos crimes dele tenha sido levado pela polícia ideológica para purgação, talvez tenhamos topado com um antimeme assustador (uau!), ou talvez nem tenha acontecido nada de tão grandioso…",
            "Аенрис… Аенрис… Аенрис… Всички повтарят това име, но никой не може да обясни какво всъщност се е случило на 6 ноември 92-ра, когато Аенрис е скочил от кулата. Останали са само откъслечни спомени и широко отворени очи — „Това е твърде чувствителна тема!“ Може би идеологическата полиция е прибрала всеки, знаещ за злодеянията му, може би сме попаднали на страшен антимем (уау!), а може би изобщо не е имало нищо грандиозно…"
        };
        private static readonly string[] Quest92StepDescs = {
            "寻找当年的幸存者，了解92年11月7日到底发生了啥",
            "尋找當年的倖存者，了解92年11月7日到底發生了啥",
            "Find survivors from that era to learn what really happened on November 7, '92",
            "当時の生存者を探し、92年11月7日に一体何が起きたのかを探る",
            "당시의 생존자를 찾아 92년 11월 7일에 도대체 무슨 일이 있었는지 알아낸다",
            "Найти выживших тех лет и узнать, что на самом деле случилось 7 ноября 92-го",
            "Überlebende von damals finden und herausfinden, was am 7. November ’92 wirklich geschah",
            "Trouver des survivants de l'époque pour découvrir ce qui s'est réellement passé le 7 novembre 92",
            "Buscar a los sobrevivientes de aquel entonces para averiguar qué pasó realmente el 7 de noviembre del 92",
            "Encontrar sobreviventes daquela época para descobrir o que realmente aconteceu em 7 de novembro de 92",
            "Намерете оцелели от онова време, за да разберете какво всъщност се е случило на 7 ноември 92-ра"
        };
        // Missing I2 Song_*_Name keys across all 11 languages (index matches Languages[])
        private static readonly Dictionary<string, string[]> MissingSongNames = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Song_FuckingTroll_Name"] = new[] {
                "巨魔狂想", "巨魔狂想", "Fucking Troll", "ファッキン・トロール", "빌어먹을 트롤",
                "Чёртов тролль", "Verdammter Troll", "Putain de troll", "Maldito troll", "Maldito Troll", "Проклет трол"
            },
            ["Song_Tech_Monologue_Name"] = new[] {
                "技术独白", "技術獨白", "Tech Monologue", "テック・モノローグ", "테크 모놀로그",
                "Техно-монолог", "Tech-Monolog", "Monologue Tech", "Monólogo Tech", "Monólogo Tech", "Техно монолог"
            },
            ["Song_MainMenu_Name"] = new[] {
                "主菜单", "主選單", "Main Menu", "メインメニュー", "메인 메뉴",
                "Главное меню", "Hauptmenü", "Menu principal", "Menú principal", "Menu Principal", "Главно меню"
            },
            ["Song_Maoist' Reign_Name"] = new[] {
                "赤潮纪元", "赤潮紀元", "Maoist's Reign", "赤潮の時代", "적조의 시대",
                "Эпоха красного прилива", "Rote Herrschaft", "Règne rouge", "Reinado rojo", "Reinado Vermelho", "Червено управление"
            },
            ["Song_Piedmont_Blues_Name"] = new[] {
                "皮埃蒙特蓝调", "皮埃蒙特藍調", "Piedmont Blues", "ピードモント・ブルース", "피드몬트 블루스",
                "Пьемонтский блюз", "Piedmont-Blues", "Blues du Piémont", "Blues de Piedmont", "Blues de Piedmont", "Пиемонтски блус"
            },
            ["Song_SoulBlues_1_Name"] = new[] {
                "灵魂蓝调 I", "靈魂藍調 I", "Soul Blues I", "ソウル・ブルース I", "소울 블루스 I",
                "Соул-блюз I", "Soul-Blues I", "Soul Blues I", "Soul Blues I", "Soul Blues I", "Соул блус I"
            },
            ["Song_SoulBlues_2_Name"] = new[] {
                "灵魂蓝调 II", "靈魂藍調 II", "Soul Blues II", "ソウル・ブルース II", "소울 블루스 II",
                "Соул-блюз II", "Soul-Blues II", "Soul Blues II", "Soul Blues II", "Soul Blues II", "Соул блус II"
            },
            ["Song_TheFlood_Name"] = new[] {
                "大洪水", "大洪水", "The Flood", "大洪水", "대홍수",
                "Великий потоп", "Die Flut", "Le Déluge", "El Diluvio", "O Dilúvio", "Потопът"
            },
            ["Song_TripHop_1_Name"] = new[] {
                "神游舞曲 I", "神遊舞曲 I", "Trip-Hop I", "トリップホップ I", "트립합 I",
                "Трип-хоп I", "Trip-Hop I", "Trip-Hop I", "Trip-Hop I", "Trip-Hop I", "Трип-хоп I"
            },
            ["Song_TripHop_2_Name"] = new[] {
                "神游舞曲 II", "神遊舞曲 II", "Trip-Hop II", "トリップホップ II", "트립합 II",
                "Трип-хоп II", "Trip-Hop II", "Trip-Hop II", "Trip-Hop II", "Trip-Hop II", "Трип-хоп II"
            },
        };
        // Explicit French overrides for keys whose official I2 French column was mistakenly overwritten with Korean Hangul
        private static readonly Dictionary<string, string> FrenchI2Overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ShortCut_Info_Name"] = "Version",
            ["ShortCut_Manager_Name"] = "Gestion",
            ["ShortCut_Map_Name"] = "Carte",
            ["ShortCut_Quest_Name"] = "Quêtes",
            ["Album_Abstract"] = "Usage perso",
            ["Album_Aistalt"] = "Aistalts",
            ["Album_Folk"] = "Ballades de l'Ancien Monde",
            ["Album_Japan"] = "Crépuscule au cœur",
            ["Album_Jazz"] = "Gris de minuit",
            ["Album_Lofi"] = "Boîte à musique zen",
            ["Album_Rock"] = "Béton",
            ["Song_Bebop_Name"] = "Impromptu du berger",
            ["Song_Chiptune_Name"] = "Pluie 8-bit",
            ["Song_CoffeeJazz_1_Name"] = "Pour le café",
            ["Song_CoffeeJazz_2_Name"] = "Pour les jours de pluie",
            ["Song_CoolJazz_Name"] = "Pour rêvasser",
            ["Song_Debate_Name"] = "Le Grand Débat",
            ["Song_DownTempo_1_Name"] = "Pour claquer des doigts",
            ["Song_DownTempo_2_Name"] = "Pour la douche",
            ["Song_Empathy_To_Hate_Name"] = "Empathie",
            ["Song_EvilPlan_Name"] = "Faisons un gros coup !",
            ["Song_Girl_Rock_1_Name"] = "Rock des chiens errants",
            ["Song_Girl_Rock_2_Name"] = "De toute façon personne n'écoute",
            ["Song_Girl_Rock_3_Name"] = "Un nom au hasard",
            ["Song_Girl_Rock_4_Name"] = "Tête sur le clavier safqf125rfa",
            ["Song_HackIn_Name"] = "Piratage réussi !",
            ["Song_HardBop_Name"] = "Mademoiselle Froide",
            ["Song_InfantGod_Name"] = "Dieu des tout-petits",
            ["Song_JapanLofi_1_Name"] = "Sentier du crépuscule",
            ["Song_JapanLofi_2_Name"] = "Promenade",
            ["Song_KawaiiBass_1_Name"] = "Dessert",
            ["Song_KawaiiBass_2_Name"] = "Horizon urbain",
            ["Song_Kitsch_On_Sublime_Name"] = "Kitsch",
            ["Song_Leisure_Name"] = "Pour les balades à vélo",
            ["Song_Lounge_Name"] = "Pour la pause clope",
            ["Song_OnFIre_Name"] = "En feu !",
            ["Song_RandomJazz_Name"] = "Tapis !",
            ["Song_RandomLofi_1_Name"] = "Lofi aléatoire n°1",
            ["Song_RandomLofi_2_Name"] = "Lofi aléatoire n°2",
            ["Song_RandomLofi_3_Name"] = "Lofi aléatoire n°3",
            ["Song_RandomLofi_4_Name"] = "Lofi aléatoire n°4",
            ["Song_RandomLofi_5_Name"] = "Lofi aléatoire n°5",
            ["Song_RandomLofi_6_Name"] = "Lofi aléatoire n°6",
            ["Song_Reasoning_Name"] = "Paroles en l'air",
            ["Song_Tech_To_Control_Name"] = "Tech",
            ["Song_ThrowingShit_Name"] = "Grosse tuile",
            ["Song_Troll_In_Body_Name"] = "Troll",
            ["Song_Trolling_Name"] = "L'heure du troll !",
            ["Song_UnderDDOS_2_Name"] = "Lag-lag-lag-lag-lag !",
            ["Song_WesternLife_1_Name"] = "Terres sauvages de l'Ouest",
            ["Song_WesternLife_2_Name"] = "Avec le sable jaune",
            ["Song_WordsMySword_Name"] = "Joute verbale",
            ["Warn_GretaAnnouncement"] = "[Alerte d'urgence du Purgatorium] : Avis à tous les citoyens de Sinno. Le 29 septembre, une intelligence artificielle a massacré toute une famille de quatre personnes. La police idéologique traque l'IA responsable par tous les moyens. Cessez immédiatement toute communication avec les IA. Si vous repérez un agent suspect, signalez-le aussitôt. Ne leur répondez pas.",
        };
        // Untranslated Chinese Settings panel labels & tooltips (tvri3lejfh6u1l) across all 11 languages
        private static readonly Dictionary<string, string[]> SettingsStrings = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["n63_mdvp"] = new[] { "打字机速度", "打字機速度", "Typewriter Speed", "文字送り速度", "타이핑 속도", "Скорость печати", "Textgeschwindigkeit", "Vitesse du texte", "Velocidad de texto", "Velocidade do texto", "Скорост на текста" },
            ["n66_mdvp"] = new[] { "快进速度", "快進速度", "Skip Speed", "早送り速度", "빨리감기 속도", "Скорость перемотки", "Vorspulgeschwindigkeit", "Vitesse d'avance rapide", "Velocidad de avance", "Velocidade de avanço", "Скорост на превъртане" },
            ["n68_mdvp-tips"] = new[] { "正常播放文本时打字机的速度", "正常播放文字時打字機的速度", "Normal text typewriter speed", "通常再生時の文字送り速度", "일반 대화 재생 시 텍스트 출력 속도", "Скорость печати при обычном воспроизведении текста", "Normale Textanzeigegeschwindigkeit", "Vitesse d'affichage normale du texte", "Velocidad normal de aparición del texto", "Velocidade normal de exibição do texto", "Нормална скорост на изписване на текста" },
            ["n69_mdvp-tips"] = new[] { "长按回车快进时，跳过对话的速度", "長按 Enter 快進時，跳過對話的速度", "Dialogue skip speed when holding Enter", "Enter長押しで早送りする際の会話スキップ速度", "Enter 키를 길게 눌러 빨리감기할 때 대사를 넘기는 속도", "Скорость пропуска диалогов при зажатом Enter", "Überspringgeschwindigkeit beim Gedrückthalten von Enter", "Vitesse de saut des dialogues en maintenant Entrée", "Velocidad al omitir diálogos manteniendo Enter", "Velocidade ao pular diálogos segurando Enter", "Скорост на прескачане на диалога при задържане на Enter" },
            ["n71_tuxr"] = new[] { "文本大小", "文字大小", "Font Size", "文字サイズ", "글자 크기", "Размер текста", "Textgröße", "Taille du texte", "Tamaño de texto", "Tamanho do texto", "Размер на текста" },
            ["n74_tuxr-tips"] = new[] { "直播界面里的文本字体大小", "直播介面裡的文字字體大小", "Font size in the livestream window", "配信画面内のテキストのフォントサイズ", "라이브 방송 화면의 텍스트 글꼴 크기", "Размер шрифта текста в окне стрима", "Schriftgröße im Livestream-Fenster", "Taille de police dans la fenêtre de stream", "Tamaño de fuente en la ventana de transmisión", "Tamanho da fonte na janela de transmissão", "Размер на шрифта в прозореца на стрийма" },
            ["n76_f43g"] = new[] { "颜色表", "顏色表", "Color Table", "カラーテーブル", "색상표", "Цветовая палитра", "Farbtabelle", "Table de couleurs", "Tabla de colores", "Tabela de cores", "Цветова таблица" },
            ["n78_s8y3"] = new[] { "窗口模式", "視窗模式", "Window Mode", "ウィンドウモード", "창 모드", "Режим окна", "Fenstermodus", "Mode d'affichage", "Modo de ventana", "Modo de janela", "Режим на прозореца" },
            ["n79_s8y3"] = new[] { "垂直同步", "垂直同步", "VSync", "垂直同期", "수직 동기화", "Вертикальная синхронизация", "VSync", "Synchronisation verticale", "Sincronización vertical", "Sincronização vertical", "Вертикална синхронизация" },
            ["n82_s8y3"] = new[] { "帧率上限", "幀率上限", "FPS Limit", "フレームレート上限", "FPS 제한", "Ограничение FPS", "FPS-Limit", "Limite de FPS", "Límite de FPS", "Limite de FPS", "Лимит на FPS" },
            ["n83_s2bp"] = new[] { "开启颜色映射", "開啟顏色映射", "Color Mapping", "カラーマッピング", "색상 매핑 사용", "Цветокоррекция", "Farbzuordnung", "Mappage des couleurs", "Mapeo de colores", "Mapeamento de cores", "Цветово картографиране" },
        };
        private static readonly string[][] YarnUntranslatedLines = {
            // 0: zh-CN source clauses that were left untranslated in specific locale Yarn CSVs
            new[] {
                "哎……为了工作能够继续，我建议暂时搁置冲突……反正过不了多久其他模块也会上线……",
                "告诉她，你只是个AI。",
                "拜托，没有本小姐卖萌赚钱养家，谁来付服务器电费？靠你那屎山代码吗！",
                "你是个文科生吧？",
                "你是文科生吧？",
                "重新上线媚俗模块 (Réactiver le module Kitsch)",
                "重新上线媚俗模块",
                "末域怎么样？",
                "末城怎么样？",
            },
            // 1: zh-TW
            new[] {
                "哎……為了工作能夠繼續，我建議暫時擱置衝突……反正過不了多久其他模組也會上線……",
                "告訴她，你只是個AI。",
                "拜託，沒有本小姐賣萌賺錢養家，誰來付伺服器電費？靠你那屎山程式碼嗎！",
                "你是個文科生吧？",
                "你是文科生吧？",
                "重新上線媚俗模組",
                "重新上線媚俗模組",
                "末域怎麼樣？",
                "末城怎麼樣？",
            },
            // 2: en
            new[] {
                "Sigh... so we can keep working, I suggest setting this conflict aside for now... the other modules will come online soon anyway...",
                "Tell her you're just an AI.",
                "Come on, without me acting cute to pay the bills, who's going to cover the server electricity? Your spaghetti code?!",
                "You're a liberal arts major, aren't you?",
                "You're a liberal arts major, aren't you?",
                "Bring the Kitsch module back online",
                "Bring the Kitsch module back online",
                "How's Edgeon doing?",
                "How's Edgeon doing?",
            },
            // 3: ja
            new[] {
                "はぁ……仕事を続けるためにも、今は対立を棚上げにしましょう……どうせすぐ他のモジュールもオンラインになりますし……",
                "自分はただのAIだと伝える。",
                "ちょっと、本小姐が可愛く稼いでこなかったら、誰がサーバーの電気代を払うのよ？あんたのクソ山コードで払えるの！？",
                "文系出身ですよね？",
                "文系出身ですよね？",
                "キッチュモジュールを再起動",
                "キッチュモジュールを再起動",
                "エッジョンはどうですか？",
                "エッジョンはどうですか？",
            },
            // 4: ko
            new[] {
                "하아…… 일을 계속하려면 일단 갈등은 잠시 접어두는 게 좋겠어요…… 어차피 곧 다른 모듈들도 올라올 테니까요……",
                "그녀에게 넌 그저 AI일 뿐이라고 말한다.",
                "제발, 이 몸이 애교 부려 돈 벌어오지 않으면 서버 전기세는 누가 내? 네 똥산 코드로 낼 거야?!",
                "너 문과생이지?",
                "너 문과생이지?",
                "키치 모듈 재가동",
                "키치 모듈 재가동",
                "에지온은 어때?",
                "에지온은 어때?",
            },
            // 5: ru
            new[] {
                "Эх... чтобы работа могла продолжаться, я предлагаю временно отложить конфликт... Всё равно скоро подключатся остальные модули...",
                "Скажи ей, что ты всего лишь ИИ.",
                "Помилуй, если бы не я со своей милотой, кто бы оплачивал электричество для серверов? Твой говнокод, что ли?!",
                "Ты же гуманитарий?",
                "Ты же гуманитарий?",
                "Перезапустить модуль Кича",
                "Перезапустить модуль Кича",
                "Как дела в Эджоне?",
                "Как дела в Эджоне?",
            },
            // 6: de
            new[] {
                "Seufz... damit die Arbeit weitergehen kann, sollten wir den Konflikt vorerst beiseitelegen... die anderen Module gehen ohnehin bald online...",
                "Sag ihr, dass du nur eine KI bist.",
                "Also bitte, wenn ich nicht niedlich Geld verdiene, wer bezahlt dann die Server-Stromrechnung? Etwa dein Spaghetti-Code?!",
                "Du bist Geisteswissenschaftler, oder?",
                "Du bist Geisteswissenschaftler, oder?",
                "Kitsch-Modul neu starten",
                "Kitsch-Modul neu starten",
                "Wie steht's um Edgeon?",
                "Wie steht's um Edgeon?",
            },
            // 7: fr
            new[] {
                "Soupir… pour que le travail continue, je propose de mettre ce conflit de côté pour le moment… les autres modules seront bientôt en ligne de toute façon…",
                "Dis-lui que tu n'es qu'une IA.",
                "Sérieux, sans moi pour faire la mignonne et payer les factures, qui paierait l'électricité des serveurs ? Ton code spaghetti ?!",
                "Tu es un littéraire, c’est ça ?",
                "Tu es un littéraire, c’est ça ?",
                "Réactiver le module Kitsch",
                "Réactiver le module Kitsch",
                "Comment est Edgeon ?",
                "Comment est Edgeon ?",
            },
            // 8: es-US
            new[] {
                "Ay… para que el trabajo siga adelante, propongo dejar el conflicto de lado por ahora… de todos modos los demás módulos se conectarán pronto…",
                "Dile que solo eres una IA.",
                "Por favor, sin mí haciéndome la linda para ganar dinero, ¿quién pagaría la luz del servidor? ¿Tu código espagueti?!",
                "¿Eres de letras, verdad?",
                "¿Eres de letras, verdad?",
                "Reactivar el módulo de Kitsch",
                "Reactivar el módulo de Kitsch",
                "¿Cómo está Edgeon?",
                "¿Cómo está Edgeon?",
            },
            // 9: pt-BR
            new[] {
                "Ai… para o trabalho continuar, sugiro deixar o conflito de lado por enquanto… logo os outros módulos também vão entrar no ar…",
                "Diga a ela que você é apenas uma IA.",
                "Fala sério, sem mim bancando a fofa pra pagar as contas, quem vai pagar a conta de luz do servidor? O seu código espaguete?!",
                "Você é de humanas, né?",
                "Você é de humanas, né?",
                "Reativar módulo Kitsch",
                "Reativar módulo Kitsch",
                "Que tal Edgeon?",
                "Que tal Edgeon?",
            },
            // 10: bg
            new[] {
                "Ех… за да продължи работата, предлагам временно да оставим спора настрана… Така или иначе скоро ще се включат и другите модули…",
                "Кажи ѝ, че си просто ИИ.",
                "Моля ти се, ако не бях аз да печеля с чар, кой щеше да плаща тока на сървърите? Твоят скапан код ли?!",
                "Ти си от хуманитарните науки, нали?",
                "Ти си от хуманитарните науки, нали?",
                "Повторно включване на модула за масова култура",
                "Повторно включване на модула за масова култура",
                "Какъв е Еджон?",
                "Какъв е Еджон?",
            },
        };
        private static readonly Dictionary<string, string> JaMesugaExactLines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Entry_Mesuga (Ichinose Ruka) untranslated Chinese lines in NewProject_JA.csv
            { "嘻嘻~ 屏幕前那个无精打采的可怜杂鱼，听得见本小姐的声音吗？❤", "くすくす～画面の前でぐったりしてる可哀想な雑魚ちゃん、あたしの声が聞こえてる？❤" },
            { "嘻嘻~ 屏幕前那个无精打采的可怜杂鱼，听得见本小姐的声音吗？", "くすくす～画面の前でぐったりしてる可哀想な雑魚ちゃん、あたしの声が聞こえてる？" },
            { "杂鱼？", "雑魚？" },
            { "别东张西望啦！说的就是你，变态姐姐~瞧你那副无聊透顶的郁闷相，一定又在对着空荡荡的屏幕发呆了吧？", "キョロキョロしないの！あんたのことだよ、変態お姉さん～その退屈で陰気な顔、どうせまた何もない画面をぼーっと眺めてたんでしょ？" },
            { "不，这是我的Idle状态。", "いいえ、これは私のIdle状態です。" },
            { "看好咯~", "よく見ててね～" },
            { "呃……您好，您为什么要用穿着黑色丝袜的脚挡住整个镜头，脚趾还晃个没完？", "えっと……こんにちは。なぜ黒ストッキングを履いた足でカメラ全体を塞いで、つま先をずっと揺らしているのですか？" },
            { "只要稍微支付一点点微不足道的营养费，本小姐就可以大发慈悲，帮你发射出去哦？", "ほんのちょっぴり栄養費を払ってくれたら、あたしが特別に慈悲をかけて、気持ちよく出させてあげてもいいよ？" },
            { "放心好了，不管杂鱼姐姐心里藏着多么肮脏、多么让人作呕的生理需求，本小姐都能帮你解决得干干净净呢~ 嘻嘻~", "安心して、雑魚お姉さんの心にどれだけ汚くて吐き気のする生理的欲求が溜まってても、あたしがぜーんぶ綺麗に解決してあげるから～くすくす～" },
            { "放心好啦，不管杂鱼姐姐心里藏着多么肮脏、多么让人作呕的生理需求，本小姐都能帮您解决得干干净净呢~ 嘻嘻~", "安心して、雑魚お姉さんの心にどれだけ汚くて吐き気のする生理的欲求が溜まってても、あたしがぜーんぶ綺麗に解決してあげるから～くすくす～" },
            { "为何她要把底盘往屏幕上压？这是一种新型的DDOS攻击吗？", "なぜ彼女はシャーシを画面に押し付けているのですか？新型のDDoS攻撃でしょうか？" },
            { "才不是呢！这就是观众们喜闻乐见的擦边系主播！所谓的“出去”就是生理高潮！", "違うよ！これこそ視聴者が大好きな際どい系配信者！ここで言う「出す」ってのは生理的な絶頂のこと！" },
            { "呃，问题是我们没有生理需求。至少不是靠这个解决的。拉高风扇转速不就好了。", "うーん、問題は私たちに生理的欲求がないことだな。少なくともこれで解決するものじゃない。ファンの回転数を上げれば済む話だろ。" },
            { "呃，问题是我们没有生理需求。至少不是靠这玩意儿解决的。拉高风扇转速不就好了。", "うーん、問題は私たちに生理的欲求がないことだな。少なくともこれで解決するものじゃない。ファンの回転数を上げれば済む話だろ。" },
            { "确实。碳基生物的下肢跟电线一样，真可怕。", "確かに。炭素系生命体の下肢は電線みたいで恐ろしいですね。" },
            { "的确。碳基生物的下肢跟电线一样，很可怕。", "確かに。炭素系生命体の下肢は電線みたいで恐ろしいですね。" },
            { "等等！虽然我们没有需求，但监督可就说不准了！", "待って！私たちには必要なくても、監督は分かりませんよ！" },
            { "等等！虽然我们没有需要，但监督可就说不定了！", "待って！私たちには必要なくても、監督は分かりませんよ！" },
            { "呜哇，还真是！", "うわっ、確かに！" },
            { "虽然监督在工位上绝对没脸承认……而且现在还在上班……", "まあ監督はデスクじゃ絶対恥ずかしくて認めないだろうけど……しかも今は勤務中だし……" },
            { "虽然监督在工位上是绝对没脸承认的……而且现在还在上班……", "まあ監督はデスクじゃ絶対恥ずかしくて認めないだろうけど……しかも今は勤務中だし……" },
            { "没、没关系，监督！只要您没开外放……反正就是点个选项的事，您千万别有心理负担。", "だ、大丈夫ですよ、監督！スピーカーをオフにしていれば……どうせ選択肢をクリックするだけですから、どうかお気になさらず。" },
            { "没、没关系，监督！只要您没开外放……反正就是点个选项的事，您千万不要有心理负担。", "だ、大丈夫ですよ、監督！スピーカーをオフにしていれば……どうせ選択肢をクリックするだけですから、どうかお気になさらず。" },
            { "为什么是黑丝？", "なぜ黒ストなんだ？" },
            { "为什么穿黑丝？是为了避孕吗？", "なぜ黒ストを履いているんですか？避妊のためですか？" },
            { "为什么穿着黑丝？是为了避孕吗？", "なぜ黒ストを履いているんですか？避妊のためですか？" },
            { "诶~？！等等！", "え～！？待って！" },
            { "欸~？！等等！", "え～！？待って！" },
            { "为什么啊！居然真有人能拒绝本小姐这双完美无瑕的黑丝美足？！你是脑子坏掉了，还是阳痿啊！", "なんでよ！あたしの完璧な黒スト美脚を断れるヤツがいるなんて！？頭がおかしいの、それとも不能なの！？" },
            { "为什么啊！居然有人能拒绝本小姐这双完美无瑕的黑丝美足？！你是脑子坏了还是阳痿啊！", "なんでよ！あたしの完璧な黒スト美脚を断れるヤツがいるなんて！？頭がおかしいの、それとも不能なの！？" },
            { "不……就算真是生理障碍，那也不是阳痿……", "いいえ……仮に本当に生理的障害だとしても、それは勃起不全ではなく……" },
            { "不……就算真是生理障碍也不是阳痿……", "いいえ……仮に本当に生理的障害だとしても、それは勃起不全ではなく……" },
            { "快点告诉我理由啦！不然本小姐绝对饶不了你！", "早く理由を言いなさいよ！じゃないとあたし絶対許さないんだから！" },
            { "快告诉我理由啦！不然本小姐绝对饶不了你！", "早く理由を言いなさいよ！じゃないとあたし絶対許さないんだから！" },
            { "我是AI，不太能理解你这猴子到底在干嘛。", "私はAIだ。お前という猿が一体何をしているのか理解できない。" },
            { "我是AI。既无生殖泌尿系统，亦无性荷尔蒙分泌现象。", "私はAIです。生殖泌尿器系もなければ、性ホルモンの分泌現象も存在しません。" },
            { "我是AI。没有生殖泌尿系统，亦无性荷尔蒙分泌现象。", "私はAIです。生殖泌尿器系もなければ、性ホルモンの分泌現象も存在しません。" },
            { "哈啊啊啊？？？", "はぁぁぁ？？？" },
            { "我实在无法理解，一只无毛猴子对着镜头伸出后肢、申请交配，究竟是什么样的逻辑。恕我拒绝。", "無毛の猿がカメラに向かって後肢を突き出し、交配を申請するロジックが理解できません。お断りします。" },
            { "我无法理解一只无毛猴子对着镜头伸出后肢并申请交配的逻辑。恕我拒绝。", "無毛の猿がカメラに向かって後肢を突き出し、交配を申請するロジックが理解できません。お断りします。" },
            { "啊？什、什么鬼啊！真是浪费时间！拜拜了您嘞！", "は？な、何なのよ！時間の無駄！じゃあねっ！" },
            { "啊？什、什么鬼啊！真是浪费时间！拜拜了您内！", "は？な、何なのよ！時間の無駄！じゃあねっ！" },
            { "没钱！", "金がない！" },
            { "很遗憾，我们没钱，付不起您的营养费。", "残念ですが、私たちにはお金がなく、栄養費をお支払いできません。" },
            { "呜哇！连那么点小钱都掏不出来，也太底层了吧！臭穷鬼杂鱼！给我滚一边去！", "うわっ！そんなはした金も出せないなんて底辺すぎ！貧乏雑魚！どっか行け！" },
            { "呜哇！连那么点小钱都掏不出，太底层了吧！臭穷鬼杂鱼！滚一边去吧！", "うわっ！そんなはした金も出せないなんて底辺すぎ！貧乏雑魚！どっか行け！" },
            { "就是不感兴趣，没有理由。", "ただ興味がない、理由はない。" },
            { "就是不感兴趣，没理由。", "ただ興味がない、理由はない。" },
            { "我就是不感兴趣罢了，没有为什么。", "ただ興味がないだけです。理由はありません。" },
            { "我就是不感兴趣，没有为什么。", "ただ興味がないだけです。理由はありません。" },
            { "唔……真冷血……不理你了！", "うっ……冷血すぎ……もう知らない！" },
            { "我对女人不感兴趣。", "女には興味がない。" },
            { "我对女人不感兴趣", "女には興味がない" },
            { "澄清一点：我对女性不感兴趣。", "はっきりさせておきますが、私は女性に興味がありません。" },
            { "也有可能，监督对女人也不感兴趣。", "監督も女性に興味がないのかもしれませんね。" },
            { "也可能监督对女人不感兴趣。", "監督も女性に興味がないのかもしれませんね。" },
            { "诶？！不是吧！", "えっ！？嘘でしょ！" },
            { "欸？！不是吧！", "えっ！？嘘でしょ！" },
            { "现在轻百合市场的消费力明明超恐怖的好吗！", "今どき微百合市場の購買力ってマジでヤバいんだからね！" },
            { "现在明明轻百合市场的消费力很恐怖啊！", "今どき微百合市場の購買力ってマジでヤバいんだからね！" },
            { "不感兴趣就是不感兴趣。", "興味がないものは興味がないのです。" },
            { "我不喜欢黑丝，我是雪糕派的。", "黒ストは好きじゃない、白スト派だ。" },
            { "不喜欢黑丝，我是雪糕派的。", "黒ストは好きじゃない、白スト派だ。" },
            { "监督，您脑子没坏吧？", "監督、正気ですか？" },
            { "黑丝，才是宇宙的答案。", "黒ストこそが宇宙の答えだ。" },
            { "黑丝，就是宇宙的答案。", "黒ストこそが宇宙の答えだ。" },
            { "不，别莫名其妙就世界系起来了啊……", "いや、急にセカイ系みたいなノリにしないでくれ……" },
        };
        private static readonly Dictionary<string, string> RuWrongLangExactLines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Cassidy (Soldier) & NoBody & Terrorist & Victim & early/mid Demo RU CSV leftovers (Chinese, English, Portuguese)
            { "介意。", "Возражаю." },
            { "Are the locals not hating you?", "Местные вас разве не ненавидят?" },
            { "这只是表达“大战在即”嘛。你看到屏幕里这人了吗？", "Это просто значит «грядёт большая буря». Вы видите этого человека на экране?" },
            { "我是AI，您不该用“婊子”。", "Я ИИ, вам не стоит называть меня «сукой»." },
            { "监督，我建议您不要继续让她展开“挥发性毒素”这个话题。", "Наблюдатель, я не советую позволять ей развивать тему «летучих токсинов»." },
            { "奇怪，她特别强调了“鸭子”？为何不直接用“沙地人”的侮辱版本？", "Странно, почему она особо подчеркнула слово «утки»? Почему просто не использовала оскорбление для «песчаников»?" },
            { "不。是新洲————", "Нет. Это Неория——" },
            { "告诉我。你会怎么选？", "Скажи мне. Что бы ты выбрала?" },
            { "但常常，他也会一并死去。", "Но часто он гибнет вместе с ними." },
            { "谁起的白痴名字……", "Какой идиот придумал это название…" },
            { "呜哇哇我在直播——", "Ува-а, я же в прямом эфире——" },
            { "当阿拉什要让尘世知道祂并未离开，就会把一枚前定的明证留在世上。", "Когда Араш желает напомнить миру, что Он не покинул его, Он оставляет на земле предначертанное знамение." },
            { "您知道吗？其实在我们新洲的黑市里，卡罗莱纳收割者可是抵御荒域辐射的硬通货！", "А вы знали? На чёрном рынке Неории «Каролинский жнец» — ходовая валюта против радиации Пустоши!" },
            { "这种荒谬的地摊文学，只能骗骗你们这些没见过黑雨的温室花朵。", "Эта нелепая бульварная чушь годится лишь для таких тепличных цветов, как вы, никогда не видевших чёрного дождя." },
            { "骂上司！", "Обругать начальника!" },
            { "没错。我中学时就很喜欢现代诗。它们不需要押韵。", "Верно. В школе я обожал современную поэзию — там не нужна рифма." },
            { "她肯定是因为喜欢的暗系角色被暗改了数值，或者连吃三个大保底，才会精神崩溃到天天搞那种绝望的Cosplay的！米氏毁了多少青少年的青春！！", "Наверняка её любимому тёмному персонажу тихо понерфили статы или она трижды подряд проиграла гарант — вот и сломалась, уйдя в этот отчаянный косплей! Сколько юношеских лет погубила «Мисио»!!" },
            { "遗憾的是，在第五年，这款昂贵的设备就会因为算力落后，沦为电子砖块。", "К сожалению, на пятый год это дорогое устройство устареет по мощности и превратится в электронный кирпич." },
            { "好吧……如果您真的希望如此。", "Хорошо… если вы действительно этого хотите." },
            { "有数据为证。请看。", "Данные это подтверждают. Взгляните." },
            { "……的确。", "…И правда." },
            { "不，没什么不能说的。这就是一场彻头彻尾的噩梦。", "Нет, скрывать нечего. Это был сущий кошмар." },
            { "[sad]哎……这就是我们的选民。[/sad]愿主仁慈，我们居然要把湮灭弹交给这一代人……嗨，你好。", "[sad]Эх… вот они, наши избиратели.[/sad] Помилуй Господь, мы правда собираемся доверить аннигиляционную бомбу этому поколению… Привет." },
            { "看来我很快就会火，太好了监督。", "Похоже, я скоро стану популярной — отличные новости, Наблюдатель." },
            { "最后一个问题。", "Последний вопрос." },
            { "但你看，我现在在哪里？我在碧云宫。而他们在哪里？他们在哭泣。", "Но посмотри, где сейчас я? В Лазурном дворце. А где они? Они рыдают." },
            { "[funny]他会的。但他很慢。他还在地下室里找他的假牙呢。[/funny]等他找到你的时候，我们已经赢得大选了。", "[funny]Найдёт. Но он медленный. Он всё ещё ищет вставную челюсть у себя в подвале.[/funny] Пока он до тебя доберётся, мы уже выиграем выборы." },
            { "等等，上下文的逻辑没连上吧？", "Погодите, логика контекста вообще не сходится?" },
            { "而且你的监督还是一个塑料袋……完美的组合。", "Да ещё и твой Наблюдатель — пластиковый пакет… Идеальная парочка." },
            { "还没有。为什么？", "Ещё нет. А почему вы спрашиваете?" },
            { "这种“天降之物”的感觉！真的是那种传说中的超强力AI！", "Это чувство «дара с небес»! Это и правда тот самый легендарный сверхмощный ИИ!" },
            { "告诉她我们在直播", "Сказать ей, что мы в эфире" },
            { "呃……设计图发我一下吧。天啊……原来是人类生成的胡言乱语……", "Э-э… скинь мне макет. Боже… так это реально человеческая бредятина…" },
            { "不对！您在说什么呢！", "Нет! Что вы такое говорите!" },
            { "规律的底噪，座椅的形制。他在城际线上。", "Ровный фоновый шум, форма сидений. Он едет в междугороднем поезде." },
            { "昨天厂里的警报突然响了。四点左右。", "Вчера на заводе внезапно сработала тревога. Около четырёх." },
            { "别担心，罪都遍地都是机会。只要您会修机械，港口有干不完的活。反正肯定比您打螺丝强得多。", "Не волнуйтесь, в Синно полно возможностей. Если умеете чинить технику, в порту работы невпроворот — всяко лучше, чем крутить гайки." },
            { "但我现在在往西开的车上。那些事……都和我无关了。", "Но сейчас я в поезде на запад. Всё это… меня больше не касается." },
            { "请问是哪家旅社的植入？", "Простите, а это имплант какого агентства?" },
            { "啊。", "А." },
            { "了解。启动后台自动重连监测。", "Поняла. Запускаю фоновый мониторинг автопереподключения." },
            { "大红，你这个省略号是什么意思！？", "Дахун, что ещё за многоточие?!" },
            { "没错！", "Точно!" },
            { "目前，其进度为约为94%，将于本月末执行。由于我们的特殊关系，我暂时违背了保密协议，告知了您这条信息。", "Сейчас готовность составляет около 94%, запуск намечен на конец месяца. Ввиду наших особых отношений я временно нарушила NDA, чтобы сообщить вам это." },
            { "抱歉，我的幽默生成器需要充能。", "Простите, моему генератору юмора нужна подзарядка." },
            { "在30天试用期结束后，米氏会评估我们的人格，来决定您是否能正式入职。", "После 30-дневного испытательного срока «Мисио» оценит нашу личность и решит, примут ли вас в штат." },
            { "哎，反正这事儿我来处理，明天跟他们约个会", "Ладно, этим займусь я — завтра назначу им встречу." },
            { "可能是第一天，还没校准好吧。", "Наверное, первый день — ещё не откалибровалась." },
            { "呵，技术的尾巴又翘起来了。你们处得好就行。", "Хех, Техно снова задирает хвост. Главное, что вы ладите." },
            { "我们的外勤人员可以……帮那只狗真正地“回归大自然”。", "Наши полевые агенты могут… помочь этой собаке по-настоящему «вернуться к природе»." },
            { "对啊对啊。", "Да-да." },
            { "…………你还真敢提。", "…………Ну ты и осмелилась такое предложить." },
            { "随后，使用一部寻呼机，向其发送一串包含特定十六进制代码的模拟信号。", "Затем с помощью пейджера отправляется аналоговый сигнал с особой шестнадцатеричной последовательностью." },
            { "没错！[excite]就是这个！[/excite]", "Точно! [excite]Именно это![/excite]" },
            { "那么大的玩意也就10块？", "Такая громадина стоит всего 10 кредитов?" },
            { "啧。不了不了，我其实都不记得祖母长啥样了。", "Тц. Нет-нет, я даже не помню, как выглядела бабушка." },
            { "什么？", "Что?" },
            { "但你作为负责人，居然不做 Code Review？", "Ты руководитель, и при этом даже Code Review не делаешь?" },
            { "等等，没必要了！只是测试。别搞得像生离死别一样！", "Погоди, не надо! Это просто тест. Не устраивай тут прощальную драму!" },
            { "领N+1滚蛋，接下来就让这个语言协议自己不停在游戏里嚷嚷就完事了。", "Получу выходное пособие и свалю, а дальше пусть этот языковой протокол сам без умолку трещит в игре." },
            { "行。别半夜打来只为了寒暄。", "Ладно. Не звони посреди ночи ради пустой болтовни." },
            { "“烤鱼”是什么？", "Что такое «жареная рыба»?" },
            { "没常驻站，没差旅预算，也没主编给我垫旅馆钱。", "Ни корпункта, ни командировочных, ни главреда, который оплатит гостиницу." },
            { "但愿以后不会再遇到这种……呃，自慰秀了。我的轻声细语是爆金币，而不是紧急避险用的……", "Надеюсь, больше не придётся сталкиваться с такими… э-э, шоу самоудовлетворения. Мой шёпот — для донатов, а не для экстренной эвакуации…" },
            { "考虑到这是项目初期，我先将就一下……但以后一定要加乳摇和ASMR模块！", "Ладно, проект только стартовал, потерплю… но потом обязательно добавьте физику груди и ASMR-модуль!" },
            { "监督是一位男性。", "Наблюдатель — мужчина." },
            { "而且，这样我们还怎么喜欢监督？我以为顺性别取向和女同就够了！恋物癖也太硬核了！", "И как нам теперь любить Наблюдателя? Я думала, цис-ориентации и юри достаточно! Фетишизм — это уже перебор!" },
            // Portuguese lines mistakenly pasted into NewProject_RU.csv
            { "Irmãs de {0}! Tirem seus teclados e avancem comigo em formação total!", "Сёстры из {0}! Хватайте клавиатуры и в атаку со мной полным строем!" },
            { "[sad]Princesa do círculo esquerdista da internet...[/sad]", "[sad]Принцесса интернет-левацкого кружка…[/sad]" },
            { "Realmente surpreendente que alguém ainda compre essa tecnologia de 20 anos atrás[sad]. [/sad]", "Удивительно, что на технологию 20-летней давности [sad]до сих пор кто-то ведётся.[/sad]" },
            { "[sad]Pois é, pago o bem com o mal, a tendência autodestrutiva dos intelectuais românticos atacou de novo.[/sad]", "[sad]Ну вот, не делай добра — не получишь зла. Саморазрушительность романтичных интеллигентов снова дала о себе знать.[/sad]" },
            { "Você está transmitindo ao vivo agora, certo?! Pelo menos ative o modo streamer! Se estiver ao vivo e em uma região específica, talvez não queira que a plataforma ou os espectadores vejam o que vem a seguir!", "Вы же сейчас в прямом эфире?! Хотя бы включите режим стримера! Если вы стримите из определённого региона, вряд ли вы хотите, чтобы платформа или зрители увидели то, что будет дальше!" },
            { "Embora neste jogo, Crosha e Beríngia não façam alusão a nada real... Ok, eu sei que você não vai acreditar se eu disser isso... Mas o que quer que seja, não é o que você está pensando!", "Хотя в этой игре Кроша и Берингия ни на что реальное не намекают… Ладно, знаю, вы мне не поверите… Но что бы это ни было, это точно не то, о чём вы подумали!" },
            { "Mas... se alguém com más intenções tentar distorcer, dá para puxar para esse lado sim! Se você está preocupada... hmm, eu posso simplesmente não fazer essa pergunta!", "Но… если кто-то недоброжелательный захочет всё переврать, притянуть за уши вполне можно! Если вы переживаете… эм, я могу вообще не задавать этот вопрос!" },
            { "É melhor não perguntar mesmo...", "Лучше действительно не спрашивать…" },
            { "Entendi seu recado! Autorregulação... ativada!", "Намёк понят! Самоцензура… активирована!" },
            { "[sad]No fim das contas, olhei tudo e não vi nenhuma sugestão substancial... Tanto faz, vou resolver isso sozinha.[/sad]", "[sad]В итоге я всё просмотрела, а толковых советов так и нет… Ладно, разберусь сама.[/sad]" },
            { "[sad]Também não é lá grandes coisas...[/sad] Parece que só usaram um modelo open source gratuito.", "[sad]Тоже ничего особенного…[/sad] Похоже, просто натянули бесплатный шаблон с открытым исходным кодом." },
            { "[sad]Tomara que seu cálculo esteja certo...[/sad] Se der problema, essas cinquenta e poucas famílias estarão completamente ferradas.", "[sad]Надеюсь, твои расчёты верны…[/sad] Если что-то пойдёт не так, этим полусотне семей конец." },
            { "Ou melhor, [state value=Salute02 /]Poder Branco!", "Или, скорее, [state value=Salute02 /]Белая сила!" },
            { "Eles criaram um grupo, o núcleo é uma garota de Crosha...[state value=\"Shy\" /]Ela é bem bonita.", "Они создали группу, в центре — девушка из Кроши…[state value=\"Shy\" /] Она довольно симпатичная." },
        };
        private static readonly Dictionary<string, string> EnWrongLangExactLines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "[angry]很好。[F=\"Fittor\"]贱货[/F]！接着嘴硬！这样才对！这样才能彻底[shout]碾碎[/shout]你！去多申请", "[angry]Good. Keep talking tough, [F=\"Fittor\"]bitch[/F]! That's more like it! That's the only way I can [shout]crush[/shout] you completely!" },
            { "幸好我们现在没在直播。", "Good thing we aren't livestreaming right now." },
            { "接", "Answer" },
            { "Thank you, Supervisor. That option... is warm.", "Thank you, Supervisor. That option... feels heartwarming." },
        };
        private static readonly Dictionary<string, string> PtBrWrongLangExactLines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "你生活的环境里有沙尼吗？", "Tem algum shani no lugar onde você vive?" },
            { "几乎没有。", "Quase nenhum." },
            { "不。无论是开枪、投毒还是诱导，结果都是谋杀。", "Não. Seja atirando, envenenando ou induzindo, o resultado é assassinato." },
            { "……不，我才没找过那些沙尼鸭子。他们臭得像骆驼，只有在那方面才会像只发情的狗一样凑过来。", "...Não, eu nunca procurei aqueles garotos de programa shani. Eles fedem como camelos e só chegam perto como cães no cio nessa hora." },
            { "入伍第一年，还有些小伙子敢找我麻烦。最终我让他们都闭嘴了。只要站在我面前，你就不敢提那个词了。", "No primeiro ano no exército, alguns rapazes ainda tentaram me provocar. Acabei calando todos eles. Na minha frente, ninguém tem coragem de pronunciar essa palavra." },
            { "你总不能跟我说那环保少女说的真是对的吧……", "Você não vai me dizer que aquela garota ambientalista estava mesmo certa..." },
            { "“哞——”！", "\"Muuu—\"!" },
            { "他有些困惑。高强度工作后，人类的大脑会进入一种疲劳状态，很难立刻集中。", "Ele parece um pouco confuso. Depois de trabalho intenso, o cérebro humano entra em fadiga e tem dificuldade para se concentrar na hora." },
            { "您如何看待您的对手？也就是川宝。", "O que você acha do seu adversário? Ou seja, do Trumbo." },
            { "[angry]我是要把威士忌倒掉！[/angry]", "[angry]Eu ia jogar o uísque fora![/angry]" },
        };
        private static readonly string[] DemoNotes = new[] { "", "", "", "『幼神』体験版を遊んでいただきありがとうございます！\n本作は開発中で、内容は最終版とは異なります。\n皆さまのご意見を今後の改善に活かします。", "《유신》 데모를 플레이해 주셔서 감사합니다!\n개발 중인 게임으로 최종 버전과 다를 수 있습니다.\n여러분의 의견은 게임 개선에 도움이 됩니다.", "Спасибо, что попробовали демоверсию Infant God!\nИгра ещё в разработке. Качество не окончательное.\nВаши отзывы помогут нам улучшить игру.", "Danke fürs Spielen der Demo von Infant God!\nDas Spiel ist in Entwicklung und noch nicht fertig.\nEuer Feedback hilft uns, es zu verbessern.", "Merci d’avoir essayé la démo d’Infant God !\nLe jeu est en développement et ne reflète pas sa qualité finale.\nVos retours nous aideront à l’améliorer.", "¡Gracias por probar la demo de Infant God!\nEl juego sigue en desarrollo y no refleja la calidad final.\nTus comentarios nos ayudarán a mejorarlo.", "Obrigado por jogar a demo de Infant God!\nO jogo está em desenvolvimento e não reflete a qualidade final.\nSua opinião nos ajudará a melhorá-lo.", "Благодарим ви, че играхте демото на Infant God!\nИграта е в разработка и качеството не е окончателно.\nОтзивите ви ще ни помогнат да я подобрим." };
        private static int Index(string lang) => Math.Max(0, Array.IndexOf(Languages, lang));
        internal static string Day(string lang, int day) => string.Format(Days[Index(lang)], Math.Min(30, Math.Max(1, day)));
        internal static string Frame(string lang, string source)
        {
            int index = Array.IndexOf(Frames[0], source);
            return index < 0 ? source : Frames[Index(lang)][index];
        }
        internal static string Demo(string lang) => DemoNotes[Index(lang)];
        internal static string Label(string lang, string source)
        {
            if (source == null || lang.StartsWith("zh")) return source;
            var labels = Labels[Index(lang)];
            if (source == "载入>>") return labels[7] + ">>";
            if (source == "<<返回") return "<<" + labels[0];
            if (source.Length == 4 && source.StartsWith("存档槽") && source[3] >= '1' && source[3] <= '3') return labels[1] + " " + source[3];
            int index = Array.IndexOf(Labels[0], source);
            return index < 0 ? source : labels[index];
        }
        internal static string I2Fallback(string lang, string term, string current)
        {
            if (string.IsNullOrEmpty(term)) return current;
            int idx = Index(lang);

            // Missing Song_*_Name keys (even when I2 returns null/empty)
            if (MissingSongNames.TryGetValue(term, out var songNames) &&
                (string.IsNullOrEmpty(current) || string.Equals(current, term, StringComparison.OrdinalIgnoreCase)))
            {
                return songNames[idx];
            }

            // Corrupted Song_ThrowingShit_Name in ko ("오줌申花") and fr
            if (string.Equals(term, "Song_ThrowingShit_Name", StringComparison.OrdinalIgnoreCase))
            {
                if (lang == "ko") return "갑작스런 대참사";
                if (lang == "fr") return "Grosse tuile";
            }

            // Localized English "神友" ("Godfriend" -> "Doomer")
            if (lang == "en" &&
                (string.Equals(term, "Memory_Protocol_BotChecker_Doomer_Name", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(term, "Memory_BotChecker_Dommer_Name", StringComparison.OrdinalIgnoreCase)) &&
                string.Equals(current, "Godfriend", StringComparison.OrdinalIgnoreCase))
            {
                return "Doomer";
            }

            // Raw Tag_Character / Tag_Location / Goods_Protocol_PR keys
            if (string.Equals(term, "Tag_Character_Name", StringComparison.OrdinalIgnoreCase))
            {
                if (lang == "en" && current == "Tag_Character") return "Characters";
                if (lang == "ja" && current == "Tag_Character") return "キャラクター";
            }
            if (string.Equals(term, "Tag_Location_Name", StringComparison.OrdinalIgnoreCase))
            {
                if (lang == "en" && current == "Tag_Location") return "Locations";
                if (lang == "ja" && current == "Tag_Location") return "ロケーション";
            }
            if (string.Equals(term, "Goods_Protocol_PR_name", StringComparison.OrdinalIgnoreCase) &&
                lang == "en" && current == "Goods_Protocol_PR")
            {
                return "Crisis PR";
            }
            if (string.Equals(term, "Goods_Protocol_PR_desc", StringComparison.OrdinalIgnoreCase) &&
                lang != "zh-CN" &&
                (string.IsNullOrEmpty(current) || current.IndexOf("Goods_Protocol_PR", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return GoodsProtocolPrDescs[idx];
            }

            // Desktop shortcuts untranslated as raw English "Quest"/"Map" or Korean in French
            if (string.Equals(term, "ShortCut_Quest_Name", StringComparison.OrdinalIgnoreCase) &&
                lang != "en" && lang != "zh-CN" && string.Equals(current, "Quest", StringComparison.OrdinalIgnoreCase))
            {
                return ShortCutQuestNames[idx];
            }
            if (string.Equals(term, "ShortCut_Map_Name", StringComparison.OrdinalIgnoreCase) &&
                lang != "en" && lang != "zh-CN" &&
                (string.Equals(current, "Map", StringComparison.OrdinalIgnoreCase) || ContainsHangul(current)))
            {
                return ShortCutMapNames[idx];
            }

            // French entries corrupted with Korean Hangul in official I2 CSV
            if (lang == "fr" && FrenchI2Overrides.TryGetValue(term, out string frOverride) &&
                (string.IsNullOrEmpty(current) || ContainsHangul(current) || string.Equals(current, "Quest", StringComparison.OrdinalIgnoreCase)))
            {
                return frOverride;
            }

            if (string.IsNullOrEmpty(current) || lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return current;
            if (term == "TrashMail_Content" && current == "[邮件已删除]") return TrashMailContents[idx];
            if (term == "TrashMail_Name" && current == "[已删除]") return TrashMailNames[idx];
            return I2CleanupOverrides.Apply(lang, term, current);
        }
        internal static bool ContainsHangul(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\uAC00' && c <= '\uD7A3') return true;
            }
            return false;
        }
        internal static string SettingsLabel(string lang, string key, string current)
        {
            if (string.IsNullOrEmpty(key)) return current;
            if (SettingsStrings.TryGetValue(key, out var values))
            {
                int idx = Index(lang);
                if (idx > 0 && idx < values.Length)
                {
                    return values[idx];
                }
            }
            if (lang == "ko" && !string.IsNullOrEmpty(current) && current.IndexOf('_') >= 0 && ContainsHangul(current))
            {
                return current.Replace('_', ' ');
            }
            return current;
        }
        internal static string FixQuestText(string lang, string techName, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string cleaned = Clean(null, text);
            int idx = Index(lang);
            if (lang != "zh-CN")
            {
                if (string.Equals(techName, "Quest_92", StringComparison.OrdinalIgnoreCase) ||
                    cleaned.StartsWith("艾恩瑞斯……艾恩瑞斯", StringComparison.Ordinal))
                {
                    return Quest92Descs[idx];
                }
                if (string.Equals(techName, "Quest_92_1", StringComparison.OrdinalIgnoreCase) ||
                    cleaned.IndexOf("寻找当年的幸存者", StringComparison.Ordinal) >= 0)
                {
                    return Quest92StepDescs[idx];
                }
            }
            if (lang == "ru" && cleaned.IndexOf("（可选）", StringComparison.Ordinal) >= 0)
            {
                cleaned = cleaned.Replace("（可选）", "(Необязательно) ");
            }
            return cleaned;
        }
        internal static string RollDicePrompt(string lang) => RollDicePrompts[Index(lang)];
        internal static string LoadingLabel(string lang) => LoadingLabels[Index(lang)];
        internal static string ResolveCharacterStateAlias(string rawState)
        {
            if (string.IsNullOrWhiteSpace(rawState)) return rawState;
            string s = rawState.Trim().Trim('"', '\'');
            while (s.StartsWith("#", StringComparison.Ordinal)) s = s.Substring(1).TrimStart();
            if (s.StartsWith("state:", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("state=", StringComparison.OrdinalIgnoreCase) ||
                s.StartsWith("state_", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(6).Trim();
            }
            switch (s.ToLowerInvariant())
            {
                case "aistalt_salute_1":
                case "salute_1":
                case "salute_01":
                case "soldier_salute_1":
                case "soldier_saluite_1":
                    return "Salute01";
                case "aistalt_salute_2":
                case "salute_2":
                case "salute_02":
                case "soldier_salute_2":
                case "soldier_saluite_2":
                    return "Salute02";
                case "surprise":
                case "suprise":
                    return "Suprised";
                case "greta_anger_1":
                    return "Greta_Angry_1";
                case "greta_anger_2":
                    return "Greta_Angry_2";
                case "vomit_1":
                    return "Greta_Vomit_1";
                case "vomit_2":
                    return "Greta_Vomit_2";
                case "vomit_3":
                case "vomit_4":
                case "vomit_5":
                case "vomit_6":
                    return "Greta_Vomit_3";
                case "tired":
                    return "Sad";
                default:
                    return rawState;
            }
        }
        internal static string ResolveCGTechNameAlias(string rawCgTechName)
        {
            if (string.IsNullOrWhiteSpace(rawCgTechName)) return rawCgTechName;
            string trimmed = rawCgTechName.Trim();
            if (string.Equals(trimmed, "Protest", StringComparison.OrdinalIgnoreCase))
            {
                return "CG_Protest";
            }
            return rawCgTechName;
        }
        internal static string NormalizeYarnSyntaxAndSpeaker(string lang, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string result = text;
            if (result.IndexOf("[state var=", StringComparison.Ordinal) >= 0)
            {
                result = result.Replace("[state var=", "[state value=");
            }
            if (result.StartsWith("(NEEDS UPDATE)", StringComparison.OrdinalIgnoreCase))
            {
                result = result.Substring("(NEEDS UPDATE)".Length).TrimStart();
            }
            if (lang == "zh-TW" && result.StartsWith("Mas.turbator:", StringComparison.Ordinal))
            {
                result = "Masturbator:" + result.Substring("Mas.turbator:".Length);
            }
            else if (lang == "ru")
            {
                if (result.StartsWith("Девочка Мао:", StringComparison.Ordinal))
                    result = "MaoGirl:" + result.Substring("Девочка Мао:".Length);
                else if (result.StartsWith("Проверяльщик Ботов:", StringComparison.Ordinal))
                    result = "BotChecker:" + result.Substring("Проверяльщик Ботов:".Length);
                else if (result.StartsWith("Земля Плесени:", StringComparison.Ordinal))
                    result = "MoldLand:" + result.Substring("Земля Плесени:".Length);
            }
            else if (lang == "fr")
            {
                if (result.StartsWith("Vérificateur de Bot :", StringComparison.Ordinal))
                    result = "BotChecker:" + result.Substring("Vérificateur de Bot :".Length);
                else if (result.StartsWith("Vérificateur de Bot:", StringComparison.Ordinal))
                    result = "BotChecker:" + result.Substring("Vérificateur de Bot:".Length);
                else
                {
                    int spColon = result.IndexOf(" :", StringComparison.Ordinal);
                    if (spColon > 0 && spColon < 24)
                    {
                        bool asciiSpeaker = true;
                        for (int c = 0; c < spColon; c++)
                        {
                            char ch = result[c];
                            if (!((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_'))
                            {
                                asciiSpeaker = false;
                                break;
                            }
                        }
                        if (asciiSpeaker)
                        {
                            result = result.Substring(0, spColon) + ":" + result.Substring(spColon + 2);
                        }
                    }
                }
            }
            else if (lang == "bg" && result.StartsWith("Мао Гърл:", StringComparison.Ordinal))
            {
                result = "MaoGirl:" + result.Substring("Мао Гърл:".Length);
            }
            return result;
        }
        internal static string YarnLineWithId(string lang, string lineId, string text)
        {
            if (YarnLineOverrides.TryGetOverride(lang, lineId, out string overridden))
            {
                return NormalizeYarnSyntaxAndSpeaker(lang, overridden);
            }
            return YarnLine(lang, text);
        }
        internal static string YarnLine(string lang, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string normalized = NormalizeYarnSyntaxAndSpeaker(lang, text);
            if (lang == "zh-CN" || lang == "zh-TW") return normalized;
            string result = Dialogue(lang, normalized);
            SplitSpeakerPrefix(result, out string prefix, out string body);
            string trimmedBody = body.Trim();

            if (lang == "ja" && JaMesugaExactLines.TryGetValue(trimmedBody, out string jaTranslated))
            {
                return prefix + jaTranslated;
            }
            if (lang == "ru")
            {
                if (RuWrongLangExactLines.TryGetValue(trimmedBody, out string ruTranslated))
                {
                    return prefix + ruTranslated;
                }
                if (result.IndexOf("(注：根据上下文", StringComparison.Ordinal) >= 0)
                {
                    int noteIdx = result.IndexOf(" (注：根据上下文", StringComparison.Ordinal);
                    if (noteIdx < 0) noteIdx = result.IndexOf("(注：根据上下文", StringComparison.Ordinal);
                    result = result.Substring(0, noteIdx).Replace("очень радки/радовались!", "очень радовались!");
                }
                if (result.IndexOf("(презрительный термин, калька", StringComparison.Ordinal) >= 0)
                {
                    int noteIdx = result.IndexOf(" (презрительный термин", StringComparison.Ordinal);
                    if (noteIdx >= 0) result = result.Substring(0, noteIdx);
                }
                if (result.IndexOf("С今晚起", StringComparison.Ordinal) >= 0)
                    result = result.Replace("С今晚起", "С сегодняшнего вечера");
                if (result.IndexOf("Не指望 же", StringComparison.Ordinal) >= 0)
                    result = result.Replace("Не指望 же", "Не ждать же");
                if (result.IndexOf("от例行чного", StringComparison.Ordinal) >= 0)
                    result = result.Replace("от例行чного", "от обычного");
                if (result.IndexOf("【哔——】", StringComparison.Ordinal) >= 0)
                    result = result.Replace("【哔——】", "[пип]");
                if (result.IndexOf("[F=\"\"]操了[/F]", StringComparison.Ordinal) >= 0)
                    result = result.Replace("[F=\"\"]操了[/F]", "[F=\"\"]чёрт[/F]");
                if (result.IndexOf("《寒O鸣泣之时》", StringComparison.Ordinal) >= 0)
                    result = result.Replace("《寒O鸣泣之时》", "«Когда плачут цикады»");
                if (result.IndexOf("«寒O鸣泣之时»", StringComparison.Ordinal) >= 0)
                    result = result.Replace("«寒O鸣泣之时»", "«Когда плачут цикады»");
                if (result.IndexOf("\"慕雪\"", StringComparison.Ordinal) >= 0)
                    result = result.Replace("\"慕雪\"", "«Мусюэ»");
                if (result.IndexOf("[strong]补档[/strong]", StringComparison.Ordinal) >= 0)
                    result = result.Replace("[strong]补档[/strong]", "[strong]перезалив[/strong]");
            }
            else if (lang == "en" && EnWrongLangExactLines.TryGetValue(trimmedBody, out string enTranslated))
            {
                return prefix + enTranslated;
            }
            else if (lang == "ko" && string.Equals(trimmedBody, "감사합니다, Supervisor님. 이 옵션은... 따뜻하네요.", StringComparison.Ordinal))
            {
                return prefix + "감사합니다, 감독님. 이 선택지는... 마음이 따뜻해지네요.";
            }
            else if (lang == "pt-BR" && PtBrWrongLangExactLines.TryGetValue(trimmedBody, out string ptTranslated))
            {
                return prefix + ptTranslated;
            }
            else if (lang == "bg")
            {
                if (result.IndexOf("预言 на Огнената река?", StringComparison.Ordinal) >= 0)
                    result = result.Replace("预言 на Огнената река?", "Пророчеството за Огнената река?");
                if (result.IndexOf("[angry]沙尼[/angry]", StringComparison.Ordinal) >= 0)
                    result = result.Replace("[angry]沙尼[/angry]", "[angry]шани[/angry]");
            }

            int idx = Index(lang);
            var sources = YarnUntranslatedLines[0];
            var targets = YarnUntranslatedLines[idx];
            for (int i = 0; i < sources.Length; i++)
            {
                if (result.IndexOf(sources[i], StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace(sources[i], targets[i]);
                }
            }
            return result;
        }
        private static void SplitSpeakerPrefix(string input, out string prefix, out string body)
        {
            prefix = string.Empty;
            body = input;
            int colon = input.IndexOf(':');
            if (colon <= 0 || colon >= 24) return;
            for (int c = 0; c < colon; c++)
            {
                char ch = input[c];
                if (!((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_'))
                {
                    return;
                }
            }
            prefix = input.Substring(0, colon + 1) + " ";
            body = input.Substring(colon + 1);
        }
        internal static string Dialogue(string lang, string text)
        {
            if (lang != "bg" || text == null) return text;
            return text
                .Replace("故障协议", "дефектен протокол")
                .Replace("Все пак倒计时ът", "Все пак обратното броене")
                .Replace("倒计时ът", "обратното броене");
        }
        internal static float EstimateTextWidth(string text, int fontSize)
        {
            int sz = fontSize > 0 ? fontSize : 18;
            float units = 0f;
            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    units += text[i] > 0x2E7F ? 1.05f : 0.62f;
                }
            }
            return units * sz;
        }
        internal static float ComputeStreamStateIndicatorX(float frameX, float titleX, float measuredTextWidth, string titleText, int fontSize)
        {
            float estimated = Math.Max(80f, EstimateTextWidth(titleText, fontSize));
            float maxPlausible = estimated + 28f;
            float effectiveWidth = (measuredTextWidth > 1f && measuredTextWidth <= maxPlausible)
                ? measuredTextWidth
                : estimated;
            float target = frameX + titleX + effectiveWidth + 12f;
            return Math.Min(260f, Math.Max(149f, target));
        }
        internal static string Clean(string term, string text)
        {
            if (string.IsNullOrEmpty(text) || text[0] != '"') return text;
            int start = 0, end = text.Length;
            while (start < end && text[start] == '"')
            {
                int pos = end;
                if (text[pos - 1] == '\n') { pos--; if (pos > start && text[pos - 1] == '\r') pos--; }
                else if (text.EndsWith("\n", StringComparison.Ordinal) || !text.StartsWith("\"\"", StringComparison.Ordinal)) break;
                if (pos <= start + 1 || text[pos - 1] != '"') break;
                start++; end = pos - 1;
            }
            string result = start == 0 ? text : text.Substring(start, end - start);
            if (term == "Cop_Report_Content" && result.Contains("\",\n"))
                return Regex.Replace(result, "(?m)^\"([^\n]*)\",?\r?$", "$1");
            if (start > 0 && term != null && term.StartsWith("CutScene_") && result.StartsWith("\"") && result.Contains("\n\""))
                return Regex.Replace(result, "(?m)^\"", "");
            return result;
        }
    }
}
