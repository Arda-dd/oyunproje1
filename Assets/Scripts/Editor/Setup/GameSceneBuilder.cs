using Game.Gameplay;
using Game.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Game.Editor.Setup.EditorSetupUtil;

namespace Game.Editor.Setup
{
    /// <summary>The objects other builders need to hook up after the kitchen is built.</summary>
    internal sealed class KitchenScene
    {
        public RoundManager Round;
        public Chef Player;
        public OpponentController OpponentController;
    }

    /// <summary>
    /// Builds Assets/Scenes/Game.unity: split kitchen (player left, AI right), walls, stations,
    /// chefs, round manager and HUD.
    /// </summary>
    internal static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";

        // Kitchen floor spans x [-10, 10], y [-5.5, 3.5]; the top of the screen is left for the HUD.
        private const float FloorTop = 3.5f;
        private const float FloorBottom = -5.5f;
        private const float HalfWidth = 10f;
        private const float WallThickness = 0.5f;
        private const float DividerThickness = 0.4f;

        public static void Build(PlaceholderSprites sprites, KitchenPrefabs prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            KitchenScene kitchen = BuildKitchen(sprites, prefabs);
            CreateEventSystem();
            CreateHud(kitchen.Round, kitchen.OpponentController, kitchen.Player.GetComponent<ChefStatus>());
            PauseMenuBuilder.Create();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        /// <summary>Walking speed of the AI chef (the player walks at 4.5). Lower = easier game.</summary>
        private const float OpponentMoveSpeed = 3f;

        /// <summary>Everything except UI; shared with the training scene.</summary>
        public static KitchenScene BuildKitchen(PlaceholderSprites sprites, KitchenPrefabs prefabs)
        {
            CreateCamera();
            CreateGlobalLight();

            var kitchen = new GameObject("Kitchen");
            CreateFloorAndWalls(kitchen, sprites);
            Chef player = BuildSide(kitchen, prefabs, ChefSide.Player);
            Chef opponent = BuildSide(kitchen, prefabs, ChefSide.Opponent);
            SetFloat(opponent, "moveSpeed", OpponentMoveSpeed);

            var round = new GameObject("RoundManager").AddComponent<RoundManager>();
            SetRef(round, "playerChef", player);
            SetRef(round, "opponentChef", opponent);

            var opponentController = opponent.GetComponent<OpponentController>();
            var playerStatus = player.GetComponent<ChefStatus>();

            var sabotage = new GameObject("SabotageSystem").AddComponent<SabotageSystem>();
            SetRef(sabotage, "target", playerStatus);
            SetRef(sabotage, "oilSlickPrefab", prefabs.OilSlick.GetComponent<OilSlick>());
            SetRef(opponentController, "sabotage", sabotage);

            return new KitchenScene { Round = round, Player = player, OpponentController = opponentController };
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
            go.AddComponent<AudioListener>();
        }

        private static void CreateGlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        private static void CreateFloorAndWalls(GameObject kitchen, PlaceholderSprites sprites)
        {
            float centerY = (FloorTop + FloorBottom) * 0.5f;
            float height = FloorTop - FloorBottom;

            var floor = new GameObject("Floor");
            floor.transform.SetParent(kitchen.transform, false);
            Block(floor, "PlayerFloor", new Vector2(-HalfWidth * 0.5f, centerY), new Vector2(HalfWidth, height),
                new Color(0.86f, 0.82f, 0.72f), -10, sprites, false);
            Block(floor, "OpponentFloor", new Vector2(HalfWidth * 0.5f, centerY), new Vector2(HalfWidth, height),
                new Color(0.78f, 0.74f, 0.8f), -10, sprites, false);

            var walls = new GameObject("Walls");
            walls.transform.SetParent(kitchen.transform, false);
            Color wallColor = new Color(0.25f, 0.2f, 0.18f);
            float fullWidth = HalfWidth * 2f + WallThickness * 2f;
            Block(walls, "Top", new Vector2(0f, FloorTop + WallThickness * 0.5f), new Vector2(fullWidth, WallThickness), wallColor, -5, sprites, true);
            Block(walls, "Bottom", new Vector2(0f, FloorBottom - WallThickness * 0.5f), new Vector2(fullWidth, WallThickness), wallColor, -5, sprites, true);
            Block(walls, "Left", new Vector2(-HalfWidth - WallThickness * 0.5f, centerY), new Vector2(WallThickness, height), wallColor, -5, sprites, true);
            Block(walls, "Right", new Vector2(HalfWidth + WallThickness * 0.5f, centerY), new Vector2(WallThickness, height), wallColor, -5, sprites, true);
            Block(walls, "Divider", new Vector2(0f, centerY), new Vector2(DividerThickness, height), wallColor, -5, sprites, true);
        }

        private static void Block(GameObject parent, string name, Vector2 center, Vector2 size, Color color,
            int sortingOrder, PlaceholderSprites sprites, bool solid)
        {
            GameObject go = Child(parent, name, center, new Vector3(size.x, size.y, 1f));
            AddSprite(go, sprites.Square, color, sortingOrder, SortingLayers.Background);
            if (solid) go.AddComponent<BoxCollider2D>(); // unit box, scaled by the transform
        }

        /// <summary>Player side is on the left (x &lt; 0), opponent side mirrored on the right.</summary>
        private static Chef BuildSide(GameObject kitchen, KitchenPrefabs prefabs, ChefSide side)
        {
            float mirror = side == ChefSide.Player ? -1f : 1f;
            var root = new GameObject(side == ChefSide.Player ? "PlayerSide" : "OpponentSide");
            root.transform.SetParent(kitchen.transform, false);

            Vector2 P(float x, float y) => new Vector2(x * mirror, y);

            Crate(root, prefabs.Crate, side, P(9.3f, 1.0f), ItemType.Tomato, "Domates", prefabs.Items);
            Crate(root, prefabs.Crate, side, P(9.3f, -1.6f), ItemType.Potato, "Patates", prefabs.Items);
            Place(root, prefabs.CuttingBoard, side, P(6.5f, 2.8f));
            Place(root, prefabs.PlateStation, side, P(4.0f, 2.8f));
            Place(root, prefabs.Stove, side, P(6.5f, -4.8f));
            Place(root, prefabs.Counter, side, P(4.0f, -4.8f));
            Place(root, prefabs.TrashBin, side, P(9.3f, -4.8f));
            Place(root, prefabs.DeliveryWindow, side, P(0.8f, -1.0f));

            GameObject chefPrefab = side == ChefSide.Player ? prefabs.PlayerChef : prefabs.OpponentChef;
            var chefGo = (GameObject)PrefabUtility.InstantiatePrefab(chefPrefab);
            chefGo.transform.SetParent(root.transform, false);
            chefGo.transform.position = P(5f, -1f);
            return chefGo.GetComponent<Chef>();
        }

        private static GameObject Place(GameObject parent, GameObject prefab, ChefSide side, Vector2 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = position;
            SetInt(go.GetComponent<Station>(), "side", (int)side);
            return go;
        }

        private static void Crate(GameObject parent, GameObject prefab, ChefSide side, Vector2 position, ItemType item, string label,
            ItemSpriteLibrary items)
        {
            GameObject go = Place(parent, prefab, side, position);
            go.name = $"Crate_{item}";
            SetInt(go.GetComponent<IngredientCrate>(), "provides", (int)item);
            Text text = go.GetComponentInChildren<Text>();
            text.text = label;
            PrefabUtility.RecordPrefabInstancePropertyModifications(text);
            Sprite art = items != null ? items.Get(item) : null;
            GameObject sample = Child(go, "Sample", new Vector3(0f, 0.15f, 0f), Vector3.one * 0.45f);
            if (art != null)
            {
                sample.transform.localScale *= ItemSpriteLibrary.FitScale(art);
                AddSprite(sample, art, Color.white, 1, SortingLayers.Stations);
            }
            else
            {
                Debug.LogWarning($"[Setup] No sprite for {item} on crate, using placeholder.");
                AddSprite(sample, AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.Folder + "/Circle.png"), ItemColors.Get(item), 1, SortingLayers.Stations);
            }
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static void CreateHud(RoundManager round, OpponentController opponent, ChefStatus playerStatus)
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD");
            GameObject root = canvas.gameObject;

            Image topBar = UIFactory.Panel(root.transform, "TopBar", new Color(0f, 0f, 0f, 0.6f));
            UIFactory.Anchor(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 205f));

