using System.Collections.Generic;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Сюжет поверх карты: пробуждение на берегу, след Аваи, сны об озере и разговоры с Балтией.
    /// Прошлое Балтии здесь только проглядывает: кто она на самом деле, первая игра не говорит.
    /// </summary>
    public static class StoryContent
    {
        // флаги
        public const string FlagShoreStart = "shore_start";   // партия началась на берегу, а не у края стойбища
        public const string FlagSpearTaken = "spear_taken";   // отцовское копьё у героя
        public const string FlagCaptainAlive = "captain_alive";
        public const string FlagCaptainFreed = "captain_freed";
        public const string FlagCaptainHeld = "captain_held";

        // id событий, на которые ссылаются цели и условия
        public const string Grave = "w_grave_talk";
        public const string Welcome = "elder_welcome";
        public const string AvayaLeft = "avaya_left";
        public const string Ribbon = "h_ribbon_talk";
        public const string MentorLesson = "mentor_lesson";
        private const string MentorBlade = "mentor_blade";
        private const string DreamFather = "dream_father";

        /// <summary>События, которые лежат не в списке, а в местах открытого мира.</summary>
        public static readonly List<string> PlaceEvents = new List<string> { Grave, Ribbon };

        public static void AddTo(GameContent c)
        {
            // Встреча у костров. Только для партий, начатых на берегу
            StoryEventDef welcome = Camp(Welcome, "Три костра", 100, new Requirement { FlagSet = FlagShoreStart });
            Say(welcome, Names.Elder, "Живой! А мы тебя оплакали. И отца твоего оплакали, копьё его теперь твоё.");
            Say(welcome, Names.Elder, "Это были Регулы, люди империи " + Names.Empire + ". Они искали что-то в озере, а наших угнали на восток. Уцелели мы да три костра.");
            Say(welcome, Names.Hero, "Сколько нас?");
            Say(welcome, Names.Elder, "Кто может держать копьё, все здесь. Но из тумана лезут мракуны. Не очистим берег, до пленных не дойдём. Веди. Больше некому.");
            Pick(welcome, "Сначала похороним мёртвых", "Копают до темноты, молча и вместе. Утром люди смотрят на " + Names.HeroGenitive + " иначе.",
                new Effect(EffectType.SetFlag, 0, FlagSpearTaken), new Effect(EffectType.Morale, 5));
            Pick(welcome, "Мёртвые подождут, живых уводят", "Старейшина хмурится, но спорить не стал. Воины уже разбирают копья.",
                new Effect(EffectType.SetFlag, 0, FlagSpearTaken), new Effect(EffectType.HeroExperience, 30));
            c.Add(welcome);

            // След Аваи: просьба, находка в пади, разгадка
            StoryEventDef home = Camp("avaya_ribbon_home", "Три узла", 12, new Requirement { EventSeen = Ribbon });
            Say(home, Names.ShamanWoman, "Лента рода Кэлтар, и вязала её " + Names.Grandmother + ". Три узла рядом: трое внуков живы и идут с ней.");
            Say(home, Names.Hero, "А четвёртый, в стороне?");
            Say(home, Names.ShamanWoman, "Четвёртый не затянут. Так вяжут на того, кого ждут.");
            Pick(home, "Повязать ленту на копьё", "Лента бьётся на ветру, и её видно всему войску.", new Effect(EffectType.Morale, 8));
            Pick(home, "Отдать ленту огню", "Дым уходит на север, против ветра. " + Names.ShamanWoman + " кивает: услышали.",
                new Effect(EffectType.MaxMana, 5), new Effect(EffectType.ShamanPath, 1));
            c.Add(home);

            // Сны об озере
            StoryEventDef father = Camp(DreamFather, "Сон у озера", 3, new Requirement { MinDay = 4, NewDay = true });
            Say(father, null, Names.HeroDative + " снова шесть лет. Он рассказывает, как горела стоянка, а отец смеётся и треплет его по голове.");
            Say(father, Names.Father, "Нет таких воинов, чтобы нас одолели. Беги к бабушке, она расскажет сон получше.");
            Say(father, null, "Потом стоянка горит по-настоящему, и из воды поднимается голос. Он зовёт так, как зовут своих.");
            Pick(father, "Ответить голосу", "Слов не было, но утром вода в чаше стоит неподвижно, пока " + Names.Hero + " смотрит на неё.", new Effect(EffectType.MaxMana, 5));
            Pick(father, "Проснуться и обойти дозоры", "Дозорные видят, что не спит не только страх, но и тот, кто их ведёт.", new Effect(EffectType.Leadership, 8));
            c.Add(father);

            StoryEventDef depth = Camp("dream_depth", "Голос из глубины", 4, new Requirement { EventSeen = DreamFather, MinClearedBattles = 4, NewDay = true });
            Say(depth, null, "Вода тёплая, хотя берег в инее. " + Names.Hero + " стоит в ней по грудь и не помнит, как вошёл.");
            Say(depth, "Голос", "Одного из моих увели в цепях. Верни его.");
            Say(depth, Names.Hero, "Кто ты?");
            Say(depth, null, "По озеру расходятся круги. Другого ответа нет.");
            Pick(depth, "Обещать", "Холод приходит только потом, уже на берегу. Обещание держит крепче холода.", new Effect(EffectType.Morale, 4), new Effect(EffectType.HeroExperience, 40));
            Pick(depth, "«Моих тоже увели»", "Круги замирают. Кажется, озеро поняло.", new Effect(EffectType.Leadership, 8));
            c.Add(depth);

            // Балтия: ученье и осторожные намёки
            StoryEventDef blade = Camp(MentorBlade, "Клинок и рукоять", 14, new Requirement { EventSeen = MentorLesson, NewDay = true });
            Say(blade, Names.Mentor, "Ты снова кинулся вперёд раньше своих людей.");
            Say(blade, Names.Hero, "Наших угнали. Мне шаги считать?");
            Say(blade, Names.Mentor, "Считать. Тело и навык — это клинок, ум — его остриё. А воля и характер — гарда и рукоять. Без них клинок режет того, кто его держит. Злости у тебя на три клинка, а рукояти пока ни одной.");
            Pick(blade, "Молча взять копьё и начать сначала", "К вечеру дрожат руки. Зато " + Names.Mentor + " впервые не поправляет стойку.",
                new Effect(EffectType.Leadership, 10), new Effect(EffectType.HeroExperience, 30));
            Pick(blade, "«Скольких ты уже учила?»", "«Многих. Нас за одним столом сидело тринадцать, и каждый кого-то учил. Дальше не спрашивай».",
                new Effect(EffectType.MaxMana, 5), new Effect(EffectType.HeroExperience, 30));
            c.Add(blade);

            StoryEventDef captain = Camp("mentor_captain", "Сотник " + Names.Captain, 13,
                new Requirement { FlagSet = DefaultContent.FlagLairKnown, EventSeen = MentorBlade, NewDay = true });
            Say(captain, Names.Mentor, Names.Captain + " стоял в строю, когда брали моих людей. Он был тогда десятником, и у него тряслись руки. Теперь не трясутся.");
            Say(captain, Names.Hero, "Твоих людей? Когда это было?");
            Say(captain, Names.Mentor, "Ты тогда ещё пешком под стол ходил.");
            Say(captain, null, Names.Hero + " смотрит на неё. На вид ей не больше двадцати пяти.");
            Pick(captain, "«Он ответит за твоих и за моих»", "«Ответит, — говорит " + Names.Mentor + ". — Только не спутай ответ с местью».", new Effect(EffectType.Morale, 5));
            Pick(captain, "«Возьмём его живым. Пусть говорит»", Names.Mentor + " долго молчит. «Хан сказал бы так же. Хороший хан».",
                new Effect(EffectType.SetFlag, 0, FlagCaptainAlive), new Effect(EffectType.HeroExperience, 40));
            c.Add(captain);

            // Развязка с сотником: идёт перед финалом
            var fate = new StoryEventDef { Id = "captain_fate", Title = "Пленный сотник", Trigger = EventTrigger.AfterBattle, EncounterId = "e_boss", Priority = 110,
                Requirement = new Requirement { FlagSet = FlagCaptainAlive } };
            Say(fate, null, "Частокол горит. " + Names.CaptainGenitive + " приводят связанным. Он смотрит не на " + Names.HeroGenitive + ", а на " + Names.MentorAccusative + ".");
            Say(fate, "Сотник " + Names.Captain, "Тебя велели беречь. Кто велел, не знаю, сотникам такого не говорят.");
            Say(fate, Names.Mentor, "Решать не мне. Это его берег.");
            Pick(fate, "Отпустить: пусть расскажет, что озеро не взяли", Names.Captain + " уходит на восток один и без оружия. Ни разу не оглянулся.",
                new Effect(EffectType.SetFlag, 0, FlagCaptainFreed), new Effect(EffectType.Morale, 5));
            Pick(fate, "Оставить в плену: он знает дорогу к кораблям", "Сотника ведут к кострам. Охраняют его те, кого он вёл в цепях.",
                new Effect(EffectType.SetFlag, 0, FlagCaptainHeld), new Effect(EffectType.HeroExperience, 40));
            c.Add(fate);
        }

        /// <summary>Могила отца у воды: здесь герой берёт копьё.</summary>
        public static StoryEventDef GraveTalk()
        {
            var ev = new StoryEventDef { Id = Grave, Title = "Могила хана", Trigger = EventTrigger.Manual,
                Requirement = new Requirement { FlagSet = FlagShoreStart, FlagNotSet = FlagSpearTaken } };
            Say(ev, null, "Камни ещё сырые: их носили из воды. Между ними стоит отцовское копьё. Древко обуглено, наконечник цел.");
            Say(ev, Names.Hero, "Ты смеялся, когда я рассказал тебе сон. Говорил, нет таких воинов, чтобы нас одолели.");
            Say(ev, null, "Ветер с озера гудит в камнях. Хан " + Names.Father + " не отступил ни на шаг.");
            Pick(ev, "Взять копьё молча", "Копьё тяжелее, чем казалось в детстве.",
                new Effect(EffectType.SetFlag, 0, FlagSpearTaken), new Effect(EffectType.HeroExperience, 20));
            Pick(ev, "Поклясться вернуть угнанных", "Слова уходят в туман. Теперь их не забрать обратно.",
                new Effect(EffectType.SetFlag, 0, FlagSpearTaken), new Effect(EffectType.Morale, 4));
            return ev;
        }

        /// <summary>Лента Аваи в Кривой Пади.</summary>
        public static StoryEventDef RibbonTalk()
        {
            var ev = new StoryEventDef { Id = Ribbon, Title = "Лента на камне", Trigger = EventTrigger.Manual, Requirement = new Requirement { EventSeen = AvayaLeft } };
            Say(ev, null, "Синяя лента завязана туго, по-домашнему. Три узла рядом и один в стороне. Под камнем мелкие следы, уже затянутые мхом: здесь отдыхали дети.");
            Say(ev, Names.Hero, "Бабушка. Ты шла здесь за три ночи до них.");
            Pick(ev, "Снять ленту и отнести шаманке", "В стойбище " + Names.ShamanWoman + " прочтёт узлы.", new Effect(EffectType.HeroExperience, 30));
            return ev;
        }

        internal static StoryEventDef Camp(string id, string title, int priority, Requirement when)
        {
            return new StoryEventDef { Id = id, Title = title, Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = priority, Requirement = when };
        }

        internal static void Say(StoryEventDef ev, string speaker, string text) { ev.Lines.Add(new EventLine(speaker, text)); }

        internal static void Pick(StoryEventDef ev, string text, string result, params Effect[] effects)
        {
            var choice = new EventChoice { Text = text, ResultText = result };
            choice.Effects.AddRange(effects);
            ev.Choices.Add(choice);
        }
    }
}
