using System;
using System.Collections.Generic;

namespace L1nkO.PersonaRenamer
{
    /// <summary>
    /// 11-language static FairyGUI resource overrides (TranslationHelper.strings)
    /// for untranslated Simplified Chinese entries left in official locale XMLs.
    /// Language index order matches LocalizedText:
    /// 0=zh-CN, 1=zh-TW, 2=en, 3=ja, 4=ko, 5=ru, 6=de, 7=fr, 8=es-US, 9=pt-BR, 10=bg
    /// </summary>
    internal static class FguiLocalizationOverrides
    {
        private static readonly string[] Languages =
        {
            "zh-CN", "zh-TW", "en", "ja", "ko", "ru", "de", "fr", "es-US", "pt-BR", "bg"
        };

        // componentId -> (elementKey -> 11-language array)
        private static readonly Dictionary<string, Dictionary<string, string[]>> Overrides =
            new Dictionary<string, Dictionary<string, string[]>>(StringComparer.Ordinal)
            {
                // Day 2 Election Email Poster
                ["0jrajasl937pg"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n8_pebf"] = new[]
                    {
                        "让国家聆听你的声音！\n这次真不一样了！",
                        "讓國家聆聽你的聲音！\n這次真不一樣了！",
                        "Let the nation hear your voice!\nThis time, it really is different!",
                        "国にあなたの声を届けよう！\n今度こそ本当に変わる！",
                        "국가가 당신의 목소리를 듣게 하라!\n이번엔 진짜 다릅니다!",
                        "Пусть страна услышит твой голос!\nНа этот раз всё действительно иначе!",
                        "Lass das Land deine Stimme hören!\nDiesmal ist es wirklich anders!",
                        "Faites entendre votre voix au pays !\nCette fois, c’est vraiment différent !",
                        "¡Haz que el país escuche tu voz!\n¡Esta vez sí es diferente!",
                        "Faça o país ouvir a sua voz!\nDesta vez é diferente de verdade!",
                        "Нека държавата чуе гласа ти!\nТози път наистина е различно!"
                    },
                },

                // Version Info Demo Notice
                ["awwv4e3pwyo60"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n17_wyo6"] = new[]
                    {
                        "感谢您体验《幼神》的Demo版本！\n这是一个开发中的游戏，内容不代表最终品质。\n您的反馈将帮助我们打造更好的游戏体验。",
                        "感謝您體驗《幼神》的 Demo 版本！\n這是一款開發中的遊戲，內容不代表最終品質。\n您的回饋將幫助我們打造更好的遊戲體驗。",
                        "Thank you for trying the demo version of Infant God!\nThis game is still in development and does not represent final quality.\nYour feedback helps us build a better experience.",
                        "『幼神』体験版を遊んでいただきありがとうございます！\n本作は開発中であり、内容は最終版とは異なる場合があります。\n皆さまのご意見を今後の改善に活かします。",
                        "《유신》 데모를 플레이해 주셔서 감사합니다!\n개발 중인 게임으로 최종 품질과는 다를 수 있습니다.\n여러분의 피드백이 더 나은 게임을 만드는 데 큰 도움이 됩니다.",
                        "Спасибо, что попробовали демоверсию Infant God!\nИгра находится в разработке, её содержание не отражает финальное качество.\nВаши отзывы помогут нам сделать игру лучше.",
                        "Danke fürs Ausprobieren der Demo von Infant God!\nDas Spiel befindet sich in Entwicklung und entspricht nicht der finalen Qualität.\nDein Feedback hilft uns, das Spiel weiter zu verbessern.",
                        "Merci d’avoir essayé la démo d’Infant God !\nCe jeu est en cours de développement et ne reflète pas la qualité finale.\nVos retours nous aident à l’améliorer.",
                        "¡Gracias por probar la demo de Infant God!\nEste juego está en desarrollo y no representa la calidad final.\nTus comentarios nos ayudarán a mejorarlo.",
                        "Obrigado por experimentar a demo de Infant God!\nEste jogo está em desenvolvimento e não representa a qualidade final.\nSeu feedback nos ajuda a melhorar a experiência.",
                        "Благодарим ви, че изпробвахте демо версията на Infant God!\nИграта е в процес на разработка и не отразява финалното качество.\nВашите отзиви ни помагат да я направим по-добра."
                    },
                },

                // Game End / Bad End / Demo End Panel
                ["b4ubvdvuj2oxhq"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n3_j2ox"] = new[]
                    {
                        "爱式塔的稳定度归零，并发生了故障……您也被米氏裁员了！\n希望下个监督在这个岗位上能待久一点……",
                        "愛式塔的穩定度歸零並發生了故障……您也被米氏裁員了！\n希望下個監督在這個崗位上能待久一點……",
                        "Aistalt's stability dropped to zero and she malfunctioned... You've been laid off by Mishio!\nHopefully the next Supervisor lasts a bit longer in this role...",
                        "アイスタルとの安定度がゼロになり故障しました……あなたもミシオ社から解雇されました！\n次の監督はこのポジションで少しでも長く持ちますように……",
                        "아이슈탈트의 안정도가 0이 되어 고장이 발생했습니다…… 당신도 미시오에서 해고되었습니다!\n다음 감독은 이 자리에서 조금이라도 더 버티길 바랍니다……",
                        "Стабильность Айстальт упала до нуля, произошёл сбой… Компания «Мисио» вас уволила!\nНадеемся, следующий Наблюдатель продержится на этой должности подольше…",
                        "Aistalts Stabilität ist auf null gefallen und sie hatte eine Störung … Mishio hat Sie entlassen!\nHoffentlich hält der nächste Aufseher auf diesem Posten etwas länger durch …",
                        "La stabilité d’Aistalt est tombée à zéro et elle a dysfonctionné… Mishio vous a licencié !\nEspérons que le prochain superviseur tienne un peu plus longtemps à ce poste…",
                        "La estabilidad de Aistalt llegó a cero y sufrió una falla… ¡Mishio también te despidió!\nOjalá el próximo supervisor dure un poco más en el puesto…",
                        "A estabilidade de Aistalt chegou a zero e ela sofreu uma falha… Você também foi demitido pela Mishio!\nTomara que o próximo supervisor dure um pouco mais no cargo…",
                        "Стабилността на Айсталт падна до нула и настъпи срив… Мишио също ви съкрати!\nДано следващият надзорник издържи малко по-дълго на този пост…"
                    },
                    ["n3_j2ox-texts_0"] = new[]
                    {
                        "爱式塔的稳定度归零，并发生了故障……您也被米氏裁员了！\n希望下个监督在这个岗位上能待久一点……",
                        "愛式塔的穩定度歸零並發生了故障……您也被米氏裁員了！\n希望下個監督在這個崗位上能待久一點……",
                        "Aistalt's stability dropped to zero and she malfunctioned... You've been laid off by Mishio!\nHopefully the next Supervisor lasts a bit longer in this role...",
                        "アイスタルとの安定度がゼロになり故障しました……あなたもミシオ社から解雇されました！\n次の監督はこのポジションで少しでも長く持ちますように……",
                        "아이슈탈트의 안정도가 0이 되어 고장이 발생했습니다…… 당신도 미시오에서 해고되었습니다!\n다음 감독은 이 자리에서 조금이라도 더 버티길 바랍니다……",
                        "Стабильность Айстальт упала до нуля, произошёл сбой… Компания «Мисио» вас уволила!\nНадеемся, следующий Наблюдатель продержится на этой должности подольше…",
                        "Aistalts Stabilität ist auf null gefallen und sie hatte eine Störung … Mishio hat Sie entlassen!\nHoffentlich hält der nächste Aufseher auf diesem Posten etwas länger durch …",
                        "La stabilité d’Aistalt est tombée à zéro et elle a dysfonctionné… Mishio vous a licencié !\nEspérons que le prochain superviseur tienne un peu plus longtemps à ce poste…",
                        "La estabilidad de Aistalt llegó a cero y sufrió una falla… ¡Mishio también te despidió!\nOjalá el próximo supervisor dure un poco más en el puesto…",
                        "A estabilidade de Aistalt chegou a zero e ela sofreu uma falha… Você também foi demitido pela Mishio!\nTomara que o próximo supervisor dure um pouco mais no cargo…",
                        "Стабилността на Айсталт падна до нула и настъпи срив… Мишио също ви съкрати!\nДано следващият надзорник издържи малко по-дълго на този пост…"
                    },
                    ["n3_j2ox-texts_1"] = new[]
                    {
                        "神秘黑客女入侵了爱式塔的服务器，把整个库都给删了……\n与其考虑怎么恢复她，不如想一下怎么才能还清欠米氏的债……人毕竟没法切成那么多块。",
                        "神秘駭客女入侵了愛式塔的伺服器，把整個資料庫都刪了……\n與其考慮怎麼恢復她，不如想一下怎麼才能還清欠米氏的債……人畢竟沒法切成那麼多塊。",
                        "A mysterious hacker girl breached Aistalt's servers and wiped the entire database...\nRather than wondering how to recover her, worry about repaying your debt to Mishio... After all, a person can only be carved into so many pieces.",
                        "謎のハッカー少女がアイスタルトのサーバーに侵入し、データベースを丸ごと消去しました……\n彼女を復旧する方法を考えるより、ミシオへの借金をどう返すか考えた方がよさそうです……人間はそこまで細かく切り分けられませんから。",
                        "정체불명의 해커 소녀가 아이슈탈트 서버에 침입해 데이터베이스 전체를 삭제했습니다……\n그녀를 복구할 방법보다 미시오에 진 빚을 어떻게 갚을지 고민하는 게 나을 겁니다…… 사람은 그렇게 여러 조각으로 나눌 수 없으니까요.",
                        "Таинственная хакерша взломала серверы Айстальт и стерла всю базу данных…\nВместо того чтобы думать, как её восстановить, подумайте, как расплатиться с долгами «Мисио»… Человека ведь на столько кусков не нарежешь.",
                        "Eine mysteriöse Hackerin ist in Aistalts Server eingedrungen und hat die gesamte Datenbank gelöscht …\nStatt zu überlegen, wie man sie wiederherstellt, sollten Sie überlegen, wie Sie Ihre Schulden bei Mishio abbezahlen … Man kann einen Menschen schließlich nicht in so viele Stücke schneiden.",
                        "Une mystérieuse hackeuse a infiltré les serveurs d’Aistalt et effacé toute la base de données…\nPlutôt que de chercher à la restaurer, demandez-vous comment rembourser votre dette envers Mishio… On ne peut pas découper un être humain en autant de morceaux.",
                        "Una misteriosa hacker invadió los servidores de Aistalt y borró toda la base de datos…\nEn vez de pensar cómo recuperarla, piensa cómo pagar tu deuda con Mishio… Después de todo, una persona no se puede cortar en tantos pedazos.",
                        "Uma hacker misteriosa invadiu os servidores de Aistalt e apagou todo o banco de dados…\nEm vez de pensar em como recuperá-la, pense em como pagar sua dívida com a Mishio… Afinal, não dá para fatiar uma pessoa em tantos pedaços.",
                        "Мистериозна хакерка проникна в сървърите на Айсталт и изтри цялата база данни…\nВместо да мислите как да я възстановите, помислете как да изплатите дълга си към Мишио… Все пак човек не може да бъде нарязан на толкова парчета."
                    },
                    ["n3_j2ox-texts_def"] = new[]
                    {
                        "感谢您的游玩！Demo版本的内容到此为止。\n完整版包括30天的内容和我也不知道多少个的结局。\n如感兴趣，请添加愿望单、填写问卷，加入玩家群！",
                        "感謝您的遊玩！Demo 版本的內容到此為止。\n完整版包含 30 天的內容與連我也數不清的多重結局。\n若有興趣，請加入願望清單、填寫問卷並加入玩家社群！",
                        "Thank you for playing! That concludes the demo content.\nThe full version features 30 days of gameplay and more endings than I can count.\nIf you enjoyed it, please wishlist the game, fill out the survey, and join the community!",
                        "プレイしていただきありがとうございます！体験版の内容はここまでです。\n製品版には30日間の本編と、数え切れないほどのエンディングを収録予定です。\n気に入っていただけたら、ウィッシュリスト登録やアンケート回答、コミュニティ参加をぜひお願いします！",
                        "플레이해 주셔서 감사합니다! 데모 버전의 콘텐츠는 여기까지입니다.\n정식 버전에는 30일간의 분량과 헤아릴 수 없이 많은 엔딩이 포함될 예정입니다.\n마음에 드셨다면 찜 목록 추가, 설문 참여 및 커뮤니티 가입을 부탁드립니다!",
                        "Спасибо за игру! На этом контент демоверсии заканчивается.\nВ полной версии вас ждут 30 дней и столько концовок, что их трудно сосчитать.\nЕсли игра понравилась, добавьте её в список желаемого, пройдите опрос и присоединяйтесь к сообществу!",
                        "Vielen Dank fürs Spielen! Damit endet der Inhalt der Demo.\nDie Vollversion bietet 30 Tage Spielinhalt und unzählige Enden.\nWenn es dir gefallen hat, setz das Spiel auf deine Wunschliste, füll die Umfrage aus und tritt der Community bei!",
                        "Merci d’avoir joué ! C’est ici que s’achève le contenu de la démo.\nLa version complète proposera 30 jours de jeu et d’innombrables fins.\nSi le jeu vous plaît, ajoutez-le à votre liste de souhaits, répondez au sondage et rejoignez la communauté !",
                        "¡Gracias por jugar! Aquí concluye el contenido de la demo.\nLa versión completa incluirá 30 días de historia y más finales de los que puedo contar.\n¡Si te gustó, añádelo a tu lista de deseados, completa la encuesta y únete a la comunidad!",
                        "Obrigado por jogar! Este é o fim do conteúdo da demo.\nA versão completa contará com 30 dias de história e mais finais do que consigo contar.\nSe gostou, adicione à lista de desejos, responda à pesquisa e entre na comunidade!",
                        "Благодарим ви, че играхте! С това приключва съдържанието на демото.\nПълната версия включва 30 дни съдържание и безброй завършеци.\nАко ви е харесало, добавете играта в списъка си с желания, попълнете анкетата и се присъединете към общността!"
                    },
                },

                ["b4ubvdvuqr824j"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n15_qr82"] = new[]
                    {
                        "感谢您的游玩！Demo版本的内容到此为止。\n完整版包括30天的内容和我也不知道多少个的结局。\n如感兴趣，请添加愿望单、填写问卷，加入玩家群！",
                        "感謝您的遊玩！Demo 版本的內容到此為止。\n完整版包含 30 天的內容與連我也數不清的多重結局。\n若有興趣，請加入願望清單、填寫問卷並加入玩家社群！",
                        "Thank you for playing! That concludes the demo content.\nThe full version features 30 days of gameplay and more endings than I can count.\nIf you enjoyed it, please wishlist the game, fill out the survey, and join the community!",
                        "プレイしていただきありがとうございます！体験版の内容はここまでです。\n製品版には30日間の本編と、数え切れないほどのエンディングを収録予定です。\n気に入っていただけたら、ウィッシュリスト登録やアンケート回答、コミュニティ参加をぜひお願いします！",
                        "플레이해 주셔서 감사합니다! 데모 버전의 콘텐츠는 여기까지입니다.\n정식 버전에는 30일간의 분량과 헤아릴 수 없이 많은 엔딩이 포함될 예정입니다.\n마음에 드셨다면 찜 목록 추가, 설문 참여 및 커뮤니티 가입을 부탁드립니다!",
                        "Спасибо за игру! На этом контент демоверсии заканчивается.\nВ полной версии вас ждут 30 дней и столько концовок, что их трудно сосчитать.\nЕсли игра понравилась, добавьте её в список желаемого, пройдите опрос и присоединяйтесь к сообществу!",
                        "Vielen Dank fürs Spielen! Damit endet der Inhalt der Demo.\nDie Vollversion bietet 30 Tage Spielinhalt und unzählige Enden.\nWenn es dir gefallen hat, setz das Spiel auf deine Wunschliste, füll die Umfrage aus und tritt der Community bei!",
                        "Merci d’avoir joué ! C’est ici que s’achève le contenu de la démo.\nLa version complète proposera 30 jours de jeu et d’innombrables fins.\nSi le jeu vous plaît, ajoutez-le à votre liste de souhaits, répondez au sondage et rejoignez la communauté !",
                        "¡Gracias por jugar! Aquí concluye el contenido de la demo.\nLa versión completa incluirá 30 días de historia y más finales de los que puedo contar.\n¡Si te gustó, añádelo a tu lista de deseados, completa la encuesta y únete a la comunidad!",
                        "Obrigado por jogar! Este é o fim do conteúdo da demo.\nA versão completa contará com 30 dias de história e mais finais do que consigo contar.\nSe gostou, adicione à lista de desejos, responda à pesquisa e entre na comunidade!",
                        "Благодарим ви, че играхте! С това приключва съдържанието на демото.\nПълната версия включва 30 дни съдържание и безброй завършеци.\nАко ви е харесало, добавете играта в списъка си с желания, попълнете анкетата и се присъединете към общността!"
                    },
                },

                // Epilogue Banner
                ["b4ubvdvujyrn8d"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n17_jyrn"] = new[]
                    {
                        "在众神戏谑的笑声中，城市的命运已然注定。\n高塔之上，欢笑的幼神玩弄着提线木偶……",
                        "在眾神戲謔的笑聲中，城市的命運已然注定。\n高塔之上，歡笑的幼神玩弄著提線木偶……",
                        "Amid the mocking laughter of the gods, the city's fate is sealed.\nAtop the tower, the laughing infant god toys with its marionettes...",
                        "神々の嘲笑の中、都市の運命はすでに決まっていた。\n高塔の上で、笑い声を上げる幼神が操り人形を弄ぶ……",
                        "신들의 조롱 섞인 웃음 속에서 도시의 운명은 이미 정해졌다.\n높은 탑 위에서 웃음 짓는 유신이 꼭두각시들을 희롱한다……",
                        "Под насмешливый хохот богов судьба города уже предрешена.\nНа вершине башни смеющийся юный бог играет марионетками…",
                        "Unter dem spöttischen Gelächter der Götter ist das Schicksal der Stadt besiegelt.\nHoch oben auf dem Turm spielt der lachende Kindgott mit seinen Marionetten …",
                        "Dans le rire moqueur des dieux, le destin de la ville est déjà scellé.\nAu sommet de la tour, le jeune dieu rieur joue avec ses marionnettes…",
                        "Entre las risas burlonas de los dioses, el destino de la ciudad ya está sellado.\nEn lo alto de la torre, el dios infante ríe mientras juega con sus marionetas…",
                        "Em meio às risadas zombeteiras dos deuses, o destino da cidade já está selado.\nNo alto da torre, o deus infante ri enquanto brinca com suas marionetes…",
                        "Сред подигравателния смях на боговете съдбата на града е предрешена.\nНа върха на кулата смеещият се млад бог си играе с марионетки…"
                    },
                },

                // LiveStream attribute & danmaku prompt fixes
                ["bc571c51p67e54"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n6_p67e-texts_2"] = new[]
                    {
                        "媚俗", "媚俗", "Kitsch", "キッチュ", "키치", "Кич", "Kitsch", "Kitsch", "Kitsch", "Kitsch", "Кич"
                    },
                },
                ["bc571c51qlo83t"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n1_qlo8-prompt"] = new[]
                    {
                        "留下一条友善的弹幕~", "留下一條友善的彈幕~", null, null, null, null, null, null, null, null, null
                    },
                },

                // MindMap / Protocol Synthesis & Fragment Panel
                ["h1qoan9rmmcwt"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n10_hcrf-texts_2"] = new[] { null, null, null, "キッチュ // KITSCH", null, null, null, null, null, null, null },
                    ["n13_c2nq-texts_2"] = new[] { null, null, null, "キッチュ // KITSCH", null, null, null, null, null, null, null },
                },
                ["h1qoan9romv66e"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n82_omv6"] = new[] { "尺寸", "尺寸", "Size", "サイズ", "크기", "Размер", "Größe", "Taille", "Tamaño", "Tamanho", "Размер" },
                },
                ["h1qoan9romv66h"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n1_omv6"] = new[] { "键政", "鍵政", "Troll", "トロール", "트롤", "Тролль", "Troll", "Troll", "Trol", "Troll", "Трол" },
                    ["n1_omv6-texts_0"] = new[] { "共情", "共情", "Empathy", "共感", "공감", "Эмпатия", "Empathie", "Empathie", "Empatía", "Empatia", "Емпатия" },
                    ["n1_omv6-texts_1"] = new[] { "技术", "技術", "Tech", "テック", "기술", "Техно", "Technik", "Tech", "Tecnología", "Tecnologia", "Техника" },
                    ["n1_omv6-texts_2"] = new[] { "键政", "鍵政", "Troll", "トロール", "트롤", "Тролль", "Troll", "Troll", "Trol", "Troll", "Трол" },
                    ["n1_omv6-texts_def"] = new[] { "媚俗", "媚俗", "Kitsch", "キッチュ", "키치", "Кич", "Kitsch", "Kitsch", "Kitsch", "Kitsch", "Кич" },
                },
                ["h1qoan9romv66i"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n2_omv6"] = new[] { "洞察", "洞察", "Insight", "洞察", "통찰", "Проницательность", "Einsicht", "Perspicacité", "Perspicacia", "Perspicácia", "Проницателност" },
                },
                ["h1qoan9romv66t"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n0_omv6"] = new[] { "重置过滤器", "重設過濾器", "Reset Filter", "フィルターをリセット", "필터 초기화", "Сбросить фильтр", "Filter zurücksetzen", "Réinitialiser le filtre", "Restablecer filtro", "Redefinir filtro", "Нулирай филтъра" },
                },
                ["h1qoan9romv66v"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n2_omv6"] = new[] { "碎片", "碎片", "Fragment", "フラグメント", "조각", "Фрагмент", "Fragment", "Fragment", "Fragmento", "Fragmento", "Фрагмент" },
                    ["n10_omv6"] = new[] { "推测", "推測", "Estimate", "推測", "추정", "Прогноз", "Schätzung", "Estimation", "Estimación", "Estimativa", "Прогноза" },
                    ["n11_omv6"] = new[] { "可能的属性", "可能的屬性", "Possible Attributes", "可能性のある属性", "가능한 속성", "Возможные атрибуты", "Mögliche Attribute", "Attributs possibles", "Atributos posibles", "Atributos possíveis", "Възможни атрибути" },
                    ["n12_omv6"] = new[]
                    {
                        "错误({frate=6}%)", "錯誤({frate=6}%)", "Error ({frate=6}%)", "エラー({frate=6}%)", "오류({frate=6}%)",
                        "Ошибка ({frate=6}%)", "Fehler ({frate=6}%)", "Erreur ({frate=6}%)", "Error ({frate=6}%)", "Erro ({frate=6}%)", "Грешка ({frate=6}%)"
                    },
                    ["n17_tuxr"] = new[] { "可能的技能", "可能的技能", "Possible Skills", "可能性のあるスキル", "가능한 스킬", "Возможные навыки", "Mögliche Fähigkeiten", "Compétences possibles", "Habilidades posibles", "Habilidades possíveis", "Възможни умения" },
                    ["n20_tuxr"] = new[]
                    {
                        "1级协议({srate=94}%)", "1級協議({srate=94}%)", "Lv.1 Protocol ({srate=94}%)", "Lv.1プロトコル({srate=94}%)", "1레벨 프로토콜({srate=94}%)",
                        "Протокол ур.1 ({srate=94}%)", "Protokoll St.1 ({srate=94}%)", "Protocole niv.1 ({srate=94}%)", "Protocolo Nv.1 ({srate=94}%)", "Protocolo Nv.1 ({srate=94}%)", "Протокол ниво 1 ({srate=94}%)"
                    },
                },
                ["h1qoan9romv66w"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n8_omv6"] = new[] { "技术碎片", "技術碎片", "Tech Fragment", "テック・フラグメント", "기술 조각", "Техно-фрагмент", "Tech-Fragment", "Fragment Tech", "Fragmento Tech", "Fragmento Tech", "Техно фрагмент" },
                },
                ["h1qoan9romv671"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n2_omv6"] = new[] { "合成", "合成", "Synthesize", "合成", "합성", "Синтез", "Synthese", "Synthétiser", "Sintetizar", "Sintetizar", "Синтез" },
                },

                // Buff/Debuff default effect text
                ["halgk11ummcwb"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n21_hcrf"] = new[]
                    {
                        "显著增加你所受到的所有伤害。\n阻止任何针对你的调查。",
                        "顯著增加你所受到的所有傷害。\n阻止任何針對你的調查。",
                        "Significantly increases all damage you take.\nBlocks any investigation targeting you.",
                        "受けるすべてのダメージが大幅に増加する。\nあなたに対するあらゆる調査を阻止する。",
                        "받는 모든 피해가 크게 증가합니다.\n당신을 향한 모든 조사를 차단합니다.",
                        "Значительно увеличивает весь получаемый вами урон.\nБлокирует любые расследования против вас.",
                        "Erhöht jeglichen erlittenen Schaden erheblich.\nBlockiert jede Untersuchung gegen dich.",
                        "Augmente fortement tous les dégâts subis.\nBloque toute enquête vous visant.",
                        "Aumenta significativamente todo el daño que recibes.\nBloquea cualquier investigación en tu contra.",
                        "Aumenta significativamente todo o dano recebido.\nBloqueia qualquer investigação contra você.",
                        "Значително увеличава всички щети, които получавате.\nБлокира всяко разследване срещу вас."
                    },
                },

                // Save header missing from SaveComponents
                ["tvri3lej8buz2i"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n0_c7c8"] = new[] { "存档", "存檔", "Save", "セーブ", "저장", "Сохранение", "Speichern", "Sauvegarder", "Guardar", "Salvar", "Запис" },
                },

                // Color Theme Name ("美丽新世界" / Brave New World)
                ["tvri3lejf43g2l"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n2_jcu2"] = new[] { "美丽新世界", "美麗新世界", "BNW", "すばらしい新世界", "멋진 신세계", "Дивный новый мир", "Schöne neue Welt", "Le Meilleur des mondes", "Un mundo feliz", "Admirável Mundo Novo", "Прекрасният нов свят" },
                },
                ["tvri3lejf43g2n"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n1_jcu2"] = new[] { "美丽新世界", "美麗新世界", "BNW", "すばらしい新世界", "멋진 신세계", "Дивный новый мир", "Schöne neue Welt", "Le Meilleur des mondes", "Un mundo feliz", "Admirável Mundo Novo", "Прекрасният нов свят" },
                },

                // Settings Panel Streamer Mode & Mod Export Tooltips
                ["tvri3lejfh6u1l"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n53_mljr-tips"] = new[]
                    {
                        "我支持言论自由。这指的是您自行定义言论应被如何过滤的自由。\n您可以通过切换此处的屏蔽词模式来改变屏蔽策略。对于不同的国家地区，敏感词的词库是不同的。您可以自定义屏蔽规则。配置文件在StreamingAssets/StreamerMode下面。\n下方的文本展示了一句对白会被如何屏蔽。",
                        "我支持言論自由。這指的是您自行定義言論應被如何過濾的自由。\n您可以透過切換此處的屏蔽詞模式來改變屏蔽策略。對於不同的國家地區，敏感詞的詞庫各不相同。您可以自訂屏蔽規則，設定檔位於 StreamingAssets/StreamerMode 下。\n下方文字展示了一句對白會被如何屏蔽。",
                        "I support freedom of speech — meaning your freedom to define how speech is filtered.\nSwitch the filter mode here to change filtering rules. Sensitive-word lexicons vary by region and can be customized under StreamingAssets/StreamerMode.\nThe text below previews how a dialogue line will be filtered.",
                        "私は言論の自由を支持します。それは、発言をどうフィルタリングするかを自分で決める自由のことです。\nここでフィルターモードを切り替えて規制ルールを変更できます。設定ファイルは StreamingAssets/StreamerMode にあります。\n下のテキストはセリフがどのように伏せ字になるかのプレビューです。",
                        "저는 표현의 자유를 지지합니다. 이는 발언을 어떻게 필터링할지 스스로 정할 자유를 의미합니다.\n여기서 필터 모드를 전환해 차단 정책을 변경할 수 있으며, 설정 파일은 StreamingAssets/StreamerMode 아래에 있습니다.\n아래 텍스트는 대사가 어떻게 필터링되는지 보여줍니다.",
                        "Я поддерживаю свободу слова — то есть вашу свободу самостоятельно настраивать фильтрацию речи.\nПереключите режим фильтра здесь, чтобы изменить правила. Файлы настроек находятся в StreamingAssets/StreamerMode.\nТекст ниже показывает, как будет отфильтрована реплика.",
                        "Ich unterstütze die Meinungsfreiheit – also Ihre Freiheit, selbst zu bestimmen, wie Sprache gefiltert wird.\nWechseln Sie hier den Filtermodus. Eigene Regeln liegen unter StreamingAssets/StreamerMode.\nDer Text unten zeigt eine Vorschau der Filterung.",
                        "Je soutiens la liberté d’expression — c’est-à-dire votre liberté de définir comment le langage est filtré.\nChangez le mode de filtrage ici. Les fichiers de configuration se trouvent dans StreamingAssets/StreamerMode.\nLe texte ci-dessous montre un aperçu du filtrage.",
                        "Apoyo la libertad de expresión: tu libertad de definir cómo se filtra el lenguaje.\nCambia aquí el modo de filtro. Los archivos de configuración están en StreamingAssets/StreamerMode.\nEl texto de abajo muestra cómo se filtrará una línea de diálogo.",
                        "Apoio a liberdade de expressão — sua liberdade de definir como as falas são filtradas.\nAltere o modo de filtro aqui. Os arquivos de configuração ficam em StreamingAssets/StreamerMode.\nO texto abaixo mostra como uma fala será filtrada.",
                        "Подкрепям свободата на словото — вашата свобода сами да определите как да се филтрира речта.\nСменете режима на филтъра тук. Конфигурационните файлове са в StreamingAssets/StreamerMode.\nТекстът по-долу показва как ще бъде филтрирана реплика."
                    },
                    ["n55_mljr-tips"] = new[]
                    {
                        "我支持并鼓励您制作Mod，无论是为了增加内容还是删减内容。\n导出即代表遵守CC BY-NC-SA 4.0公约。这意味着您可以随意改编、翻译、混搭脚本，制作新的故事Mod并分享，但必须注明原著，且不能用于商业售卖。改编后的Mod也必须用相同协议公开。\n\n请注意您制作的所有Mod都和我无关。",
                        "我支持並鼓勵您製作 Mod，無論是為了增加內容還是刪減內容。\n匯出即代表遵守 CC BY-NC-SA 4.0 授權條款。您可以自由改編、翻譯、混搭腳本並分享，但必須註明原著、不得用於商業販售，且衍生 Mod 亦須採相同授權公開。\n\n請注意您製作的所有 Mod 皆與本人無關。",
                        "I support and encourage making mods, whether adding or removing content.\nExporting indicates agreement with the CC BY-NC-SA 4.0 license: you may freely adapt, translate, remix, and share story mods with attribution for non-commercial use under the same license.\n\nPlease note that any mods you create are independent of the developer.",
                        "コンテンツの追加・削除を問わず、Mod制作を歓迎・奨励します。\nエクスポートにより CC BY-NC-SA 4.0 ライセンスに同意したものとみなされます。クレジット表記・非商用・同一ライセンスでの公開を条件に、自由に改変・翻訳・再配布できます。\n\n制作されたModは開発者とは無関係です。",
                        "콘텐츠 추가든 삭제든 Mod 제작을 지지하고 장려합니다.\n내보내기는 CC BY-NC-SA 4.0 라이선스 동의를 의미합니다. 출처 표기, 비상업적 이용, 동일 조건 변경 허락 하에 자유롭게 각색·번역·공유할 수 있습니다.\n\n제작하신 모든 Mod는 개발자와 무관합니다.",
                        "Я поддерживаю и поощряю создание модов — как для добавления, так и для удаления контента.\nЭкспорт означает согласие с лицензией CC BY-NC-SA 4.0: вы можете свободно переводить, изменять и распространять моды с указанием авторства в некоммерческих целях под той же лицензией.\n\nВсе созданные вами моды никак не связаны с разработчиком.",
                        "Ich unterstütze und ermutige Modding – ob zum Hinzufügen oder Entfernen von Inhalten.\nMit dem Export stimmst du der Lizenz CC BY-NC-SA 4.0 zu: Du darfst Skripte frei anpassen, übersetzen und nicht-kommerziell unter Nennung des Originals und gleicher Lizenz teilen.\n\nAlle erstellten Mods stehen in keiner Verbindung zum Entwickler.",
                        "J’encourage la création de mods, qu’il s’agisse d’ajouter ou de retirer du contenu.\nL’exportation vaut acceptation de la licence CC BY-NC-SA 4.0 : vous pouvez adapter, traduire et partager librement à titre non commercial en citant l’œuvre d’origine et sous la même licence.\n\nTous les mods créés restent indépendants du développeur.",
                        "Apoyo y animo la creación de mods, ya sea para añadir o quitar contenido.\nAl exportar aceptas la licencia CC BY-NC-SA 4.0: puedes adaptar, traducir y compartir libremente sin fines comerciales, dando crédito y bajo la misma licencia.\n\nTen en cuenta que los mods que crees no tienen relación con el desarrollador.",
                        "Apoio e incentivo a criação de mods, seja para adicionar ou remover conteúdo.\nExportar implica concordar com a licença CC BY-NC-SA 4.0: você pode adaptar, traduzir e compartilhar sem fins comerciais, dando os devidos créditos e sob a mesma licença.\n\nObserve que todos os mods criados não têm vínculo com o desenvolvedor.",
                        "Подкрепям и насърчавам създаването на модове — както за добавяне, така и за премахване на съдържание.\nЕкспортирането означава съгласие с лиценза CC BY-NC-SA 4.0: можете свободно да адаптирате, превеждате и споделяте с некомерсиална цел при посочване на автора и същия лиценз.\n\nВсички създадени от вас модове нямат връзка с разработчика."
                    },
                },

                // Mod Manager UI
                ["tvri3lejpi3y20"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n30_mdvp"] = new[] { "返回", "返回", "Back", "戻る", "뒤로", "Назад", "Zurück", "Retour", "Volver", "Voltar", "Назад" },
                    ["n37_r581"] = new[] { "返回", "返回", "Back", "戻る", "뒤로", "Назад", "Zurück", "Retour", "Volver", "Voltar", "Назад" },
                    ["n42_r581-prompt"] = new[] { "搜索", "搜尋", "Search", "検索", "검색", "Поиск", "Suchen", "Rechercher", "Buscar", "Pesquisar", "Търсене" },
                    ["n45_r581"] = new[] { "上传我的模组", "上傳我的模組", "Upload My Mod", "マイModをアップロード", "내 모드 업로드", "Загрузить мой мод", "Meinen Mod hochladen", "Téléverser mon mod", "Subir mi mod", "Enviar meu mod", "Качи моя мод" },
                },
                ["tvri3lejpi3y21"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n16_r581-tips"] = new[]
                    {
                        "这个Mod位于你本地磁盘上。", "這個 Mod 位於你的本機磁碟上。", "This mod is stored on your local disk.",
                        "このModはローカルディスクに保存されています。", "이 모드는 로컬 디스크에 저장되어 있습니다.",
                        "Этот мод хранится на вашем локальном диске.", "Dieser Mod befindet sich auf deiner lokalen Festplatte.",
                        "Ce mod se trouve sur votre disque local.", "Este mod se encuentra en tu disco local.",
                        "Este mod está armazenado no seu disco local.", "Този мод се намира на локалния ви диск."
                    },
                },
                ["tvri3lejr5812p"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n10_r581"] = new[]
                    {
                        "这是一段文本描述", "這是一段文字描述", "Description", "説明文", "설명",
                        "Описание", "Beschreibung", "Description", "Descripción", "Descrição", "Описание"
                    },
                    ["n12_r581"] = new[] { "订阅", "訂閱", "Subscribe", "サブスクライブ", "구독", "Подписаться", "Abonnieren", "S’abonner", "Suscribirse", "Inscrever-se", "Абониране" },
                    ["n12_r581-texts_0"] = new[] { "取消订阅", "取消訂閱", "Unsubscribe", "登録解除", "구독 취소", "Отписаться", "Abbestellen", "Se désabonner", "Anular suscripción", "Cancelar inscrição", "Отписване" },
                    ["n12_r581-texts_def"] = new[] { "订阅", "訂閱", "Subscribe", "サブスクライブ", "구독", "Подписаться", "Abonnieren", "S’abonner", "Suscribirse", "Inscrever-se", "Абониране" },
                    ["n15_r581"] = new[] { "已订阅", "已訂閱", "Subscribed", "登録済み", "구독 중", "Вы подписаны", "Abonniert", "Abonné", "Suscrito", "Inscrito", "Абониран" },
                },

                // Error Dialog Default Header
                ["ylh3z341kfeq5"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    ["n0_kfeq"] = new[] { "这是一条报错信息！", "這是一條錯誤訊息！", "Error Info", "エラー情報", "오류 정보", "Ошибка", "Fehlermeldung", "Erreur", "Error", "Erro", "Грешка" },
                },
            };

