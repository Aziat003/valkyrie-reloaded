namespace Valkyrie.Core.Content
{
    /// <summary>
    /// ВСЕ собственные имена мира в одном файле, чтобы их было легко переименовывать.
    ///
    /// Правило проекта: мир полностью свой. Никаких реальных топонимов и имён
    /// существ или божеств из настоящих легенд. В комментариях справа указано,
    /// какую роль из концепции занимает имя (рабочее название из бестиария), —
    /// только для ориентира, в игру эти слова не попадают.
    ///
    /// Все имена ниже — временные заглушки. Меняйте смело: id в коде от них не зависят.
    /// </summary>
    public static class Names
    {
        // --- Мир и места ---
        public const string Lake = "Небесное Око";                 // священное озеро (сердце мира)
        public const string Region = "Край Небесного Ока";          // первый регион MVP
        public const string Camp = "Стойбище Трёх Костров";         // единственное поселение MVP
        public const string Mountain = "Седой Хребет";              // гора духа-хозяина

        public const string NodeShore = "Берег Ока";
        public const string NodeHollow = "Кривая Падь";
        public const string NodeBurnt = "Старая Гарь";
        public const string NodeFord = "Брод Белых Камней";
        public const string NodeShrine = "Каменное Темя";           // место силы духа-хозяина
        public const string NodeWolf = "Волчье Урочище";
        public const string NodeRavine = "Чёрный Распадок";
        public const string NodeLair = "Логово Многоглава";

        // --- Люди ---
        public const string Hero = "Тайгир";                        // главный герой (имя не утверждено)
        public const string Elder = "Старейшина Ульдар";
        public const string Smith = "Кузнец Тормат";
        public const string ShamanWoman = "Шаманка Ильсэ";
        public const string Wanderer = "Странник";

        // --- Наши воины ---
        public const string Spearman = "Копейщик";
        public const string SpearmanPl = "Копейщики";
        public const string Archer = "Лучник";
        public const string ArcherPl = "Лучники";
        public const string Rider = "Всадник";
        public const string RiderPl = "Всадники";

        // --- Герои отряда и их звания (ветки развития) ---
        public const string ChampionWarrior = "Варгат";
        public const string RankDuelist = "Поединщик";
        public const string RankShieldbearer = "Щитоносец";
        public const string RankLivingWall = "Живая стена";
        public const string RankSlasher = "Рубака";
        public const string RankBattleStorm = "Гроза сечи";

        public const string ChampionHuntress = "Сойра";
        public const string RankHunter = "Охотница";
        public const string RankSharpshooter = "Меткая стрелица";
        public const string RankFalconEye = "Соколиный глаз";
        public const string RankHorsewoman = "Степная всадница";
        public const string RankSteppeWind = "Вихрь степи";

        public const string ChampionHealer = "Ольмэ";
        public const string RankHerbalist = "Знахарка";
        public const string RankHearthKeeper = "Хранительница очага";
        public const string RankHearthHeart = "Сердце очага";
        public const string RankStormSpeaker = "Говорящая с грозой";
        public const string RankStormVoice = "Голос грозы";

        // --- Нечисть и духи ---
        public const string Darkling = "Мракун";                    // рядовая нечисть (раб. «шулмас»)
        public const string DarklingPl = "Мракуны";
        public const string Haunt = "Блазень";                      // нежить, ночные засады (раб. «шутхэр»)
        public const string HauntPl = "Блазни";
        public const string Boss = "Многоглав";                     // босс MVP (раб. «мангадхай»)
        public const string BossPl = "Многоглав";
        public const string SpiritMaster = "Хозяин Седого Хребта";  // дух-хозяин горы (раб. «эжин»)
        public const string StoneGuard = "Каменный страж";          // слуга духа-хозяина
        public const string StoneGuardPl = "Каменные стражи";

        // --- Заклинания героя ---
        public const string SpellSkyWrath = "Гнев неба";
        public const string SpellAncestors = "Благословение предков";
        public const string SpellLivingWater = "Живая вода";

        // --- Пути развития поселения ---
        public const string PathMilitary = "Военный путь";
        public const string PathShaman = "Шаманский путь";

        /// <summary>Слоги для имён командиров ветеранских отрядов. Придуманы, не взяты из легенд. Окончания — на согласную.</summary>
        public static readonly string[] VeteranSyllablesStart = { "Ар", "Ба", "Ту", "Жа", "Со", "Ну", "Ха", "Ол", "Эр", "Ги", "Ца", "Мо", "Ен", "Ши" };
        public static readonly string[] VeteranSyllablesEnd = { "ган", "рин", "мэр", "дар", "сур", "тэк", "лан", "мир", "хон", "зун", "бэл", "гир" };
        /// <summary>Прозвища командиров в родительном падеже: «Копейщики Аргана Стойкого».</summary>
        public static readonly string[] VeteranEpithetsGenitive = { "Стойкого", "Молчуна", "Рыжего", "Однорукого", "Седого", "Зоркого", "Хромого", "Весёлого", "Угрюмого", "Быстрого" };
    }
}
