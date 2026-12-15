using Game.Gameplay;
using UnityEditor;
using UnityEngine;
using static Game.Editor.Setup.EditorSetupUtil;

namespace Game.Editor.Setup
{
    internal sealed class KitchenPrefabs
    {
        public GameObject PlayerChef;
        public GameObject OpponentChef;
        public GameObject Crate;
        public GameObject CuttingBoard;
        public GameObject Stove;
        public GameObject PlateStation;
        public GameObject DeliveryWindow;
        public GameObject Counter;
        public GameObject TrashBin;
        public GameObject OilSlick;
        public ItemSpriteLibrary Items;
    }

    /// <summary>Builds (or overwrites) every gameplay prefab under Assets/Prefabs.</summary>
    internal static class PrefabFactory
    {
        public const string Folder = "Assets/Prefabs";
        public const float StationSize = 1.2f;

        public static readonly Color PlayerColor = new Color(0.25f, 0.55f, 1f);
        public static readonly Color OpponentColor = new Color(1f, 0.35f, 0.3f);

        private const string KitchenArtFolder = "Assets/Art/Kitchen";
        private const string OilPuddlePath = "Assets/Art/Effects/oil_puddle.png";

        private static ItemSpriteLibrary s_items;

        public static KitchenPrefabs BuildAll(PlaceholderSprites sprites)
        {
            EnsureFolder(Folder);
            s_items = ItemArt.EnsureLibrary();
            return new KitchenPrefabs
            {
                PlayerChef = BuildChef(sprites, "Chef_Player", ChefSide.Player, PlayerColor, "SEN", ChefArt.Ensure("Player")),
                OpponentChef = BuildChef(sprites, "Chef_Opponent", ChefSide.Opponent, OpponentColor, "RAKİP", ChefArt.Ensure("Opponent")),
                Crate = BuildStation<IngredientCrate>(sprites, "Station_Crate", new Color(0.55f, 0.38f, 0.2f), "Kasa", false, false, LoadKitchenSprite("basket")),
                CuttingBoard = BuildStation<CuttingBoard>(sprites, "Station_CuttingBoard", new Color(0.85f, 0.7f, 0.45f), "Doğrama", true, true, LoadKitchenSprite("cutting_board")),
                Stove = BuildStation<StoveStation>(sprites, "Station_Stove", new Color(0.3f, 0.3f, 0.35f), "Ocak", true, true, LoadKitchenSprite("stove")),
                PlateStation = BuildStation<PlateStation>(sprites, "Station_Plate", new Color(0.92f, 0.92f, 0.95f), "Tabak", false, false, LoadKitchenSprite("bowls")),
                DeliveryWindow = BuildStation<DeliveryWindow>(sprites, "Station_Delivery", new Color(0.95f, 0.8f, 0.15f), "Teslim", false, false, LoadKitchenSprite("delivery")),
                Counter = BuildStation<CounterStation>(sprites, "Station_Counter", new Color(0.6f, 0.6f, 0.6f), "Tezgah", true, false, LoadKitchenSprite("counter")),
                TrashBin = BuildStation<TrashBin>(sprites, "Station_Trash", new Color(0.2f, 0.45f, 0.25f), "Çöp", false, false, LoadKitchenSprite("trash_bin")),
                OilSlick = BuildOilSlick(sprites),
                Items = s_items
            };
        }

