using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Game.World
{
    /// <summary>Чем герои отличаются на вид: цвета одежды, волосы, облик, оружие. Фигура у всех общая.</summary>
    public class HeroLook
    {
        public string Name = "Героиня";
        public Color Cloth = new Color(0.20f, 0.36f, 0.55f);
        public Color Trim = new Color(0.68f, 0.22f, 0.17f);     // накидка, лента
        public Color Armor = new Color(0.43f, 0.27f, 0.17f);
        public Color Hair = new Color(0.17f, 0.12f, 0.10f);
        public bool Female = true;
        public WeaponKind Weapon = WeaponKind.Spear;

        /// <summary>Как выглядит герой отряда. ch = null — предводительница.</summary>
        public static HeroLook For(GameSession s, ChampionState ch)
        {
            if (ch == null)
            {
                var hero = new HeroLook { Name = s.State.Hero.Name, Weapon = s.HeroWeapon.Weapon.Kind };
                if (s.State.Hero.ArmorId == HeroContent.PlateArmor) hero.Armor = new Color(0.62f, 0.65f, 0.70f);
                return hero;
            }
            var look = new HeroLook { Name = s.ChampionName(ch), Female = ch.IsFemale, Weapon = HeroContent.ChampionWeapon(ch.RankId).Kind };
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
