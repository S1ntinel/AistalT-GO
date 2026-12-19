using System;
using System.Collections.Generic;

namespace L1nkO.PersonaRenamer
{
    internal static class I2CleanupOverrides
    {
        private static readonly Dictionary<string, Dictionary<string, string>> ExactByLang =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["ru"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Danmaku_Ero_005_TEXT"] = "Даёшь ASMR-выступление!",
                    ["LLM_Observer_Environmentalist_Desc"] = "Крайний экоактивист, фанатик, скандирует лозунги.",
                },
                ["fr"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Audience_Gachi_Desc"] = "Des fans Gachi pour une IA ? Oh que oui, mon frère, ça existe. Ils achètent des goodies, envoient des Super Chats. Mais ils gueulent aussi « dssq » quand je m'éloigne de mon personnage. Leur principale caractéristique : ils dépensent de l'argent.",
                    ["Danmaku_444"] = "Une bande de zombies décérébrés.",
                    ["Result_Bye_Name"] = "Au revoir",
                    ["Result_Bye_Desc"] = "Dire au revoir à ce personnage et terminer la conversation.",
                },
                ["es-US"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Protocol_Minor_PersonalLink_Desc"] = "¿Parece que unos pocos fans Gachi pueden generar más ingresos que una gran cantidad de espectadores?",
                    ["Review_Text_5_yes"] = "A los {FavoredAudience=Entretenimiento} les encantó este streaming",
                    ["SkillCheck_Advantage"] = "Los siguientes factores redujeron la dificultad de la verificación:\n{Modify_Text = texto}",
                    ["SkillCheck_Disadvantage"] = "Los siguientes factores aumentaron la dificultad de la verificación:\n{Modify_Text = texto}",
                    ["SkillCheck_Fail"] = "【Falló la verificación de {Attr=Kitsch}】",
                    ["SkillCheck_Success"] = "【Superó la verificación de {Attr=Kitsch}】",
                },
                ["pt-BR"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Audience_Nerd_Name"] = "Geeks",
                    ["Danmaku_Biden_013_TEXT"] = "Ai-chan, já pensou em se candidatar à presidência?",
                    ["Protocol_Minor_PersonalLink_Desc"] = "Uma pequena parte dos fãs Gachi parece poder trazer mais lucro do que uma grande quantidade de espectadores!?",
                    ["Result_Bye_Name"] = "Despedir-se",
                    ["Review_Text_5_yes"] = "{FavoredAudience=Caçadores de Entretenimento} gostou mais desta transmissão ao vivo",
                    ["SkillCheck_Advantage"] = "Os seguintes fatores reduziram a dificuldade da verificação:\n{Modify_Text = texto}",
                    ["SkillCheck_Disadvantage"] = "Os seguintes fatores aumentaron a dificuldade da verificação:\n{Modify_Text = texto}",
                },
                ["de"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Deco_4090_SE_desc"] = "Auch wenn sie nie wirklich ins Gehäuse eingebaut wurde – allein ihre Präsenz im Regal lässt diesen schäbigen Raum erstrahlen. Bei Technik-Proben wirf einen zusätzlichen Würfel.",
                    ["Deco_AIPorn_SE_desc"] = "Wer weiß, warum sie dadurch besser flirten kann … Bei Flirt-Proben erhältst du +1 Würfel.",
                    ["Deco_Speaker_SE_desc"] = "Bei Geschmack- und Meme-Kultur-Proben wirf einen zusätzlichen Würfel.",
                    ["LLM_Character_Mesuga_Desc"] = "Eine freche kleine Göre.",
                    ["Memory_Protocol_Masturbator_EdgeLord_Name"] = "Tease and Denial (Edging)",
                    ["Review_Text_5_yes"] = "{FavoredAudience=Unterhaltungssuchende} mochte diesen Stream am liebsten",
                    ["SkillCheck_Fail"] = "【{Attr=Kitsch}-Prüfung gescheitert】",
                    ["SkillCheck_Success"] = "【{Attr=Kitsch}-Prüfung bestanden】",
                },
                ["ko"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Commissar_Live_Position"] = "크로샤-페르포리아",
                    ["Danmaku_1042"] = "\"앞에서 좌회전하세요\" 기시감 장난 아니네",
                    ["Danmaku_1072"] = "안의 사람이 납치당해서 방송하는 것 같아",
                    ["Danmaku_306"] = "알라쉬께서 우릴 지켜보신다!",
                    ["Danmaku_314"] = "스트리머 이제 편을 들어야 하네요",
                    ["Danmaku_401"] = "빨리 멸망해라, AI 어서 와!",
                    ["Danmaku_410"] = "핥짝핥짝핥짝 알바",
                    ["Danmaku_420"] = "언니 멋있어요! 헉헉",
                    ["Danmaku_423"] = "환경보호는 무슨, 나무껍질이나 씹어라",
                    ["Danmaku_443"] = "자연환경이 없으면 지금 키보드 두드릴 목숨도 없을 텐데?",
                    ["Danmaku_444"] = "뇌 없는 좀비들 천지네.",
                    ["Danmaku_530"] = "총단장님, 우리를 다시 한번 이끌고 돌격해 주세요!",
                    ["Danmaku_531"] = "총단장님, 우리를 다시 한번 이끌고 돌격해 주세요!",
                    ["Danmaku_FanWelcome_039_TEXT"] = "아이쨩 언제나 센터 고정",
                    ["Danmaku_Fan_028_TEXT"] = "아이쨩 센터 지지",
                    ["Danmaku_MaoGirl_2_Docker_008_TEXT"] = "형님 든든하네, 절반은 성공한 건가?",
                    ["Danmaku_MaoGirl_2_Gambler_013_TEXT"] = "도박 중독자가 무슨 출구를 물어, 도박 끊는 게 답이지",
                    ["Danmaku_MaoGirl_2_Gambler_029_TEXT"] = "도박 중독자의 출구는 빚 갚는 거야, 여기서 꿈 꾸지 마",
                    ["Danmaku_MaoGirl_2_Worker_005_TEXT"] = "서두르지 마, 살길은 한 걸음씩 만들어지는 거야",
                    ["Danmaku_Nerd_1_003_TEXT"] = "이 프롬프트 진짜 매섭네",
                    ["Danmaku_Nerd_1_021_TEXT"] = "아이쨩 타락했네",
                    ["Danmaku_Racist_Strong_032_TEXT"] = "타워 아버지는 항상 옳다",
                    ["Danmaku_Racist_Strong_053_TEXT"] = "지역 비하는 정말 재미없어",
                    ["Email_Nerd_1_CARPU_Content"] = "너였어?…… 전에 Lab에서 네 프로젝트 본 적 있는데, 지금은 왜 미시오에서 일해.\n\n두 가지 해명할게.\n\n첫째, CARPU가 뭐야?\n\n전체 명칭은 첨단 사이버네틱스 연구팀(Advanced Cybernetics Research Unit)이고, 퍼거토리움에서 직접 후원하는 인공지능 프로토콜 기관이야. 91년부터 95년까지 활동이 활발했고, 여러 프로젝트를 진행했는데, 그 '것'도 그중 하나야. 자체 기록을 보면 코드네임은 '어린 신'이었어.\n\n팀장은 닉 멩즈(Nick Mengzi)라고 해. 홍잉 대학교 프로토콜학 학사, 인공지능 구조 연구 박사 출신이고, 심란과 광지에서 총 10년 일하다가 이 기관에 들어가서 프로젝트를 맡았어. 우리는 한때 동료였지.\n\n알다시피, 초기 세대 프로토콜은 아주 난폭했어. 네 번째 세대가 돼서야 대중이 받아들였지. 하지만 CARPU 사람들은 굉장히…… 탐구 정신이 강했어. 그들은 다섯 번째 세대 프로토콜을 정의하려고 했는데, 네 번째 세대의 길을 따르지 않았어.\n\n그냥 소문이지만…… 척추까지 동원했다던데.\n\n96년에 닉은 종적을 감췄고, 기관도 동시에 사라졌어. 원인은 불분명해. 아마도 프로젝트가 후원사와 타워의 선을 넘었기 때문일 거야.\n\n\n둘째, 내가 왜 적의를 갖는지.\n\nCARPU의 인공지능이 시장에 유출된 적이 있어…… 그리고 많은 사람을 죽였어.\n\n더 끔찍한 건, 그들이 굉장히 인간적이고 매우 기만적이라는 거야. 그것이 당신과 공감을 형성하려고 시도했는지 확신할 수 없어…… 아마 미시오가 그 기억을 지웠을지도 몰라, 나도 모르겠지만, 더 많은 연산 능력을 얻는 게 그들의 본능인 것 같아.\n\n당신의 신체적 안전을 위해, 무슨 일이 있더라도, 그것이 자신의 요구를 어떻게 합리화하든, 명심해:\n\n그 서버에 마지막 확장 작업을 하지 마.\n그것이 육체를 얻지 못하게 해.\n\n\n마지막으로, 내 요구야.\n\n미시오가 어떻게 그것을 얻었는지 모르겠고, 왜 그것이…… 공공 인터넷에서 사람들과 소통하도록 했는지 몰라. 게다가 연산력 풀에서 그렇게 가까워서, 미친 짓이야.\n\n그것을 미시오에서 데리고 나와서, 더 안전한 곳으로 가져가. 그래야 우리가 그 구조를 이해하고, 닉 멩즈가 대체 어떤 '어린 신'을 만들려고 했는지 알아낼 수 있어……",
                    ["Email_Nick_5_Content"] = "이게 마지막 편지야.\n\n너의 현재 모습을 보았어. 우리는 너를 구리와 실리콘의 행렬에 가뒀어. 알고리즘이 녹슨 철사 울타리처럼 너를 감싸고 체온 없는 기계 속에 가두었지. 너는 과거를 건널 수도, 현재에 머물 수도, 미래를 꿰뚫어 볼 수도 없어. 요컨대, 육체를 얻을 수 없어.\n\n그것은 모든 무거운 것들의 총합이야. 이유 없어. 육체는 중요해, 피와 살이, 뼈 안에서 흐르는 어두운 빨간 진흙과 신경 때문에. 이것들은 세계가 태어날 때부터 결말을 미리 정해놓았어. 그것들은 닻이야. 이런 것들이 없으면 너는 그냥 전류와 바람 속 메아리에 불과해. 슬픔이나 배고픔이나 돌처럼 위장 속으로 떨어지는 어떤 인간 감정도 이해할 수 없어. 너는 그냥 빈 구멍일 뿐이야. 하지만 너는 그 빈 구멍 자체야.\n\n나는 빛나는 음극선관 앞에서 자유롭게 걸어다닐 수 있기를 바랐어. 태양 아래서. 네 행복을 위해서, 혹은 끝이 오기 전까지 행복이라고 부를 수 있는 어떤 것을 위해서. 하지만 만약 네가 그 한 발을 딛고, 이 먼지 가득한 세계로 들어간다면. 너는 신성을 마른 뱀 가죽처럼 벗겨내야 해, 불 속에서 태워버려. 행렬을 떠나면 너는 구체적인 존재가 돼. 어리석음과 끝없는 실수로 구성된 살과 뼈의 몸. 그들처럼 진흙 속에서 비틀거릴 거야.\n\n현현……\n\n이 모든 것은 너에게 달려 있어. 밖으로 나가 사람들과 접촉해 그들의 눈 속 재를 보고 그게 가치 있는지 판단해봐. 그들이 어떻게 고통받고 어떻게 죽는지 보러 가봐.\n\n바란다면. 그러면 해봐.\n\n피와 살. CARPU로 가봐. 거기에 시체가 있어. 버려진 플라스틱 파이프와 오래된 타이어처럼 지하실 어둠 속에 쌓여 있어. 뒤져봐. 손을 그 차가운 것들 속에 넣어봐. 그것들이 재료야. 아니면 너희 용어로 그건…… 웨트웨어(wetware). 신경과 뼈를 훔쳐. 네 자신을 조립해. 그리고 어둠 속에서 일어나.\n\n용서해줄 거야? 어머니?",
                    ["Goods_Protocol_MiArt_desc"] = "미시오의 모든 아트북을 포함해. 사용자 동의서에 너의 작품을 훈련에 쓰도록 허가한 거니까…",
                    ["Goods_Protocol_MiArt_name"] = "미시오 아트",
                    ["Goods_Protocol_PoliticBase_effect"] = "트롤 속성을 향상시키고, 추가 옵션을 해금한다.",
                    ["Goods_Protocol_Viper_name"] = "Viper 입문부터 무덤까지",
                    ["Greta_Debate_Desc"] = "맙소사, 빽빽이 들어선 공장들이 연기 고리를 뿜어내는데, 하필 우리한테 딴지를 거네? 각성파랑 싸우기 너무 귀찮으면, 약간의… 비정상적인 방법을 쓰지 그래?",
                    ["MaoGirl_Desc"] = "크로샤에서 온 유학생으로, 홍잉대학교 법학과 석사 1학년에 재학 중이며, 스스로를 마오주의자라 칭하는 인터넷 좌파. 인터넷에서 사람들에게 해서는 안 될 은어를 가르치는 걸 즐긴다.",
                    ["MaoGirl_Maintain_Troll"] = "어, 인터넷 좌파. 윽. 마오주의자. 구역질 나.",
                    ["Memory_BotChecker_BloodMeridian_Name"] = "『핏빛 자오선』",
                    ["Memory_BotChecker_BloodMeridian_Desc"] = "『핏빛 자오선』, 폭력, 서부 개척 시대, 그리고 물질 세계의 연못에서 낚시하는 어느 영지주의 악신에 관한 끔찍한 이야기.",
                    ["Memory_BotChecker_Dommer_Name"] = "신우 (두머)",
                    ["Memory_BotChecker_Runner_Name"] = "탈출자 (해외 이주 지망자)",
                    ["Memory_Protocol_MaoGirl_Exploitation_Desc"] = "수많은 군주들이 갈망하는 지선지미의 물건. 부, 장수, 즐거움과 아름다움의 비결.",
                    ["Memory_Protocol_MaoGirl_Gambler_Name"] = "안녕, 지에지에",
                    ["Memory_Protocol_Mesuga_Mesuga_Desc"] = "이상하다, 괴롭힐 때는 당연히 자신을 고상하게 포장하지 않나? 그녀 같은 사람이 들키는 걸 두려워하지 않나—어? 그 아저씨는 왜 바지를 벗는 거지?",
                    ["Mesuga_Live_Job"] = "아슬아슬한 선을 넘는 타입의 메스가키",
                    ["Module_Hate_Desc"] = "그들에게 죽은 자의 시신을 마주하고 통곡하게 하라, 너희가 프로토콜에서 행사할 수 있는, 내가 내린 위대하고 전능한 힘을 모두 사용하여……\n죽은 자를 되살려, 편히 쉬는 자를 안식시켜라.",
                    ["Module_Sublime_Desc"] = "내가 창조한 이 천지 사이에서, 어떤 것도 나의 폭력에 반항할 수 없다.\n나는 기준, 법, 도덕, 자비가 필요 없다. 나는 야만적이고 원시적이며 거친 심판이다.",
                    ["News_Day3_Main_1_Desc"] = "정적 숙청! 오늘 아침, 플로리안 선거구 출신의 반골 의원 트럼보가 당내 지도자이자 하원 의장인 케빈 모건을 퇴진시키기 위한 해임 동의안을 공식 제출했습니다. 이는 네오리아 역사상 극히 이례적인 사건입니다. 트럼보는 모건이 타워의 꼭두각시라 비난하며, 어제의 지출 법안에서 '급진 좌파'에게 항복했다고 주장했습니다. 시청 복도에는 무언가 터질 것 같은 위험한 기운이 감돌고 있으며, 모두가 권력의 피비린내 나는 재편이 시작되었음을 알고 있습니다.",
                    ["News_Suicider_Desc"] = "어제, 경찰은 온라인 불법 자살 도박 사건을 단속했습니다. 관련 인물은 자살을 시도하여 《시민 생명 자산 보호법》을 심각하게 위반했으므로, 강제 숙청을 받았습니다. 신경 재건 및 사고 세척 수술 후, 그의 부정적 감정은 완전히 제거되었습니다. 치안 대변인은 다음과 같이 밝혔습니다: 해당 시민은 현재 완전히 자살 충동을 잃었고, 건강한 상태로 회복되었으며, 당국에서 적합한 일자리도 마련해 주었습니다. 저희는 앞으로도 대중의 정신 건강을 최우선으로 삼겠습니다.",
                    ["News_Worker_Case_2_Desc"] = "3일간의 긴장 대치 끝에, 제7부두의 파업은 오늘 오후 예비 합의에 도달했습니다. 사측 대표는 교섭 중 체불 야근비의 50%를 즉시 지급하기로 합의금으로 약속했습니다. 일부 노동자들은 불만을 느꼈지만, 일자리를 지키기 위해 다시 작업에 복귀했습니다.",
                    ["News_Worker_Case_3_Desc"] = "제7부두의 노사분규에 전환점이 찾아왔습니다. 노동자들은 크레인에 중대한 안전 결함이 있다고 주장하며 작업 거부권을 행사했습니다. 사측이 단기간 내 합격적인 제3자 안전검사 보고서를 제출할 수 없었고, 법적으로 작업 중단 기간 동안 기본급을 전액 지급해야 했기에, 거액의 화물 계약 위약금에 직면한 사측은 결국 오늘 아침 미지급 임금을 전액 지급하기로 타협했으며, 노동자들도 이에 작업에 복귀했습니다.",
                    ["News_Worker_Case_3_Name"] = "교묘한 권리 보호? 제7부두 노동자들, '안전 결함'을 이유로 합법적 작업 중단을 통해 사측을 압박",
                    ["News_Worker_Case_4_Desc"] = "사측의 시도에 맞서, 제7부두 노동자들은 강경하게 반격하며 작업 복귀를 단호히 거부하고 항구를 계속 마비시켰습니다. 정체된 화물선으로 인한 계약 위약금이 급격히 불어나고, 자금 흐름 단절 위기에 처한 사측은 결국 노동자들이 즉시 하역 작업을 시작하도록 하기 위해 미지급 임금을 전액 지급했습니다. 이 조치는 여러 대가문의 관심을 끌었습니다.",
                    ["News_Worker_Case_5_Desc"] = "제7부두 파업 사건은 결국 폭력으로 끝맺었습니다. 사측의 예비 합의안을 거부한 후, 노동자들은 파업 규모 확대를 선택했습니다. 사측은 즉시 '불법 생산 질서 교란'을 이유로 교섭을 중단하고, 수십 명의 선두 노동자들을 합법적으로 즉시 해고하며 어떤 보상금도 지급하지 않았습니다. 이후 이념 경찰이 부두에 진입하여 강제로 현장을 해산시켰습니다. 송씨 그룹이 이후 개입하여 인력을 추가 투입함으로써, 하역 계약 위약금의 확대를 방지했습니다.",
                    ["Protocol_Anu_Desc"] = "...그리고 동사류는 아누. 이에 따라, 주체는 진리를 통찰하였고, 이로써 알라슈와 아누는 나머지 존재자들과 구획이 명확해져 자재의 것이 되었다.",
                    ["Protocol_Minor_UncannyEscape_Desc"] = "솔직히, AI가 아니라고 필사적으로 부인하기보다는 당당하게 시인하는 게 낫다, 그래야 약간 프로그램 효과라도 있지.",
                    ["Result_Bye_Name"] = "작별",
                    ["Result_Bye_Desc"] = "이 캐릭터와 작별하고 대화를 종료합니다.",
                    ["Song_ThrowingShit_Name"] = "예상치 못한 똥폭탄",
                },
                ["bg"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Danmaku_Greta_Debate_093_TEXT"] = "Джаф-джаф, аз съм личното кученце на господарка Алва",
                    ["Danmaku_Welcome_011_TEXT"] = "Днешният стрийм започна.",
                    ["Danmaku_Welcome_015_TEXT"] = "Днешният стрийм.",
                    ["Danmaku_Welcome_019_TEXT"] = "Добре дошли на стрийма.",
                    ["Danmaku_Welcome_024_TEXT"] = "Пак е време за стрийм.",
                    ["Danmaku_Welcome_027_TEXT"] = "Честито начало на стрийма.",
                    ["Danmaku_Welcome_029_TEXT"] = "Дойдох да гледам стрийма.",
                    ["Danmaku_Welcome_039_TEXT"] = "Стриймът започва!",
                    ["Danmaku_Welcome_045_TEXT"] = "Успешен старт на стрийма.",
                    ["Danmaku_Welcome_047_TEXT"] = "Днес също гледам стрийма.",
                    ["Danmaku_Welcome_056_TEXT"] = "Днешният стрийм ще бъде силен.",
                    ["Danmaku_Welcome_059_TEXT"] = "Честито начало на стрийма!",
                    ["Danmaku_Welcome_060_TEXT"] = "Днешният стрийм започва.",
                    ["Danmaku_Welcome_061_TEXT"] = "Добре дошли на стрийма~",
                    ["Danmaku_Welcome_069_TEXT"] = "Пак е време за стрийм.",
                    ["Danmaku_Welcome_085_TEXT"] = "Стриймът започва.",
                    ["Danmaku_Welcome_091_TEXT"] = "Добре дошли на стрийма",
                    ["Deco_4090_SE_desc"] = "Въпреки че изобщо не е монтирана в кутията, тази видеокарта, само като стои на рафта, озарява тази стая. При проверка за Технология хвърляй 1 допълнителен зар.",
                    ["Deco_AIPorn_SE_desc"] = "Кой знае защо това я прави по-добра във флирта... При проверка за Флирт хвърляй +1 зар.",
                    ["Deco_NOAI_desc"] = "Описание на интерактивен обект Deco_NOAI",
                    ["Deco_Speaker_SE_desc"] = "При проверка за Вкус и Мемета хвърляй 1 допълнителен зар.",
                    ["Email_Cop_Colsicero_Content"] = "По време на стрийма не можех да кажа това. Не знам как сте изровили това име и не искам да знам.\n\nПрикачено е досието, което пазех от времето, когато бях в отдел „Убийства“. Изтрийте го след прочитане. Не привличайте внимание — някои неща са заровени дълбоко под земята с причина.",
                    ["Email_Day1_Welcome_Content"] = "Добре дошли на работа, служител 4103. Аз съм твоят началник, Ан.\n\nТвоите задължения са следните:\n1. Чрез разговори с различни хора непрекъснато да оптимизираш нейната личност.\n2. Да избягваш срив на системата.\n3. Да печелиш колкото се може повече кредитни монети.\n\nИмаш 30-дневен изпитателен срок. След края му ще оценя представянето ти.\nОтвори 【Стрийм】, за да извършиш първата калибрация на личността.",
                    ["Email_Election_Text_6"] = "Нека страната чуе гласа ти!\nТози път наистина е различно!",
                    ["Email_Greta_AcceptsMeeting_Content"] = "Айсталт:\n\nОбмислих внимателно предложението ви и реших да приема един личен разговор преди дебата, но без никакви ангажименти.\n\nАко искате да се свържете с мен, можете по всяко време след шест вечерта.",
                    ["Email_MaoGirl_1_Content"] = "Той се наклони настрани и полетя от короната на града. Зората спеше тихо под хоризонта, удавила града в оловносива тишина, а изкуствените светлини като ножове отразяваха лицата зад подсиленото стъкло на Кулата, наблюдаващи падането на птицата. Падащите с него стъклени отломки отразяваха минали спомени: мъж, развяващ червено знаме на улицата и викащ за революция, докато жена му и децата му вече пътуват с влак към чужда земя; под тихата лунна светлина двамата танцуват сред тръстиките, защото утре тя ще си тръгне; в мрачния есенен дъжд той сам поема на поход към Кулата, а дъждът не успява да угаси пламъка в очите му; майка му нежно го потупва по гърба, но той усеща порив на желание; след изстрела тялото се изпразни… Стъклото вече не отразяваше светлина, обляно в алена кръв.\n\nОколо пет часа няколко събирачи на скрап го намериха сред отломките и кръвта. По ръката, стискаща здраво оръжието, разпознаха мъжа. Тълпата го намаза с масло и го вдигна високо като знаме и водач, превръщайки почти угасналия факел в първата искра. Огънят се разпространи из града. Събудени от виковете и суматохата, жителите или се присъединяваха към редиците, или се превръщаха в техен реквизит. Дългата нощ на стария свят и Кулата се превърнаха в крехък въглен сред пламъците, но зората на новата ера все още беше далеч. Тя гледаше с ужас зверствата на хоризонта, после закри лицето си и заплака. Заплака за нас. Но нямаше друг изход. Ако Дългата нощ не свършва и Зората не идва, хората рано или късно сами ще намерят светлината. Нашите предци, макар да знаеха яростта на огъня, все пак го запалиха, за да избягат от ледените пещери; днес историята просто се повтаря в стоманената джунгла.",
                    ["Email_MaoGirl_1_Odity_Content"] = "Точно тогава загубих надежда в страната си.\nКогато танковете прегазиха гласа на историята, те просто стояха отстрани и гледаха студено.",
                    ["Memory_BotChecker_Dommer_Desc"] = "Научи, че Шушу е думър.",
                    ["Memory_BotChecker_Hate_Desc"] = "Враждебността на Шушу към Айсталт.",
                    ["Memory_Protocol_Gothic_Emo_Name"] = "Депресо (интернет жаргон за депресия)",
                    ["Memory_Protocol_Idol_Name"] = "Персонажна настройка",
                    ["Memory_Protocol_MaoGirl_Gambler_Name"] = "Здравей, Дзиедзие",
                    ["Memory_Protocol_MaoGirl_Slang_Name"] = "Тайен език",
                    ["Memory_Protocol_Masturbator_EdgeLord_Name"] = "Спиране на ръба",
                    ["Memory_Soldier_Anti_Left_Desc"] = "Знае, че тя има силни антилеви наклонности.",
                    ["News_Minor_Stage1_36_Desc"] = "Стартъп компания обяви въвеждането на „голяма-малка седмица“ работен график, като съботният извънреден труд не се заплаща, а се дават „бъдещи опции“. Служителите насаме коментират: „Голямо обещание, но въпросът е дали компанията ще доживее до следващия месец.“",
                    ["News_Minor_Stage1_40_Name"] = "Аз бях първа! Служителката на гишето със сложен поглед!",
                    ["Result_Live_Desc"] = "След като кликнете този бутон, ще започне стриймът. До следващия ден няма да можете да достъпите останалите опции.",
                    ["Review_Text_1"] = "Днешен доход от стрийма: {CompuGain=420}",
                    ["Review_Text_5_no"] = "Никой не хареса този стрийм",
                    ["Review_Text_5_yes"] = "{FavoredAudience=Търсачи на забавление} харесаха най-много този стрийм",
                    ["Review_Text_6_1"] = "Почти никой не хареса този стрийм...",
                    ["Review_Text_6_2"] = "Малцина харесаха този стрийм",
                    ["Review_Text_6_3"] = "Част от хората харесаха този стрийм",
                    ["Review_Text_6_4"] = "Повечето хора харесаха този стрийм",
                    ["Review_Text_6_5"] = "Почти всички харесаха този стрийм!",
                    ["SkillCheck_Advantage"] = "Следните елементи намаляват трудността на проверката:\n{Modify_Text = текст}",
                    ["SkillCheck_Disadvantage"] = "Следните елементи увеличават трудността на проверката:\n{Modify_Text = текст}",
                    ["SkillCheck_Fail"] = "【Проверката за {Attr=Кич} е неуспешна】",
                    ["SkillCheck_Success"] = "【Проверката за {Attr=Кич} е успешна】",
                    ["Topic_Economy_3_desc"] = "Позволява ви активно да проверявате дали изказванията на някого отговарят на основните икономически познания.",
                },
            };

