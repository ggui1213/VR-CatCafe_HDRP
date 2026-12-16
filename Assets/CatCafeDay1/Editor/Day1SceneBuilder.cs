using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace CatCafe.Day1.EditorTools
{
    /// <summary>Copies CoffeeShopFinal and adds the Day 1 loop to the copy. The original scene is only read, never saved.</summary>
    public static class Day1SceneBuilder
    {
        public const string SourceScene = "Assets/Scenes/CoffeeShopFinal.unity";
        public const string Day1Scene = "Assets/Scenes/CoffeeShop_Day1.unity";
        const string Root = "Assets/CatCafeDay1";
        const string Props = "Assets/Coffee_Shop_UNITY(1)/Coffee_shop/models/prefabs/";
        const string SimulatorPrefab = "Assets/Samples/XR Interaction Toolkit/3.3.2/XR Interaction Simulator/XR Interaction Simulator.prefab";
        const string WorkingCat = "Adult Cat 02 Gray (Pettable)";

        static readonly Color Paper = Hex("FFF8EF"), Ink = Hex("2B2422"), Grey = Hex("7A6E68"), Pink = Hex("FF7BA5"), Teal = Hex("3FA796"), DarkWood = Hex("5A3A28"), Skin = Hex("F0C9A8");

        static TMP_FontAsset font;
        static DayManager day;
        static Camera headCamera;
        static Transform world;

        [MenuItem("Cat Cafe/Day 1/Open Day 1 Scene", priority = 200)]
        static void Open()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Day1Scene) == null) Build();
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Day1Scene);
        }

        [MenuItem("Cat Cafe/Day 1/Edit Numbers (Economy Config)", priority = 201)]
        static void SelectConfig() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<EconomyConfig>(Root + "/EconomyConfig.asset");

        [MenuItem("Cat Cafe/Day 1/Rebuild Day 1 Scene From CoffeeShopFinal", priority = 220)]
        static void BuildFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Day1Scene) != null &&
                !EditorUtility.DisplayDialog("Rebuild Day 1", "This replaces CoffeeShop_Day1 with a fresh copy of CoffeeShopFinal. Anything you changed by hand in CoffeeShop_Day1 is lost. CoffeeShopFinal is not touched.", "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            foreach (string folder in new[] { "Materials", "Prefabs", "Fonts" })
                if (!AssetDatabase.IsValidFolder($"{Root}/{folder}")) AssetDatabase.CreateFolder(Root, folder);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontBuilder.FontPath);
            if (!font) font = FontBuilder.Build();

            var scene = EditorSceneManager.OpenScene(SourceScene);
            if (!EditorSceneManager.SaveScene(scene, Day1Scene)) throw new System.Exception("Could not create " + Day1Scene);

            headCamera = Camera.main;
            world = new GameObject("Day 1").transform;
            day = new GameObject("Day Manager").AddComponent<DayManager>();
            day.transform.SetParent(world);
            day.config = LoadOrCreateConfig();
            day.head = headCamera.transform;
            day.door = Point("Door", world, new Vector3(-0.25f, 0f, 4.65f), 180f);
            day.guestPrefab = BuildGuestPrefab();
            day.floatingTextPrefab = BuildFloatingTextPrefab();
            day.tables = new[]
            {
                BuildTable("Table A", new Vector3(0.35f, 0f, 2.75f), -1f),
                BuildTable("Table B", new Vector3(-1.9f, 0f, 1.2f), 1f),
            };
            var bowl = BuildBowl();
            BuildCat(bowl);
            BuildCounter();
            BuildStartBoard();
            BuildTablet();
            BuildSimulator();
            BakeNavigation();

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Day1] Built " + Day1Scene);
        }

        static EconomyConfig LoadOrCreateConfig()
        {
            string path = Root + "/EconomyConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<EconomyConfig>(path);
            if (config) return config;
            config = ScriptableObject.CreateInstance<EconomyConfig>();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        // ---------- Room ----------

        /// <param name="side">-1: guests and cat come round the left of the chair; 1: round the right.</param>
        static TableStation BuildTable(string name, Vector3 position, float side)
        {
            var root = Point(name, world, position, 0f);
            Prop("round_table", root, Vector3.zero, 0f);
            Prop("Chair", root, new Vector3(0f, 0f, 0.72f), 180f);
            var table = root.gameObject.AddComponent<TableStation>();
            table.day = day;
            table.seat = Point("Seat", root, new Vector3(0f, 0f, 0.72f), 180f);
            table.aisle = Point("Aisle", root, new Vector3(0.62f * side, 0f, 0.95f), 180f);
            table.catSpot = Point("Cat Spot", root, new Vector3(0.78f * side, 0f, 0.35f), 0f);
            table.underSpot = Point("Under Spot", root, new Vector3(0f, 0f, -0.3f), 0f);
            table.plateSpot = Point("Plate Spot", root, new Vector3(0f, 0.81f, 0.22f), 0f);
            return table;
        }

        static CanBowl BuildBowl()
        {
            var root = Point("Cat Bowl", world, new Vector3(-0.45f, 0f, 1.4f), 0f);
            Prop("Tableware_2_6", root, Vector3.zero, 0f);
            var food = Shape(PrimitiveType.Sphere, "Food", root, new Vector3(0f, 0.045f, 0f), new Vector3(0.15f, 0.05f, 0.15f), Hex("B5633C"));
            food.gameObject.SetActive(false);
            var bowl = root.gameObject.AddComponent<CanBowl>();
            bowl.day = day;
            bowl.food = food.gameObject;
            bowl.catSpot = Point("Cat Spot", root, new Vector3(-0.3f, 0f, 0.24f), 0f);
            return bowl;
        }

        static void BuildCat(CanBowl bowl)
        {
            CatIndoorRoaming working = null;
            foreach (var roaming in Object.FindObjectsByType<CatIndoorRoaming>(FindObjectsSortMode.None))
            {
                if (roaming.name == WorkingCat) working = roaming;
                else roaming.gameObject.SetActive(false); // Day 1 has one cat; the others wait for later days
            }
            if (!working) throw new System.Exception("Cat not found: " + WorkingCat);

            working.transform.SetPositionAndRotation(new Vector3(-1.2f, 0f, 2.6f), Quaternion.Euler(0f, 240f, 0f));
            working.indoorBounds = new Bounds(new Vector3(-1.9f, 0f, 2.3f), new Vector3(6f, 1f, 4.4f)); // stay in the front room
            working.GetComponent<CatPerching>().visitChance = 0f;
            working.GetComponent<Animator>().runtimeAnimatorController = BuildAnimator(working.GetComponent<Animator>().runtimeAnimatorController);

            var cat = working.gameObject.AddComponent<CatShift>();
            cat.day = day;
            cat.bowl = bowl;
            cat.wand = Object.FindFirstObjectByType<CatTeaserWand>();
            cat.fur = working.GetComponentsInChildren<Renderer>().Where(r => r.name == "Cat_Body" || r.name == "Cat_Fur").ToArray();
            day.cat = cat;
            foreach (var edited in new Object[] { working, working.GetComponent<CatPerching>(), working.GetComponent<Animator>(), working.transform }) EditorUtility.SetDirty(edited);
        }

        /// <summary>A copy of her controller with one more state, Eat. The original is not changed.</summary>
        static AnimatorController BuildAnimator(RuntimeAnimatorController original)
        {
            string path = Root + "/CatDay1.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller) return controller;
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original), path);
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            string clips = AssetDatabase.FindAssets("\"Cat_Eat 1\" t:Model").Select(AssetDatabase.GUIDToAssetPath).First();
            controller.layers[0].stateMachine.AddState("Eat").motion = AssetDatabase.LoadAllAssetsAtPath(clips).OfType<AnimationClip>().First(c => c.name == "Cat_Eat1_Loop");
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---------- Counter ----------

        static void BuildCounter()
        {
            // The long island faces the player's starting point. Its top is 1 m high.
            var counter = Point("Pickup Counter", world, new Vector3(-0.02f, 1f, 0f), 0f);
            Dispenser(counter, "Bread", 0.5f, "面包", BuildPlatePrefab());
            Dispenser(counter, "Cans", 0.12f, "罐头", BuildCanPrefab());

            var treats = Point("Treats", counter, new Vector3(0f, 0.04f, -0.26f), 0f);
            treats.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var menu = Object.FindFirstObjectByType<WristTreatMenu>();
            menu.enabled = false; // its free, unlimited treats are replaced by stock from the shop
            menu.panel.gameObject.SetActive(false);
            menu.treat.home = treats;
            EditorUtility.SetDirty(menu.treat);
            var supply = treats.gameObject.AddComponent<TreatSupply>();
            supply.day = day;
            supply.tube = menu.treat;
            supply.cat = day.cat.GetComponent<CatTreatFeeding>();
            supply.label = ShelfTag(counter, -0.26f, "零食 ×0");

            var cakes = Point("Cake Shelf", counter, new Vector3(0f, 0.012f, -0.46f), 0f);
            var shelf = Point("Shelf", cakes, Vector3.zero, 0f);
            Prop("Tableware_2_3", shelf, Vector3.zero, 0f);
            Prop("cake_3", shelf, new Vector3(0.08f, 0.01f, 0f), 0f);
            var show = cakes.gameObject.AddComponent<ShowWhenCakeShelf>();
            show.day = day;
            show.shelf = shelf.gameObject;
            shelf.gameObject.SetActive(false);
        }

        static void Dispenser(Transform counter, string name, float z, string label, CafeItem prefab)
        {
            var slot = Point(name, counter, new Vector3(0f, 0.012f, z), 0f);
            var dispenser = slot.gameObject.AddComponent<ItemDispenser>();
            dispenser.day = day;
            dispenser.prefab = prefab;
            dispenser.slot = slot;
            dispenser.labelName = label;
            dispenser.label = ShelfTag(counter, z, label);
        }

        static TMP_Text ShelfTag(Transform counter, float z, string text)
        {
            var canvas = WorldCanvas("Tag " + text, counter, new Vector2(300, 110), 0.001f);
            canvas.localPosition = new Vector3(-0.145f, -0.09f, z);
            canvas.localRotation = Quaternion.LookRotation(Vector3.right);
            Panel(canvas, "Card", new Rect(0, 0, 300, 110), Paper);
            Panel(canvas, "Accent", new Rect(0, 100, 300, 10), Pink);
            return Label(canvas, "Text", new Rect(0, 0, 300, 100), text, 60, Ink, TextAlignmentOptions.Center);
        }

        static CafeItem BuildPlatePrefab()
        {
            var root = new GameObject("Bread Plate");
            Prop("Tableware_2_3", root.transform, Vector3.zero, 0f);
            Prop("croissant_1", root.transform, new Vector3(0f, 0.006f, 0f), 35f);
            return ItemPrefab(root, ItemType.Plate, new Vector3(0f, 0.035f, 0f), new Vector3(0.23f, 0.08f, 0.23f), 0.25f);
        }

        static CafeItem BuildCanPrefab()
        {
            var root = new GameObject("Cat Can");
            Shape(PrimitiveType.Cylinder, "Tin", root.transform, new Vector3(0f, 0.022f, 0f), new Vector3(0.085f, 0.022f, 0.085f), Hex("C9CDD2"), 0.8f, 0.75f);
            Shape(PrimitiveType.Cylinder, "Band", root.transform, new Vector3(0f, 0.022f, 0f), new Vector3(0.087f, 0.015f, 0.087f), Pink);
            Shape(PrimitiveType.Cylinder, "Lid Dot", root.transform, new Vector3(0f, 0.0445f, 0f), new Vector3(0.035f, 0.0008f, 0.035f), Pink);
            return ItemPrefab(root, ItemType.Can, new Vector3(0f, 0.022f, 0f), new Vector3(0.087f, 0.045f, 0.087f), 0.15f);
        }

        static CafeItem ItemPrefab(GameObject root, ItemType type, Vector3 center, Vector3 size, float mass)
        {
            foreach (var part in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            var body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.isKinematic = true; // RoomGrabbablePhysics turns physics on once it has been held
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            root.AddComponent<RoomGrabbablePhysics>();
            root.AddComponent<CafeItem>().type = type;
            return SavePrefab(root).GetComponent<CafeItem>();
        }

        // ---------- Guests (placeholder people) ----------

        static GuestController BuildGuestPrefab()
        {
            var root = new GameObject("Guest");
            var guest = root.AddComponent<GuestController>();
            guest.model = Point("Model", root.transform, Vector3.zero, 0f);
            guest.body = Shape(PrimitiveType.Capsule, "Body", guest.model, new Vector3(0f, 0.68f, 0f), new Vector3(0.36f, 0.6f, 0.28f), Hex("6E8FB5")).GetComponent<Renderer>();
            guest.outfits = new[] { Hex("6E8FB5"), Hex("D98C6A"), Hex("7FA87A"), Hex("B58AC2") };
            Shape(PrimitiveType.Sphere, "Head", guest.model, new Vector3(0f, 1.42f, 0f), new Vector3(0.25f, 0.28f, 0.25f), Skin);
            Shape(PrimitiveType.Sphere, "Hair", guest.model, new Vector3(0f, 1.47f, -0.025f), new Vector3(0.275f, 0.26f, 0.27f), Ink);
            foreach (float x in new[] { -0.05f, 0.05f })
                Shape(PrimitiveType.Sphere, "Eye", guest.model, new Vector3(x, 1.42f, 0.12f), new Vector3(0.025f, 0.035f, 0.02f), Ink);
            guest.popupPoint = Point("Popup Point", guest.model, new Vector3(0f, 1.85f, 0f), 0f);

            var sign = Point("Order Sign", guest.model, new Vector3(0f, 1.82f, 0f), 0f);
            sign.gameObject.AddComponent<Billboard>();
            var canvas = WorldCanvas("Canvas", sign, new Vector2(400, 200), 0.001f);
            Panel(canvas, "Card", new Rect(0, 0, 400, 200), Paper);
            Panel(canvas, "Accent", new Rect(0, 184, 400, 16), Pink);
            guest.signText = Label(canvas, "Text", new Rect(0, 0, 400, 184), "面包", 120, Ink, TextAlignmentOptions.Center);
            guest.sign = sign.gameObject;
            return SavePrefab(root).GetComponent<GuestController>();
        }

        static FloatingText BuildFloatingTextPrefab()
        {
            var root = new GameObject("Floating Text");
            var floating = root.AddComponent<FloatingText>();
            var canvas = WorldCanvas("Canvas", root.transform, new Vector2(400, 200), 0.0012f);
            floating.text = Label(canvas, "Text", new Rect(0, 0, 400, 200), "+40", 150, Pink, TextAlignmentOptions.Center);
            return SavePrefab(root).GetComponent<FloatingText>();
        }

        // ---------- UI ----------

        static void BuildStartBoard()
        {
            var root = Point("Start Board", world, new Vector3(0.1f, 1.5f, 0.12f), 90f);
            foreach (float x in new[] { -0.3f, 0.3f })
                Shape(PrimitiveType.Cube, "Leg", root, new Vector3(x, -0.36f, 0.03f), new Vector3(0.03f, 0.3f, 0.03f), DarkWood);
            Shape(PrimitiveType.Cube, "Frame", root, new Vector3(0f, 0f, 0.025f), new Vector3(0.74f, 0.54f, 0.04f), DarkWood);
            var canvas = WorldCanvas("Canvas", root, new Vector2(700, 500), 0.001f);
            Panel(canvas, "Background", new Rect(0, 0, 700, 500), Paper);
            var board = root.gameObject.AddComponent<StartBoard>();
            board.day = day;
            board.title = Label(canvas, "Title", new Rect(40, 40, 620, 100), "第 1 天", 76, Ink, TextAlignmentOptions.Center);
            board.hint = Label(canvas, "Hint", new Rect(40, 150, 620, 120), "准备好就开门", 38, Grey, TextAlignmentOptions.Center);
            board.startButton = MakeButton(canvas, "Start Button", new Rect(150, 310, 400, 130), "开始营业", 56, out _);
        }

        static void BuildTablet()
        {
            var menu = Object.FindFirstObjectByType<WristTreatMenu>(FindObjectsInactive.Include);
            var root = Point("Wrist Tablet", world, Vector3.zero, 0f);
            var tablet = root.gameObject.AddComponent<WristTablet>();
            tablet.day = day;
            tablet.head = headCamera.transform;
            tablet.wrist = menu.leftHand;
            tablet.haptics = menu.leftHand.GetComponentInParent<HapticImpulsePlayer>();

            var canvas = WorldCanvas("Panel", root, new Vector2(560, 640), 0.0005f);
            tablet.panel = canvas.gameObject;
            Panel(canvas, "Frame", new Rect(0, 0, 560, 640), Ink);
            Panel(canvas, "Screen", new Rect(10, 10, 540, 620), Paper);

            var shift = Page(canvas, "Shift Page");
            tablet.shiftPage = shift.gameObject;
            tablet.dayText = Label(shift, "Day", new Rect(36, 30, 220, 56), "第 1 天", 40, Ink, TextAlignmentOptions.Left);
            tablet.timeText = Label(shift, "Time", new Rect(260, 24, 264, 66), "3:00", 54, Ink, TextAlignmentOptions.Right);
            tablet.coinsText = Label(shift, "Coins", new Rect(36, 92, 488, 52), "金币 0", 38, Pink, TextAlignmentOptions.Left);
            Panel(shift, "Line 1", new Rect(36, 156, 488, 3), Hex("E8DDD2"));
            tablet.catNameText = Label(shift, "Cat Name", new Rect(36, 172, 180, 44), "小灰", 34, Ink, TextAlignmentOptions.Left);
            Label(shift, "Bowl Label", new Rect(200, 174, 324, 44), "智能食盆 · 饱腹估计", 28, Grey, TextAlignmentOptions.Right);
            var track = Panel(shift, "Fullness Track", new Rect(36, 226, 488, 28), Hex("E8DDD2"));
            var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
            fill.transform.SetParent(track.transform, false);
            fill.color = Teal;
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            tablet.fullnessFill = fill;
            Panel(shift, "Line 2", new Rect(36, 280, 488, 3), Hex("E8DDD2"));
            Label(shift, "Guests Title", new Rect(36, 294, 488, 38), "客人", 28, Grey, TextAlignmentOptions.Left);
            tablet.guestText = Label(shift, "Guests", new Rect(36, 334, 488, 48), "暂时没有客人", 34, Ink, TextAlignmentOptions.Left);
            Panel(shift, "Line 3", new Rect(36, 404, 488, 3), Hex("E8DDD2"));
            Label(shift, "Reviews Title", new Rect(36, 418, 488, 38), "最新评价", 28, Grey, TextAlignmentOptions.Left);
            tablet.reviewText = Label(shift, "Reviews", new Rect(36, 460, 488, 140), "还没有评价", 30, Ink, TextAlignmentOptions.TopLeft);
            tablet.reviewText.lineSpacing = 12;

            var shop = Page(canvas, "Shop Page");
            tablet.shopPage = shop.gameObject;
            Label(shop, "Title", new Rect(36, 26, 240, 60), "商店", 48, Ink, TextAlignmentOptions.Left);
            tablet.shopCoinsText = Label(shop, "Coins", new Rect(260, 30, 264, 54), "金币 0", 38, Pink, TextAlignmentOptions.Right);
            tablet.shopSummaryText = Label(shop, "Summary", new Rect(36, 92, 488, 40), "", 26, Grey, TextAlignmentOptions.Left);
            tablet.buyCans = MakeButton(shop, "Buy Cans", new Rect(36, 148, 488, 92), "", 30, out tablet.cansText, quiet: true);
            tablet.buyTreats = MakeButton(shop, "Buy Treats", new Rect(36, 254, 488, 92), "", 30, out tablet.treatsText, quiet: true);
            tablet.buyCake = MakeButton(shop, "Buy Cake Shelf", new Rect(36, 360, 488, 92), "", 30, out tablet.cakeText, quiet: true);
            tablet.nextDay = MakeButton(shop, "Next Day", new Rect(36, 484, 488, 112), "开始第 2 天", 42, out tablet.nextDayText);
            shop.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);
        }

        static RectTransform WorldCanvas(string name, Transform parent, Vector2 size, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = headCamera;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            go.AddComponent<GraphicRaycaster>(); // lets the mouse click buttons in the Game view
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * scale;
            return rect;
        }

        static RectTransform Place(GameObject go, Transform parent, Rect r)
        {
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(r.x, -r.y);
            rect.sizeDelta = r.size;
            return rect;
        }

        static Transform Page(Transform parent, string name) => Place(new GameObject(name, typeof(RectTransform)), parent, new Rect(0, 0, 560, 640));

        static Image Panel(Transform parent, string name, Rect r, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            Place(image.gameObject, parent, r);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Label(Transform parent, string name, Rect r, string value, float size, Color color, TextAlignmentOptions align)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            Place(text.gameObject, parent, r);
            Style(text, value, size, color, align);
            text.raycastTarget = false;
            return text;
        }

        static Button MakeButton(Transform parent, string name, Rect r, string value, float size, out TMP_Text label, bool quiet = false)
        {
            var image = Panel(parent, name, r, Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Color normal = quiet ? Hex("F3E8DC") : Pink;
            button.colors = new ColorBlock
            {
                normalColor = normal, selectedColor = normal,
                highlightedColor = quiet ? Hex("FFD3E0") : Hex("FF9DBD"), pressedColor = quiet ? Pink : Hex("E85C8A"),
                disabledColor = Hex("E9E4DF"), colorMultiplier = 1f, fadeDuration = 0.08f
            };
            label = Label(image.transform, "Label", new Rect(0, 0, r.width, r.height), value, size, Ink, TextAlignmentOptions.Center);
            return button;
        }

        static void Style(TMP_Text text, string value, float size, Color color, TextAlignmentOptions align)
        {
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        // ---------- Systems ----------

        static void BuildSimulator()
        {
            var go = new GameObject("XR Simulator (editor only)") { tag = "EditorOnly" };
            go.transform.SetParent(world);
            go.AddComponent<EditorSimulator>().simulatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab);
        }

        /// <summary>The cats' navigation baked again for this copy, so it knows about the new tables and chairs. Her NavMesh asset is not changed.</summary>
        static void BakeNavigation()
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(new Bounds(new Vector3(0f, 1f, 0f), new Vector3(14f, 4f, 14f)), 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component && (s.component.GetComponentInParent<PettableCat>() || s.component.GetComponentInParent<CafeItem>() || s.component.GetComponentInParent<CatTeaserWand>() || s.component.GetComponentInParent<CatTreatTube>()));
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.18f;
            settings.agentHeight = 0.45f;
            settings.agentClimb = 0.05f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.04f;
            settings.minRegionArea = 0.3f;
            // Cut at 65 cm: table tops are above that, so the floor under a table stays walkable for a cat.
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(new Vector3(0f, 0.25f, 0f), new Vector3(12f, 0.8f, 11f)), Vector3.zero, Quaternion.identity);
            string path = Root + "/CatNavMeshDay1.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            var surface = Object.FindFirstObjectByType<NavMeshSurface>();
            surface.navMeshData = data;
            EditorUtility.SetDirty(surface);
        }

        // ---------- Pieces ----------

        static Transform Prop(string prefab, Transform parent, Vector3 position, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Props + prefab + ".prefab"), parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go.transform;
        }

        static Transform Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Color color, float metallic = 0f, float smoothness = 0.3f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Material(color, metallic, smoothness);
            return go.transform;
        }

        static Material Material(Color color, float metallic, float smoothness)
        {
            string path = $"{Root}/Materials/{ColorUtility.ToHtmlStringRGB(color)}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find("HDRP/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Transform Point(string name, Transform parent, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        static GameObject SavePrefab(GameObject go)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/Prefabs/{go.name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