        private static int Index(string lang)
        {
            if (string.IsNullOrEmpty(lang)) return 0;
            int idx = Array.IndexOf(Languages, lang);
            return idx >= 0 ? idx : 0;
        }

        internal static void Apply(string lang, Dictionary<string, Dictionary<string, string>> strings)
        {
            if (strings == null || string.IsNullOrEmpty(lang) || lang == "zh-CN") return;
            int idx = Index(lang);
            if (idx <= 0) return;

            foreach (var compEntry in Overrides)
            {
                if (!strings.TryGetValue(compEntry.Key, out var table) || table == null) continue;
                foreach (var keyEntry in compEntry.Value)
                {
                    var values = keyEntry.Value;
                    if (values == null || idx >= values.Length || string.IsNullOrEmpty(values[idx])) continue;
                    // Only override when key exists in the package table and is still untranslated/Chinese (or zh-TW Simplified)
                    if (table.TryGetValue(keyEntry.Key, out var current))
                    {
                        if (ShouldReplace(lang, current, values[0]))
                        {
                            table[keyEntry.Key] = values[idx];
                        }
                    }
                }
            }
        }

        internal static bool ShouldReplace(string lang, string current, string zhSource)
        {
            if (string.IsNullOrEmpty(current)) return true;
            if (string.Equals(current, zhSource, StringComparison.Ordinal)) return true;
            // Also catch partial Chinese leftovers such as ko "媚俗(Kitsch)" or en typos like "Subcribe"
            if (lang == "ko" && current.IndexOf('媚') >= 0) return true;
            if (lang == "ja" && current.IndexOf("媚俗", StringComparison.Ordinal) >= 0) return true;
            if (lang == "en" && current == "Subcribe") return true;
            if (lang != "zh-TW" && lang != "ja" && ContainsHanzi(current)) return true;
            return false;
        }

        private static bool ContainsHanzi(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u4E00' && c <= '\u9FFF') return true;
            }
            return false;
        }
    }
}