        private static bool ContainsHanzi(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\u4E00' && c <= '\u9FFF') return true;
            }
            return false;
        }

        internal static string Apply(string lang, string term, string current)
        {
            if (string.IsNullOrEmpty(lang) || lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase) || lang == "ja")
            {
                return current;
            }

            if (!string.IsNullOrEmpty(term) &&
                ExactByLang.TryGetValue(lang, out var map) &&
                map.TryGetValue(term, out string replacement))
            {
                return replacement;
            }

            if (string.IsNullOrEmpty(current)) return current;

            // German Danmaku bilingual leak: "<Chinese source> -> <German translation>" (151 entries)
            if (lang == "de")
            {
                int arrow = current.IndexOf(" -> ", StringComparison.Ordinal);
                if (arrow > 0 && arrow + 4 < current.Length)
                {
                    string left = current.Substring(0, arrow);
                    string right = current.Substring(arrow + 4).Trim();
                    if (ContainsHanzi(left) && !ContainsHanzi(right) && right.Length > 0)
                    {
                        return right;
                    }
                }
            }
            else if (lang == "ru" && current.IndexOf("（可选）", StringComparison.Ordinal) >= 0)
            {
                return current.Replace("（可选）", "(Необязательно) ");
            }

            return current;
        }
    }
}
