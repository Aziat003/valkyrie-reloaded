using Valkyrie.Core.Data;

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
        public const string World = "Алварн";
        public const string Lake = "Ун-Таль";                      // священное озеро на западном материке Велдрин
        public const string LakeGenitive = "Ун-Таля";              // родительный: «берег Ун-Таля»
        public const string LakeInstrumental = "Ун-Талем";         // творительный: «над Ун-Талем»
        public const string People = "Унари";                      // народ, что живёт на берегах озера; не склоняется
        public const string Empire = "Ливар";                      // империя за восточным морем
        public const string Region = "Земли Унари у Ун-Таля";           // первый регион MVP
        public const string Camp = "Стойбище Трёх Костров";         // единственное поселение MVP
        public const string Mountain = "Седой Хребет";              // гора духа-хозяина

        public const string NodeShore = "Берег Ун-Таля";
        public const string NodeHollow = "Кривая Падь";
        public const string NodeBurnt = "Старая Гарь";
        public const string NodeFord = "Брод Белых Камней";
        public const string NodeShrine = "Каменное Темя";           // место силы духа-хозяина
        public const string NodeWolf = "Волчье Урочище";
        public const string NodeRavine = "Чёрный Распадок";
        public const string NodeLair = "Лагерь Регулов";

        // --- Люди ---
        public const string Hero = "Добдон";                        // главный герой, сын хана
        public const string Father = "Дарган";                      // отец героя, хан малого племени Унари
        public const string FatherGenitive = "Даргана";
        public const string Grandmother = "Авая";                   // бабушка героя, шаманка рода Кэлтар
        public const string Mentor = "Балтия";                      // бывший 7-й генерал Ливара, одна из 13, у неё своя большая история. Имя оставил Алдар: исключение из правила об именах
        public const string Captain = "Брестан";                    // сотник, ведёт первый отряд Регулов
        public const string CaptainGenitive = "Брестана";
        public const string Elder = "Старейшина Ульдар";
        public const string Smith = "Кузнец Тормат";
        public const string ShamanWoman = "Шаманка Ильсэ";
        public const string Wanderer = "Странник";
        public const string Fisher = "Рыбак Осмар";
        public const string Tracker = "Следопыт Веймур";

        // --- Наши воины ---
        public const string Spearman = "Копейщик";
        public const string SpearmanPl = "Копейщики";
        public const string Archer = "Лучник";
        public const string ArcherPl = "Лучники";
        public const string Rider = "Всадник";
        public const string RiderPl = "Всадники";

        // --- Герои отряда и их звания (ветки развития): мужской и женский облик ---
        public static readonly GenderedName ChampionWarrior = new GenderedName("Варгат", "Варгана");
        public static readonly GenderedName RankDuelist = new GenderedName("Поединщик", "Поединщица");
        public static readonly GenderedName RankShieldbearer = new GenderedName("Щитоносец", "Щитоносица");
        public static readonly GenderedName RankLivingWall = new GenderedName("Живая стена", "Живая стена");
        public static readonly GenderedName RankSlasher = new GenderedName("Рубака", "Рубака");
        public static readonly GenderedName RankBattleStorm = new GenderedName("Гроза сечи", "Гроза сечи");

        public static readonly GenderedName ChampionArcher = new GenderedName("Сойрат", "Сойра");
        public static readonly GenderedName RankHunter = new GenderedName("Охотник", "Охотница");
        public static readonly GenderedName RankSharpshooter = new GenderedName("Меткий стрелок", "Меткая стрелица");
        public static readonly GenderedName RankFalconEye = new GenderedName("Соколиный глаз", "Соколиный глаз");
        public static readonly GenderedName RankHorseman = new GenderedName("Степной всадник", "Степная всадница");
        public static readonly GenderedName RankSteppeWind = new GenderedName("Вихрь степи", "Вихрь степи");

        public static readonly GenderedName ChampionHealer = new GenderedName("Ольмэр", "Ольмэ");
        public static readonly GenderedName RankHerbalist = new GenderedName("Знахарь", "Знахарка");
        public static readonly GenderedName RankWaterKeeper = new GenderedName("Хранитель вод", "Хранительница вод");
        public static readonly GenderedName RankLakeHeart = new GenderedName("Сердце озера", "Сердце озера");
        public static readonly GenderedName RankStormSpeaker = new GenderedName("Говорящий с грозой", "Говорящая с грозой");
        public static readonly GenderedName RankStormVoice = new GenderedName("Голос грозы", "Голос грозы");

        // --- Нечисть и духи ---
        public const string Darkling = "Мракун";                    // рядовая нечисть (раб. «шулмас»)
        public const string DarklingPl = "Мракуны";
        public const string Haunt = "Блазень";                      // нежить, ночные засады (раб. «шутхэр»)
        public const string HauntPl = "Блазни";
        public const string Boss = "Многоглав";                     // дух озера, которого Регулы пытались сломать; последний бой первой игры
        public const string BossPl = "Многоглав";
        public const string SpiritMaster = "Хозяин Седого Хребта";  // дух-хозяин горы (раб. «эжин»)
        public const string SpiritMasterGenitive = "Хозяина Седого Хребта"; // родительный падеж: «Вызов Хозяина…»
        public const string StoneGuard = "Каменный страж";          // слуга духа-хозяина
        public const string StoneGuardPl = "Каменные стражи";

        // --- Регулы: корпуса империи Ливар из бывших рабов и пленных ---
        public const string Regul = "Регул";
        public const string RegulPl = "Регулы";
        public const string RegulShooter = "Стрелок Регулов";
        public const string RegulShooterPl = "Стрелки Регулов";
        public const string Forge = "Кузница Лома";                 // там из пленных делают Регулов
        public const string ForgeAccusative = "Кузницу Лома";

        // --- Травы ---
        public const string HerbSkyleaf = "Небесница";
        public const string HerbRedroot = "Рудокорень";
        public const string HerbHoneycup = "Медовка";

        // --- Оружие ---
        public const string WeaponSpear0 = "Отцовское копьё";
        public const string WeaponSpear1 = "Копьё Седой Хвои";
        public const string WeaponSpear2 = "Жало рассвета";
        public const string WeaponSword0 = "Походный меч";
        public const string WeaponSword1 = "Клинок Трёх Костров";
        public const string WeaponSword2 = "Зуб Хребта";
        public const string WeaponStaff0 = "Берёзовый посох";
        public const string WeaponStaff1 = "Посох глубокой воды";
        public const string WeaponStaff2 = "Громовая ветвь";
        public const string WeaponBow0 = "Охотничий лук";
        public const string WeaponAxe0 = "Топор";
        public const string WeaponAxe1 = "Боевой топор";
        public const string WeaponAxe2 = "Топор каменной зимы";
        public const string WeaponBow1 = "Лиственничный лук";
        public const string WeaponBow2 = "Лук дальнего берега";

        // --- Зелья и припасы ---
        public const string ItemArrows = "Стрелы";
        public const string PotionMana = "Настой небесницы";
        public const string PotionSalve = "Мазь из рудокорня";
        public const string PotionHealth = "Медовый отвар";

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