            Text timer = UIFactory.Label(root.transform, "Timer", "2:30", 64, TextAnchor.UpperCenter);
            timer.fontStyle = FontStyle.Bold;
            UIFactory.Anchor(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(300f, 90f));

            Text playerInfo = UIFactory.Label(root.transform, "PlayerInfo", "", 22, TextAnchor.UpperLeft);
            UIFactory.Anchor(playerInfo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -14f), new Vector2(770f, 185f));

            Text opponentInfo = UIFactory.Label(root.transform, "OpponentInfo", "", 22, TextAnchor.UpperRight);
            UIFactory.Anchor(opponentInfo.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -14f), new Vector2(770f, 185f));

            Text hint = UIFactory.Label(root.transform, "ControlsHint", "WASD: Hareket   E: Etkileşim   P / Esc: Duraklat   I: AI Paneli", 20, TextAnchor.LowerCenter);
            hint.color = new Color(1f, 1f, 1f, 0.7f);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(600f, 30f));

            AIPanel aiPanel = CreateAIPanel(root.transform, opponent);

            Text status = UIFactory.Label(root.transform, "PlayerStatus", "", 34, TextAnchor.MiddleCenter);
            status.fontStyle = FontStyle.Bold;
            status.color = new Color(0.55f, 0.85f, 1f);
            status.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIFactory.Anchor(status.rectTransform, new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(700f, 60f));

            // Flour sabotage: white veil over the whole screen (drawn above the panels).
            Image flour = UIFactory.Panel(root.transform, "FlourOverlay", new Color(1f, 1f, 1f, 0f));
            Stretch(flour.rectTransform);
            flour.raycastTarget = false;
            flour.enabled = false;

            // Round end overlay
            Image overlay = UIFactory.Panel(root.transform, "RoundEndPanel", new Color(0f, 0f, 0f, 0.65f));
            Stretch(overlay.rectTransform);
            Image box = UIFactory.Panel(overlay.transform, "Box", new Color(0.15f, 0.15f, 0.18f, 0.97f));
            UIFactory.Anchor(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 420f));
            Text result = UIFactory.Label(box.transform, "Result", "", 46, TextAnchor.MiddleCenter);
            UIFactory.Anchor(result.rectTransform, new Vector2(0f, 0.35f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            Button restart = UIFactory.Button(box.transform, "RestartButton", "Yeni Tur");
            UIFactory.Anchor((RectTransform)restart.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 45f), new Vector2(320f, 80f));

            var hud = root.AddComponent<GameHUD>();
            // Same as linking the panel to the event by hand in the Inspector.
            UnityEventTools.AddBoolPersistentListener(round.OnRoundEnded, overlay.gameObject.SetActive, true);
            SetRef(hud, "round", round);
            SetRef(hud, "opponent", opponent);
            SetRef(hud, "timerText", timer);
            SetRef(hud, "playerInfoText", playerInfo);
            SetRef(hud, "opponentInfoText", opponentInfo);
            SetRef(hud, "roundEndPanel", overlay.gameObject);
            SetRef(hud, "roundEndText", result);
            SetRef(hud, "restartButton", restart);
            SetRef(hud, "playerStatus", playerStatus);
            SetRef(hud, "flourOverlay", flour);
            SetRef(hud, "statusText", status);
        }

        /// <summary>Bottom-centre panel (over the divider, away from every station).</summary>
        private static AIPanel CreateAIPanel(Transform parent, OpponentController opponent)
        {
            Image panel = UIFactory.Panel(parent, "AIPanel", new Color(0.05f, 0.05f, 0.08f, 0.82f));
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(440f, 360f));
            panel.raycastTarget = false;

            Text title = UIFactory.Label(panel.transform, "Title", "<b>AI PANELİ</b>  (Q-değerleri)", 19, TextAnchor.UpperLeft);
            UIFactory.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(-24f, 26f));

            var rows = new GameObject("Rows", typeof(RectTransform));
            var rowsRect = (RectTransform)rows.transform;
            rowsRect.SetParent(panel.transform, false);
            UIFactory.Anchor(rowsRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -36f), new Vector2(-24f, 208f));

            Text info = UIFactory.Label(panel.transform, "Info", "", 16, TextAnchor.UpperLeft);
            UIFactory.Anchor(info.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(-24f, 96f));

            var aiPanel = panel.gameObject.AddComponent<AIPanel>();
            SetRef(aiPanel, "opponent", opponent);
            SetRef(aiPanel, "rowsRoot", rowsRect);
            SetRef(aiPanel, "infoText", info);
            SetRef(parent.gameObject.AddComponent<AIPanelToggle>(), "panel", panel.gameObject);
            return aiPanel;
        }
    }
}