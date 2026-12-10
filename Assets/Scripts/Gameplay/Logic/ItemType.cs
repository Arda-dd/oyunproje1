namespace Game.Gameplay
{
    public enum ChefSide
    {
        Player = 0,
        Opponent = 1
    }

    /// <summary>Everything a chef can hold or a station can contain.</summary>
    public enum ItemType
    {
        None = 0,
        Tomato,
        ChoppedTomato,
        Salad,
        Potato,
        /// <summary>Only exists inside a pot.</summary>
        CookingSoup,
        Soup,
        /// <summary>Only exists inside a pot; must be thrown away.</summary>
        BurntSoup
    }

    public static class ItemTypes
    {
        /// <summary>Raw or prepared ingredients (what StealIngredient can destroy).</summary>
        public static bool IsIngredient(ItemType type)
        {
            return type == ItemType.Tomato || type == ItemType.ChoppedTomato || type == ItemType.Potato;
        }

        public static string DisplayName(ItemType type)
        {
            switch (type)
            {
                case ItemType.Tomato: return "Domates";
                case ItemType.ChoppedTomato: return "Doğranmış Domates";
                case ItemType.Salad: return "Salata";
                case ItemType.Potato: return "Patates";
                case ItemType.CookingSoup: return "Pişen Çorba";
                case ItemType.Soup: return "Çorba";
                case ItemType.BurntSoup: return "Yanmış Çorba";
                default: return "-";
            }
        }
    }
}
