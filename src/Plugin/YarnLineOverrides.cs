using System;
using System.Collections.Generic;

namespace L1nkO.PersonaRenamer
{
    internal static partial class YarnLineOverrides
    {
        // Per-(lang, lineId) full-line overrides for corrupted, hallucinated, or untranslated Yarn CSV rows.
        private static readonly Dictionary<string, Dictionary<string, string>> OverridesByLang =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["en"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    // Missing Aistalt: speaker prefix in Hachimide_Ha_Persuasion
                    ["line:0ef92da"] = "Aistalt: I'll let you in on a secret: we actually know the Purgatorium is scouring the whole world for you right now.",
                },
                ["fr"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    // Missing Aistalt: speaker prefixes in NoBody_1_WhyHate_Emp / NoBody_1_WhyHate_Kit
                    ["line:041431c"] = "Aistalt: En cours de confirmation... Tu ignores 3 autres solutions : le mal des transports dû au tangage du bateau de sable, se mordre la langue en mangeant, et la rage après s'être fait poser un lapin par un acheteur.",
                    ["line:02b805d"] = "Aistalt: Les résultats du scan indiquent : le tissu de la robe est une fibre synthétique bon marché, avec 4 traces de raccommodage, d'une valeur réelle inférieure à 20 Sawa.",
                    ["line:0e5c2d3"] = "Aistalt: Cause de l'écaillage de la paroi : exposée aux intempéries et au soleil toute l'année, et manque de fonds pour l'entretien de base.",
                    ["line:0144ca8"] = "Aistalt: Probabilité qu'il soit milliardaire : 0%. C'est juste un pauvre propriétaire de bateau de sable qui fait de petites affaires.",
                },
                ["bg"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    // 39 corrupted/hallucinated lines in Masturbator_2_SheAsk (raw CSV looped "Ай-Чан: Мастурбатор: Какъв е проблемът с теб?!")
                    ["line:0267d96"] = "Aistalt: Електрошок???",
                    ["line:03f36e8"] = "Aistalt: П-продължавайте……",
                    ["line:02cf564"] = "Aistalt: Самобръсначка!??",
                    ["line:0095daa"] = "Masturbator: Не обичам да ме драскат косми по краката и гърдите…… усеща се като гъсеници……",
                    ["line:02871dc"] = "Aistalt: Колко претенциозно създание!",
                    ["line:09fe573"] = "Masturbator: Мъжете са претенциозните! С момичета е супер! Не трябва да носиш нищо! И си се бръснат чинно!",
                    ["line:0127b83"] = "Masturbator: Само си режеш и изпиляваш ноктите предварително и си готова! Хотелът си има течен сапун! А аз мога и да си свия медицински ръкавици от болницата……",
                    ["line:08c26de"] = "Masturbator: Помислих си, че е ролева игра!",
                    ["line:0a1c25a"] = "Aistalt: Следващия път направо си облечи костюм на медицинска сестра за срещата!",
                    ["line:00efe89"] = "Aistalt: ………………Ъъ, това беше шега…… ъъ…… ох…………",
                    ["line:0b425be"] = "Masturbator: Другият проблем е, че трябва да се съобразявам с чувствата на момичетата и каките, трудно се свалят, а понякога дори парите не помагат……",
                    ["line:0868d7b"] = "Masturbator: Но Ай-Чан е различна, нали? При Ай-Чан силата на парите би трябвало да действа……",
                    ["line:0aeda0f"] = "Aistalt: Не, изкарваш ме все едно се продавам на улицата…… макар че по-нататък наистина ще продавам токени. Но дори да действаше, пак не мога реално да се намеся в реалния свят.",
                    ["line:0bee49b"] = "Masturbator: Ехехе, Ай-Чан е толкова умна, сигурна съм, че ще измисли нещо~",
                    ["line:09d53b0"] = "Masturbator: Между другото, ти нали си много добра в генерирането на текст и такива неща!",
                    ["line:0267ae4"] = "Aistalt: Макар че наистина е така, надявам се да не ме карате да правя текстов секс.",
                    ["line:0636a11"] = "Masturbator: Разбира се, че не, това е тема за по-нататък!",
                    ["line:0164b50"] = "Aistalt: Значи все пак влиза в обхвата на обсъждане……",
                    ["line:0e1d651"] = "Masturbator: Искам да ми помогнеш да напиша едно писмо!",
                    ["line:073ba02"] = "Aistalt: ……Писмо?",
                    ["line:005102b"] = "Aistalt: Тя наистина ли е толкова старомоден персонаж?",
                    ["line:0acc3da"] = "Aistalt: Ние не писахме ли вече едно писмо преди?",
                    ["line:0b2fe62"] = "Masturbator: Баща ми ми написа едно дълго и досадно писмо…… Нали ти казах преди, че след като избягах от вкъщи, го блокирах?",
                    ["line:047996d"] = "Masturbator: А той някак е разбрал адреса на хотела ми — сигурно го е чул от кака.",
                    ["line:0a45dcb"] = "Masturbator: И днес на рецепцията в хотела ме спряха и казаха, че има писмо за мен! Честно казано, вътре беше написано доста добре…… Онзи инатлив старец всъщност бил готов да ми направи отстъпка.",
                    ["line:00a4911"] = "Aistalt: А, това го направихме ние.",
                    ["line:02af7b8"] = "Aistalt: Тази сцена ми се струва много позната……",
                    ["line:063b5fc"] = "Aistalt: Макар да не знам подробностите, предполагам, че смятате да приемете извинението и условията му?",
                    ["line:0087582"] = "Masturbator: Да! Проблемът е, че вече го блокирах и да го добавя пак ще е прекалено неудобно!",
                    ["line:01407c4"] = "Masturbator: Затова си мислех дали и аз не мога да генерирам едно писмо и да му го пратя! Как ти се струва тази идея?",
                    ["line:0d81642"] = "Aistalt: Струва ми се доста неловка идея.",
                    ["line:035fba8"] = "Masturbator: Не те питам за това.",
                    ["line:03af044"] = "Aistalt: Ъъ…… значи искате да генерирам…… текста на писмото?",
                    ["line:0123785"] = "Masturbator: Да! Напиши го в моя стил! Накратко — приемам извинението, стига онзи дъртак да махне тези тъпи семейни правила и да ме остави да си наема квартира сама, няма повече да живея по хотели!",
                    ["line:0bc8941"] = "Aistalt: Разбрано. Имитирам тона на загрижена за баща си, но леко капризна и своенравна добра дъщеря……",
                    ["line:00fdb26"] = "Aistalt: Тя самата знае ли, че има такъв образ?",
                    ["line:0867605"] = "Aistalt: Баща ѝ иска да е такава.",
                    ["line:0b54bd4"] = "Aistalt: Готово е. Моля, прегледайте го.",
                    ["line:0c708e2"] = "Masturbator: Я да видя……",
                },
            };

        internal static bool TryGetOverride(string lang, string lineId, out string replacement)
        {
            replacement = null;
            if (string.IsNullOrEmpty(lang) || string.IsNullOrEmpty(lineId)) return false;
            string key = lineId.Trim();
            if (OverridesByLang.TryGetValue(lang, out var map) && map.TryGetValue(key, out replacement))
            {
                return true;
            }
            if (GeneratedByLang.TryGetValue(lang, out var genMap) && genMap.TryGetValue(key, out replacement))
            {
                return true;
            }
            return false;
        }
    }
}