        private static GameObject BuildChef(PlaceholderSprites sprites, string name, ChefSide side, Color color, string tag,
            ChefArt.Result art)
        {
            var root = new GameObject(name);

            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.35f;

            SpriteRenderer bodyRenderer;
            float heldY = 0.45f, labelY = 0.85f;
            if (art != null)
            {
                bodyRenderer = AddSprite(Child(root, ChefArt.BodyPath, new Vector3(0f, 0.2f, 0f), Vector3.one), art.IdleSprite, Color.white, 0, SortingLayers.Chefs);
                heldY = 0.95f;
                labelY = 1.35f;
            }
            else
            {
                bodyRenderer = AddSprite(Child(root, ChefArt.BodyPath, Vector3.zero, Vector3.one * 0.7f), sprites.Circle, color, 0, SortingLayers.Chefs);
            }

            GameObject held = Child(root, "HeldItem", new Vector3(0f, heldY, 0f), Vector3.one * 0.35f);
            AddSprite(held, sprites.Circle, Color.white, 1, SortingLayers.Chefs);
            var heldView = held.AddComponent<ItemView>();
            SetRef(heldView, "library", s_items);

            WorldLabel(root, tag, new Vector3(0f, labelY, 0f), 26, color);

            var chef = root.AddComponent<Chef>();
            SetInt(chef, "side", (int)side);
            SetRef(chef, "heldItemView", heldView);

            GameObject frozenFx = Child(root, "FrozenFx", Vector3.zero, Vector3.one * 0.95f);
            AddSprite(frozenFx, sprites.Circle, new Color(0.6f, 0.88f, 1f, 0.7f), 2, SortingLayers.Chefs);
            frozenFx.SetActive(false);
            var status = root.AddComponent<ChefStatus>();
            SetRef(status, "frozenVisual", frozenFx);

            if (side == ChefSide.Player) root.AddComponent<PlayerController>();
            else root.AddComponent<OpponentController>();

            if (art != null)
            {
                var animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = art.Controller;
                var chefAnimator = root.AddComponent<ChefAnimator>();
                SetRef(chefAnimator, "body", bodyRenderer);
            }

            return Save(root);
        }

        private static GameObject BuildOilSlick(PlaceholderSprites sprites)
        {
            var root = new GameObject("OilSlick");
            root.transform.localScale = Vector3.one * 1.3f;
            Sprite puddle = ItemArt.LoadAsSprite(OilPuddlePath);
            if (puddle != null)
                AddSprite(Child(root, "Body", Vector3.zero, Vector3.one * FitScale(puddle, 1f)), puddle, Color.white, 0, SortingLayers.FloorEffects);
            else
                AddSprite(root, sprites.Circle, new Color(0.32f, 0.26f, 0.05f, 0.85f), 0, SortingLayers.FloorEffects);
            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            root.AddComponent<OilSlick>();
            return Save(root);
        }

        private static GameObject BuildStation<T>(PlaceholderSprites sprites, string name, Color color, string label,
            bool withItemView, bool withProgressBar, Sprite art = null) where T : Station
        {
            var root = new GameObject(name);
            if (art != null)
                AddSprite(Child(root, "Body", Vector3.zero, Vector3.one * FitScale(art, StationSize)), art, Color.white, 0, SortingLayers.Stations);
            else
                AddSprite(Child(root, "Body", Vector3.zero, Vector3.one * StationSize), sprites.Square, color, 0, SortingLayers.Stations);
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * StationSize;

            var station = root.AddComponent<T>();

            if (withItemView)
            {
                GameObject item = Child(root, "Item", new Vector3(0f, 0.1f, 0f), Vector3.one * 0.5f);
                AddSprite(item, sprites.Circle, Color.white, 2, SortingLayers.Stations);
                var itemView = item.AddComponent<ItemView>();
                SetRef(itemView, "library", s_items);
                SetRef(station, "itemView", itemView);
            }

            if (withProgressBar)
            {
                GameObject bar = Child(root, "ProgressBar", new Vector3(0f, 0.8f, 0f), Vector3.one);
                SpriteRenderer background = AddSprite(Child(bar, "Background", Vector3.zero, new Vector3(1f, 0.15f, 1f)),
                    sprites.Square, new Color(0.1f, 0.1f, 0.1f, 0.85f), 3, SortingLayers.Stations);
                SpriteRenderer fill = AddSprite(Child(bar, "Fill", Vector3.zero, new Vector3(1f, 0.11f, 1f)),
                    sprites.Square, Color.green, 4, SortingLayers.Stations);
                var view = bar.AddComponent<ProgressBarView>();
                SetRef(view, "background", background);
                SetRef(view, "fill", fill);
                background.enabled = false;
                fill.enabled = false;
                SetRef(station, "progressBar", view);
            }

            WorldLabel(root, label, new Vector3(0f, -0.38f, 0f), 24);
            return Save(root);
        }

        private static float FitScale(Sprite sprite, float targetSize)
        {
            Vector2 size = sprite.bounds.size;
            return targetSize / Mathf.Max(size.x, size.y);
        }

        private static Sprite LoadKitchenSprite(string fileName)
        {
            string path = $"{KitchenArtFolder}/{fileName}.png";
            Sprite sprite = ItemArt.LoadAsSprite(path);
            if (sprite == null) Debug.LogWarning($"[Setup] Sprite not found: {path}. Using placeholder.");
            return sprite;
        }

        private static GameObject Save(GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
