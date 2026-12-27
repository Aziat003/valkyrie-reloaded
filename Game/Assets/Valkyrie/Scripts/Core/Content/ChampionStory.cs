using Valkyrie.Core.Data;
using static Valkyrie.Core.Content.StoryContent;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Как герои отряда приходят в войско и что говорят потом у костров.
    /// Встреча идёт сразу после боя на точке ChampionDef.NodeId. Второй ответ при встрече
    /// делает героя настороженным, и позже он сам скажет, поверил ли Добдону.
    /// </summary>
    public static class ChampionStory
    {
        public const string MeetWarrior = "meet_warrior";
        public const string MeetArcher = "meet_archer";
        public const string MeetHealer = "meet_healer";

        public const string FlagWarriorWary = "warrior_wary";
        public const string FlagArcherWary = "archer_wary";
        public const string FlagHealerWary = "healer_wary";
        private const string FlagArcherFamily = "archer_family_found";

        public static void AddTo(GameContent c)
        {
            AddWarrior(c);
            AddArcher(c);
            AddHealer(c);
        }

        private static void AddWarrior(GameContent c)
        {
            const string who = Names.ChampionWarrior;
            StoryEventDef meet = Meeting(MeetWarrior, "Тот, кто остался", "e_shore", ChampionContent.Warrior);
            Say(meet, null, "Бой стих. Из тумана выходит воин с иззубренным мечом и садится на камень, будто ноги больше не держат.");
            Say(meet, who, "Три ночи я ждал, что отзовётся кто-нибудь из наших. Отзывались только мракуны.");
            Say(meet, Names.Hero, who + "? Ты из дружины отца.");
            Say(meet, who, "Последний из неё. Хан пал у меня за спиной, а я рубил тех, кто был передо мной. Не уберёг. И тебя считал мёртвым.");
            Say(meet, Names.Hero, "Мне нужны те, кто умеет держать строй.");
            Join(meet, ChampionContent.Warrior, "«Отца ты не уберёг. Помоги уберечь живых»",
                "«Живых. Это я ещё могу, — говорит " + who + ". — Веди. Я встану там, где будет тяжелее всего».", null, new Effect(EffectType.Morale, 3));
            Join(meet, ChampionContent.Warrior, "«А если я поведу людей так же, как он?»",
                "«Тогда я скажу тебе это раньше, чем станет поздно. Пока иду с тобой. Посмотрю, куда ты ведёшь людей».", FlagWarriorWary, new Effect(EffectType.HeroExperience, 20));
            c.Add(meet);

            StoryEventDef evening = Evening("evening_warrior", "Острый меч", ChampionContent.Warrior);
            Say(evening, null, who + " сидит в стороне от общего котла и точит меч, хотя тот давно острый.");
            Say(evening, Names.Hero, "Поешь. Меч подождёт.");
            Say(evening, who, "Когда руки заняты, в голову меньше лезет.");
            Pick(evening, "Сесть рядом", "«Хан тоже любил сидеть у огня допоздна. Я его за это ругал». " + who + " впервые улыбается.", new Effect(EffectType.Morale, 3));
            Pick(evening, "Оставить его одного", "«Спи, — говорит он вслед. — Тебе завтра думать за всех, а мне только рубить».", new Effect(EffectType.HeroExperience, 20));
            c.Add(evening);

            StoryEventDef trust = Later("trust_warrior", "Слово дружинника", ChampionContent.Warrior, FlagWarriorWary);
            Say(trust, who, "Я обещал сказать, если поведёшь людей в пропасть.");
            Say(trust, Names.Hero, "И что скажешь?");
            Say(trust, who, "Пленные дома. Твой отец в тот день стоял за тех, кого уже увели. Ты за ними пошёл. Больше я не проверяю.");
            Pick(trust, "Молча пожать ему руку", "Утром " + who + " сам строит воинов, и никто не спорит.", new Effect(EffectType.Leadership, 5));
            c.Add(trust);
        }

        private static void AddArcher(GameContent c)
        {
            const string who = Names.ChampionArcher;
            StoryEventDef meet = Meeting(MeetArcher, "По следу колонны", "e_hollow", ChampionContent.Archer);
            Say(meet, null, "Из-за кустов выходит лучница. Стрела у неё на тетиве, и опускать лук она не спешит.");
            Say(meet, who, "Не подходи. Вы тоже идёте за колонной?");
            Say(meet, Names.Hero, "Мы бьём тех, кто её ведёт. А ты кто?");
            Say(meet, who, "Охотница. Наша стоянка была за Распадком. Моих угнали, пока я ходила за зверем.");
            Say(meet, Names.Hero, "Тогда нам по пути.");
            Say(meet, who, "По пути. Это ещё не значит, что я тебе верю.");
            Join(meet, ChampionContent.Archer, "«Иди с нами, пока не найдём твоих. Потом решишь сама»",
                "«Честно. Это мне подходит». " + who + " убирает стрелу. «Пойду впереди. Следы я читаю лучше вас всех».", null, new Effect(EffectType.Morale, 3));
            Join(meet, ChampionContent.Archer, "«Одна ты колонну не отобьёшь»",
                "«Сама знаю. Пойду. Но спать буду отдельно, и за каждое слово ты ответишь».", FlagArcherWary, new Effect(EffectType.HeroExperience, 20));
            c.Add(meet);

            StoryEventDef evening = Evening("evening_archer", "Спиной к огню", ChampionContent.Archer);
            evening.Requirement.FlagNotSet = FlagArcherFamily; // после встречи с сестрой искать уже некого
            Say(evening, null, who + " сидит на краю стойбища, спиной к огню, лицом к темноте.");
            Say(evening, Names.Hero, "Здесь есть дозорные. Можешь отдохнуть.");
            Say(evening, who, "Твои дозорные смотрят на костёр. Я смотрю туда, откуда придут.");
            Pick(evening, "Спросить, кого она ищет", "«Сестру. Младшая. Смеётся громко, на всю падь. По смеху и найду».", new Effect(EffectType.Morale, 3));
            Pick(evening, "Сесть рядом и слушать темноту", "«Вот так. Тише будешь, больше услышишь».", new Effect(EffectType.HeroExperience, 20));
            c.Add(evening);

            // Развязка поисков: колонна отбита.
            StoryEventDef found = Later("archer_family", "Громкий смех", ChampionContent.Archer, null);
            found.Requirement.FlagNotSet = FlagArcherFamily;
            Say(found, null, "У дальнего костра кто-то смеётся, громко, на всё стойбище. " + who + " роняет колчан и бежит.");
            Say(found, null, "Возвращается она нескоро и ведёт за руку девочку. Глаза у обеих красные.");
            Say(found, who, "Своих я нашла. Уговор был до этого дня.");
            Pick(found, "«Ты свободна. Спасибо за следы»", "«Свободна. Поэтому и остаюсь: у других сёстры ещё там».", new Effect(EffectType.SetFlag, 0, FlagArcherFamily), new Effect(EffectType.Morale, 5));
            Pick(found, "«Останься. Без тебя мы слепые»", "«Знаю, — говорит " + who + " и поднимает колчан. — Сидеть теперь буду у костра. Но дозорных твоих научу».", new Effect(EffectType.SetFlag, 0, FlagArcherFamily), new Effect(EffectType.Leadership, 5));
            c.Add(found);
        }

        private static void AddHealer(GameContent c)
        {
            const string who = Names.ChampionHealer;
            StoryEventDef meet = Meeting(MeetHealer, "Лекарка с заставы", "e_ford", ChampionContent.Healer);
            Say(meet, null, "Застава опустела. В палатке для раненых осталась одна женщина: она перевязывает Регула и не оборачивается.");
            Say(meet, Names.Hero, "Ты лечишь врага?");
            Say(meet, who, "Я лечу раненого. Меня держали здесь, чтобы я латала их людей. Я латала.");
            Say(meet, Names.Hero, "И тебе не стыдно?");
            Say(meet, who, "Нет. Многие из них сами были пленными, пока их не поставили в строй. У тебя после боя тоже есть раненые. Хочешь спорить или хочешь, чтобы они жили?");
            Join(meet, ChampionContent.Healer, "«Не мне тебя судить. Ты нужна моим людям»",
                "«Давно мне такого не говорили. Этого перевяжу и пойду».", null, new Effect(EffectType.Morale, 3));
            Join(meet, ChampionContent.Healer, "«Пойдёшь с нами. Но у нас лечат только своих»",
                "«Пойду ради твоих раненых, не ради тебя. А кого лечить, решать буду я».", FlagHealerWary, new Effect(EffectType.HeroExperience, 20));
            c.Add(meet);

            StoryEventDef evening = Evening("evening_healer", "Сушёные травы", ChampionContent.Healer);
            Say(evening, null, who + " раскладывает у огня травы и считает повязки.");
            Say(evening, Names.Hero, "Ты весь вечер на ногах. Не устала?");
            Say(evening, who, "Устану, когда раненых не будет. Сядь, руку тебе перевяжу. И не делай вид, что она цела, я всё вижу.");
            Pick(evening, "Дать руку", "«Вождь с гнилой рукой никого никуда не поведёт». Повязка ложится ровно и туго.", new Effect(EffectType.Morale, 3));
            Pick(evening, "«Сначала остальные»", "«Остальные уже спят. Здесь меня никто не стережёт, а я всё жду окрика. Непривычно».", new Effect(EffectType.HeroExperience, 20));
            c.Add(evening);

            StoryEventDef trust = Later("trust_healer", "Чужой раненый", ChampionContent.Healer, FlagHealerWary);
            Say(trust, null, "Среди отбитых пленных лежит раненый Регул. Воины стоят вокруг и ждут, что скажет " + Names.Hero + ".");
            Say(trust, who, "Ты говорил, у вас лечат только своих. Я помню.");
            Pick(trust, "«Лечи. Я был неправ»", "Она уже разматывает повязку. «Теперь я здесь не только ради раненых».", new Effect(EffectType.Leadership, 5));
            Pick(trust, "«Решать тебе. Так мы и договорились»", who + " кивает и опускается на колени рядом с раненым. Воины расходятся молча.", new Effect(EffectType.HeroExperience, 40));
            c.Add(trust);
        }

        private static StoryEventDef Meeting(string id, string title, string encounter, string champion)
        {
            return new StoryEventDef { Id = id, Title = title, Trigger = EventTrigger.AfterBattle, EncounterId = encounter, Priority = 60,
                Requirement = new Requirement { ChampionAbsent = champion } };
        }

        private static StoryEventDef Evening(string id, string title, string champion)
        {
            return Camp(id, title, 2, new Requirement { ChampionPresent = champion, NewDay = true });
        }

        /// <summary>Разговор после того, как колонна с пленными отбита.</summary>
        private static StoryEventDef Later(string id, string title, string champion, string flag)
        {
            return Camp(id, title, 7, new Requirement { ChampionPresent = champion, ClearedNode = "ravine", FlagSet = flag, NewDay = true });
        }

        private static void Join(StoryEventDef ev, string champion, string text, string result, string flag, Effect extra)
        {
            Pick(ev, text, result, new Effect(EffectType.JoinChampion, 0, champion), extra);
            if (flag != null) ev.Choices[ev.Choices.Count - 1].Effects.Add(new Effect(EffectType.SetFlag, 0, flag));
        }
    }
}
