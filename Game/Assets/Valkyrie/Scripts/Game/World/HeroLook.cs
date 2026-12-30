using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;

namespace Valkyrie.Game.World
{
    /// <summary>Чем герои отличаются на вид: цвета одежды, волосы, облик, оружие. Фигура у всех общая.</summary>
    public class HeroLook
    {
        public string Name = "Герой";
        public Color Cloth = new Color(0.22f, 0.33f, 0.44f);
        public Color Trim = new Color(0.72f, 0.60f, 0.40f);     // накидка, повязка
        public Color Armor = new Color(0.43f, 0.27f, 0.17f);
        public Color Hair = new Color(0.10f, 0.08f, 0.08f);
        public bool Female;
        public WeaponDef Weapon; // пусто — без оружия
        public string ModelId = "";  // готовая модель Resources/Models/<ModelId>, если она есть
        public bool Plate;       // пластинчатый доспех

        /// <summary>Как выглядит герой отряда. ch = null — предводитель.</summary>
        public static HeroLook For(GameSession s, ChampionState ch)
        {
            if (ch == null)
            {
                var hero = new HeroLook { Name = s.State.Hero.Name, ModelId = "hero", Plate = s.State.Hero.ArmorId == HeroContent.PlateArmor, Weapon = s.HeroIsUnarmed ? null : s.HeroWeapon };
                if (hero.Plate) hero.Armor = new Color(0.62f, 0.65f, 0.70f);
                return hero;
            }
            var look = new HeroLook { Name = s.ChampionName(ch), ModelId = ch.Id, Female = s.Content.Champion(ch.Id).IsFemale, Weapon = s.ChampionArms(ch) };
            switch (ch.Id)
            {
                case ChampionContent.Warrior:
                    look.Cloth = new Color(0.62f, 0.15f, 0.14f);
                    look.Trim = new Color(0.80f, 0.62f, 0.27f);
                    look.Armor = new Color(0.50f, 0.36f, 0.20f);
                    break;
                case ChampionContent.Archer:
                    look.Cloth = new Color(0.36f, 0.45f, 0.27f);
                    look.Trim = new Color(0.86f, 0.48f, 0.18f);
                    look.Hair = new Color(0.62f, 0.34f, 0.16f);
                    break;
                case ChampionContent.Healer:
                    look.Cloth = new Color(0.30f, 0.52f, 0.66f);
                    look.Trim = new Color(0.80f, 0.86f, 0.90f);
                    look.Armor = new Color(0.36f, 0.42f, 0.50f);
                    break;
            }
            return look;
        }
    }
}
