using System.Collections.Generic;

namespace SilksongCrestChoice
{
    /// <summary>Keys for the texts of the selection screen that the game has no sheet entry for.</summary>
    internal enum ModTextKey
    {
        Title,
        Back,
        Challenge,
        ChallengeDescription,
        VariantNormal,
        VariantEvolution1,
        VariantEvolution2,
        VariantCursed,
        VariantCloakless,
        CursedFlavor,
        CloaklessFlavor
    }

    /// <summary>
    /// Translations for selection-screen strings that are not crest names or
    /// crest descriptions (those come from the game's own sheets, see
    /// <see cref="GameLocalization"/>).
    ///
    /// CursedFlavor and CloaklessFlavor are Hornet's own lines, copied from the
    /// game's official translations (Belltown/GREETER_CURSED and
    /// Wanderers/GRINDLE_SLAB_MEET). They are embedded because they are single
    /// pages of longer dialogues and cannot be cut out of the sheets reliably.
    /// </summary>
    internal static class ModText
    {
        private const string FallbackLanguage = "EN";

        private static readonly Dictionary<string, Dictionary<ModTextKey, string>> Translations =
            new Dictionary<string, Dictionary<ModTextKey, string>>
        {
            {
                "EN", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Choose your crest" },
                    { ModTextKey.Back, "Back" },
                    { ModTextKey.Challenge, "Challenge" },
                    { ModTextKey.ChallengeDescription, "Good luck — you’ll need it" },
                    { ModTextKey.VariantNormal, "Normal" },
                    { ModTextKey.VariantEvolution1, "Evolution 1" },
                    { ModTextKey.VariantEvolution2, "Evolution 2" },
                    { ModTextKey.VariantCursed, "Cursed" },
                    { ModTextKey.VariantCloakless, "Cloakless" },
                    { ModTextKey.CursedFlavor, "A parasite has taken root inside me, one I can not remove through strength alone." },
                    { ModTextKey.CloaklessFlavor, "They’ll not get the chance. I will reclaim my belongings and leave this grim place with haste." }
                }
            },
            {
                "FR", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Choisissez votre emblème" },
                    { ModTextKey.Back, "Retour" },
                    { ModTextKey.Challenge, "Défi" },
                    { ModTextKey.ChallengeDescription, "Bonne chance — vous en aurez besoin" },
                    { ModTextKey.VariantNormal, "Normal" },
                    { ModTextKey.VariantEvolution1, "Évolution 1" },
                    { ModTextKey.VariantEvolution2, "Évolution 2" },
                    { ModTextKey.VariantCursed, "Maudit" },
                    { ModTextKey.VariantCloakless, "Sans cape" },
                    { ModTextKey.CursedFlavor, "Un parasite s’est insinué en moi, et je ne peux pas l’extirper en utilisant simplement ma force..." },
                    { ModTextKey.CloaklessFlavor, "Ils n’en auront pas l’occasion. Je vais récupérer ce qui m’appartient et m’enfuir rapidement de cet endroit sinistre." }
                }
            },
            {
                "DE", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Wähle dein Wappen" },
                    { ModTextKey.Back, "Zurück" },
                    { ModTextKey.Challenge, "Herausforderung" },
                    { ModTextKey.ChallengeDescription, "Viel Glück — du wirst es brauchen" },
                    { ModTextKey.VariantNormal, "Normal" },
                    { ModTextKey.VariantEvolution1, "Entwicklung 1" },
                    { ModTextKey.VariantEvolution2, "Entwicklung 2" },
                    { ModTextKey.VariantCursed, "Verflucht" },
                    { ModTextKey.VariantCloakless, "Ohne Umhang" },
                    { ModTextKey.CursedFlavor, "In mir hat sich ein Parasit eingenistet, und aus eigener Kraft kann ich mich seiner nicht erwehren." },
                    { ModTextKey.CloaklessFlavor, "Die Gelegenheit werden sie nicht bekommen. Sobald ich meine Besitztümer zurückerlangt habe, werde ich diesen düsteren Ort in aller Eile verlassen." }
                }
            },
            {
                "ES", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Elige tu emblema" },
                    { ModTextKey.Back, "Atrás" },
                    { ModTextKey.Challenge, "Desafío" },
                    { ModTextKey.ChallengeDescription, "Buena suerte: la necesitarás" },
                    { ModTextKey.VariantNormal, "Normal" },
                    { ModTextKey.VariantEvolution1, "Evolución 1" },
                    { ModTextKey.VariantEvolution2, "Evolución 2" },
                    { ModTextKey.VariantCursed, "Maldito" },
                    { ModTextKey.VariantCloakless, "Sin capa" },
                    { ModTextKey.CursedFlavor, "Un parásito ha echado raíces dentro de mí, y no puedo extirparlo solo con la fuerza." },
                    { ModTextKey.CloaklessFlavor, "No tendrán la oportunidad. Recogeré mis pertenencias y abandonaré este lúgubre lugar cuanto antes." }
                }
            },
            {
                "IT", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Scegli il tuo stemma" },
                    { ModTextKey.Back, "Indietro" },
                    { ModTextKey.Challenge, "Sfida" },
                    { ModTextKey.ChallengeDescription, "Buona fortuna — ne avrai bisogno" },
                    { ModTextKey.VariantNormal, "Normale" },
                    { ModTextKey.VariantEvolution1, "Evoluzione 1" },
                    { ModTextKey.VariantEvolution2, "Evoluzione 2" },
                    { ModTextKey.VariantCursed, "Maledetto" },
                    { ModTextKey.VariantCloakless, "Senza mantello" },
                    { ModTextKey.CursedFlavor, "Un parassita si è insediato dentro di me, e non posso rimuoverlo con la sola forza." },
                    { ModTextKey.CloaklessFlavor, "Non ne avranno la possibilità. Mi riprenderò i miei averi e lascerò questo triste posto in fretta." }
                }
            },
            {
                "PT", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Escolha seu emblema" },
                    { ModTextKey.Back, "Voltar" },
                    { ModTextKey.Challenge, "Desafio" },
                    { ModTextKey.ChallengeDescription, "Boa sorte — você vai precisar" },
                    { ModTextKey.VariantNormal, "Normal" },
                    { ModTextKey.VariantEvolution1, "Evolução 1" },
                    { ModTextKey.VariantEvolution2, "Evolução 2" },
                    { ModTextKey.VariantCursed, "Amaldiçoado" },
                    { ModTextKey.VariantCloakless, "Sem capa" },
                    { ModTextKey.CursedFlavor, "Um parasita se abrigou dentro de mim, que não posso remover apenas com força." },
                    { ModTextKey.CloaklessFlavor, "Eles não terão a chance. Recuperarei meus pertences e partirei rapidamente deste lugar sinistro." }
                }
            },
            {
                "RU", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "Выберите свой герб" },
                    { ModTextKey.Back, "Назад" },
                    { ModTextKey.Challenge, "Испытание" },
                    { ModTextKey.ChallengeDescription, "Удачи — она вам понадобится" },
                    { ModTextKey.VariantNormal, "Обычный" },
                    { ModTextKey.VariantEvolution1, "Эволюция 1" },
                    { ModTextKey.VariantEvolution2, "Эволюция 2" },
                    { ModTextKey.VariantCursed, "Проклятый" },
                    { ModTextKey.VariantCloakless, "Без плаща" },
                    { ModTextKey.CursedFlavor, "Во мне поселился паразит, и своими силами избавиться от него я не могу." },
                    { ModTextKey.CloaklessFlavor, "У них не будет такой возможности. Я заберу свои вещи и покину это мрачное место как можно скорее." }
                }
            },
            {
                "JA", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "紋章を選択" },
                    { ModTextKey.Back, "戻る" },
                    { ModTextKey.Challenge, "チャレンジ" },
                    { ModTextKey.ChallengeDescription, "幸運を祈る ― 必要になるだろう" },
                    { ModTextKey.VariantNormal, "通常" },
                    { ModTextKey.VariantEvolution1, "進化 1" },
                    { ModTextKey.VariantEvolution2, "進化 2" },
                    { ModTextKey.VariantCursed, "呪い" },
                    { ModTextKey.VariantCloakless, "マントなし" },
                    { ModTextKey.CursedFlavor, "寄生虫がわたしの中に巣食っていて、体力だけではこれを打ち破れないの。" },
                    { ModTextKey.CloaklessFlavor, "そんなことはさせないわ。自分の持ち物を回収したら、すぐにこの陰気な場所を出るつもり。" }
                }
            },
            {
                "KO", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "문장을 선택하세요" },
                    { ModTextKey.Back, "뒤로" },
                    { ModTextKey.Challenge, "도전" },
                    { ModTextKey.ChallengeDescription, "행운을 빕니다 — 필요할 겁니다" },
                    { ModTextKey.VariantNormal, "일반" },
                    { ModTextKey.VariantEvolution1, "진화 1" },
                    { ModTextKey.VariantEvolution2, "진화 2" },
                    { ModTextKey.VariantCursed, "저주" },
                    { ModTextKey.VariantCloakless, "망토 없음" },
                    { ModTextKey.CursedFlavor, "기생충이 제 안에 뿌리를 내려 제 힘만으론 제거할 수 없습니다." },
                    { ModTextKey.CloaklessFlavor, "그럴 일은 없어. 난 내 물건을 되찾아서 빨리 이 음침한 곳을 나갈 테니까." }
                }
            },
            {
                "ZH", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "选择你的纹章" },
                    { ModTextKey.Back, "返回" },
                    { ModTextKey.Challenge, "挑战" },
                    { ModTextKey.ChallengeDescription, "祝你好运——你会需要的" },
                    { ModTextKey.VariantNormal, "普通" },
                    { ModTextKey.VariantEvolution1, "进化 1" },
                    { ModTextKey.VariantEvolution2, "进化 2" },
                    { ModTextKey.VariantCursed, "诅咒" },
                    { ModTextKey.VariantCloakless, "无披风" },
                    { ModTextKey.CursedFlavor, "是异物寄生在了我的体内，仅靠蛮力根本无法驱除。" },
                    { ModTextKey.CloaklessFlavor, "他们没机会的，我会取回自己的东西，然后立刻离开这阴森的地方。" }
                }
            },
            {
                "ZH_TW", new Dictionary<ModTextKey, string>
                {
                    { ModTextKey.Title, "選擇你的紋章" },
                    { ModTextKey.Back, "返回" },
                    { ModTextKey.Challenge, "挑戰" },
                    { ModTextKey.ChallengeDescription, "祝你好運——你會需要的" },
                    { ModTextKey.VariantNormal, "普通" },
                    { ModTextKey.VariantEvolution1, "進化 1" },
                    { ModTextKey.VariantEvolution2, "進化 2" },
                    { ModTextKey.VariantCursed, "詛咒" },
                    { ModTextKey.VariantCloakless, "無披風" }
                }
            }
        };

        /// <summary>
        /// Returns the text for the current game language, falling back to English
        /// for unknown languages and for keys a language does not define.
        /// </summary>
        public static string Get(ModTextKey key)
        {
            string text;
            Dictionary<ModTextKey, string> table;
            if (Translations.TryGetValue(GameLocalization.CurrentLanguageCode(), out table) &&
                table.TryGetValue(key, out text))
            {
                return text;
            }
            if (Translations.TryGetValue(FallbackLanguage, out table) && table.TryGetValue(key, out text))
            {
                return text;
            }
            return string.Empty;
        }
    }
}
