using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DrownedTalcum.EditorTools
{
    /// <summary>
    /// Меню «Тальк». Собирает из примитивов префабы и тестовую комнату в папку Generated.
    /// За пределами Generated ничего не пишет.
    /// </summary>
    public static class TestRoomBuilder
    {
        private const string Root = "Assets/_Talc/Generated";
        public const string ScenePath = Root + "/TalcTestRoom.unity";
        private const string PlayerPath = Root + "/Prefabs/Player.prefab";
        private const string HudPath = Root + "/Prefabs/HUD.prefab";

        private static readonly Color Snow = new Color(0.82f, 0.85f, 0.87f);

        private class Kit
        {
            public readonly Dictionary<Tint, Material> tints = new Dictionary<Tint, Material>();
            public Material snow, concrete, crate, target, targetHead, boiler, stand, impact, flash, talc;
            public WeaponData pistol;
            public ModifierData suppressor, longMagazine, talcPinch;
        }

        [MenuItem("Тальк/Собрать тестовую комнату", priority = 0)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Тальк", "Сначала останови Play.", "Ок");
                return;
            }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Тальк",
                    "Комната уже собрана. Пересборка перезапишет префабы и сцену в папке Generated. " +
                    "Числа оружия и модификаторов останутся твоими.", "Пересобрать", "Отмена")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { "Materials", "Data", "Prefabs" })
                Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();

            // Сцена создаётся первой: временные объекты не должны попасть в открытую сцену автора.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit kit = CreateKit();
            GameObject player = SavePrefab(BuildPlayer(kit), PlayerPath);
            GameObject hud = SavePrefab(BuildHud(), HudPath);
            GameObject dummy = SavePrefab(BuildDummy(kit), Root + "/Prefabs/TargetDummy.prefab");
            GameObject crate = SavePrefab(BuildAmmoCrate(kit), Root + "/Prefabs/AmmoCrate.prefab");
            GameObject boiler = SavePrefab(BuildBoiler(kit), Root + "/Prefabs/Boiler.prefab");
            GameObject stand = SavePrefab(BuildStand(kit), Root + "/Prefabs/ModifierStand.prefab");

            BuildRoom(kit, player, hud, dummy, crate, boiler, stand);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Тальк: комната собрана. Жми Play. F1 открывает админ-меню.");
        }

        [MenuItem("Тальк/Открыть тестовую комнату", priority = 1)]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Тальк/Открыть тестовую комнату", validate = true)]
        private static bool CanOpen() => File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode;

        // ---------- Данные и материалы ----------

        private static Kit CreateKit()
        {
            var kit = new Kit
            {
                snow = Mat("Snow", Snow, 0.15f),
                concrete = Mat("Concrete", new Color(0.42f, 0.43f, 0.43f), 0.1f),
                crate = Mat("Crate", new Color(0.36f, 0.27f, 0.17f), 0.1f),
                target = Mat("Target", new Color(0.55f, 0.5f, 0.42f), 0.1f),
                targetHead = Mat("TargetHead", new Color(0.7f, 0.2f, 0.15f), 0.1f),
                boiler = Mat("Boiler", new Color(0.5f, 0.22f, 0.1f), 0.3f, new Color(1.6f, 0.45f, 0.1f)),
                stand = Mat("Stand", new Color(0.25f, 0.28f, 0.3f), 0.2f),
                impact = Mat("Impact", new Color(0.05f, 0.05f, 0.05f), 0f),
                flash = Mat("Flash", new Color(1f, 0.8f, 0.4f), 0f, new Color(6f, 3.5f, 1.2f)),
                talc = Mat("Talc", new Color(0.92f, 0.93f, 0.9f), 0.05f, new Color(0.25f, 0.27f, 0.25f)),
                pistol = Data<WeaponData>("Pistol", _ => { }),
                suppressor = Data<ModifierData>("Suppressor", m =>
                {
                    m.title = "Глушитель";
                    m.changes = new[]
                    {
                        new StatChange(StatId.Recoil, StatOp.Multiply, 0.75f),
                        new StatChange(StatId.Spread, StatOp.Multiply, 0.8f),
                        new StatChange(StatId.Damage, StatOp.Multiply, 0.85f)
                    };
                }),
                longMagazine = Data<ModifierData>("LongMagazine", m =>
                {
                    m.title = "Длинный магазин";
                    m.changes = new[]
                    {
                        new StatChange(StatId.MagazineSize, StatOp.Add, 6f),
                        new StatChange(StatId.ReloadTime, StatOp.Multiply, 1.25f)
                    };
                }),
                talcPinch = Data<ModifierData>("TalcPinch", m =>
                {
                    m.title = "Щепоть талька";
                    m.target = ModifierTarget.Player;
                    m.duration = 20f;
                    m.talcDose = 35f;
                    m.changes = new[]
                    {
                        new StatChange(StatId.MoveSpeed, StatOp.Multiply, 1.25f),
                        new StatChange(StatId.FireRate, StatOp.Multiply, 1.3f),
                        new StatChange(StatId.Recoil, StatOp.Multiply, 0.7f)
                    };
                })
            };
            kit.tints[Tint.Metal] = Mat("Metal", new Color(0.33f, 0.35f, 0.38f), 0.55f);
            kit.tints[Tint.DarkMetal] = Mat("DarkMetal", new Color(0.1f, 0.11f, 0.12f), 0.45f);
            kit.tints[Tint.Grip] = Mat("Grip", new Color(0.24f, 0.15f, 0.09f), 0.2f);
            kit.tints[Tint.Skin] = Mat("Skin", new Color(0.72f, 0.52f, 0.42f), 0.25f);
            kit.tints[Tint.Sleeve] = Mat("Sleeve", new Color(0.23f, 0.27f, 0.21f), 0.05f);
            kit.tints[Tint.Glove] = Mat("Glove", new Color(0.15f, 0.13f, 0.12f), 0.15f);
            return kit;
        }

        /// <summary>Готовый файл не трогает: числа, которые автор поменял, переживают пересборку.</summary>
        private static T Data<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = Root + "/Data/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Шейдер берётся под текущий рендер. После перехода на URP достаточно пересобрать комнату.</summary>
        private static Material Mat(string name, Color color, float smoothness, Color? emission = null)
        {
            bool scriptable = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(scriptable ? "Universal Render Pipeline/Lit" : "Standard");
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && material.shader == shader) return material;

            bool isNew = material == null;
            if (isNew) material = new Material(shader);
            else material.shader = shader;
            material.SetColor(scriptable ? "_BaseColor" : "_Color", color);
            material.SetFloat(scriptable ? "_Smoothness" : "_Glossiness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", emission.Value);
            }
            if (isNew) AssetDatabase.CreateAsset(material, path);
            else EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject SavePrefab(GameObject instance, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        // ---------- Кирпичики ----------

        private static Transform Node(string name, Transform parent, Vector3 position = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go.transform;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            if (!collider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            return Primitive(PrimitiveType.Cube, name, parent, position, scale, material, true);
        }

        private static void AddPart(Part part, Transform parent, Kit kit)
        {
            Material material = kit.tints[part.tint];
            switch (part.shape)
            {
                case Shape.Box:
                    Primitive(PrimitiveType.Cube, part.name, parent, part.a, part.size, material, false)
                        .transform.localRotation = Quaternion.Euler(part.b);
                    break;
                case Shape.Cylinder:
                    // Высота цилиндра в Unity 2 метра при масштабе 1.
                    Primitive(PrimitiveType.Cylinder, part.name, parent, part.a,
                            new Vector3(part.size.x, part.size.y * 0.5f, part.size.z), material, false)
                        .transform.localRotation = Quaternion.Euler(part.b);
                    break;
                case Shape.Limb:
                    Transform limb = Node(part.name, parent);
                    Vector3 axis = part.b - part.a;
                    float width = part.size.x;
                    Primitive(PrimitiveType.Cylinder, "Bone", limb, (part.a + part.b) * 0.5f,
                            new Vector3(width, axis.magnitude * 0.5f, width), material, false)
                        .transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
                    Primitive(PrimitiveType.Sphere, "Start", limb, part.a, Vector3.one * width, material, false);
                    Primitive(PrimitiveType.Sphere, "End", limb, part.b, Vector3.one * width, material, false);
                    break;
            }
        }

        // ---------- Игрок ----------

        private static GameObject BuildPlayer(Kit kit)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            var body = root.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.32f;
            body.center = Vector3.up * 0.9f;
            body.stepOffset = 0.35f;

            var input = root.AddComponent<PlayerInputReader>();
            var modifiers = root.AddComponent<ModifierStack>();
            var motor = root.AddComponent<PlayerMotor>();
            var vitals = root.AddComponent<PlayerVitals>();
            var interactor = root.AddComponent<PlayerInteractor>();
            var rig = root.AddComponent<PlayerRig>();
            var admin = root.AddComponent<AdminMenu>();

            Transform head = Node("Head", root.transform, new Vector3(0f, 1.65f, 0f));
            Transform cameraNode = Node("Camera", head);
            cameraNode.gameObject.tag = "MainCamera";
            var camera = cameraNode.gameObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 300f;
            camera.fieldOfView = 70f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Snow;
            cameraNode.gameObject.AddComponent<AudioListener>();

            Transform arms = Node("Arms", cameraNode);
            var view = arms.gameObject.AddComponent<ViewModelMotion>();
            arms.localPosition = view.hipPosition;
            Weapon weapon = BuildPistol(arms, kit, rig);

            motor.input = input;
            motor.modifiers = modifiers;
            motor.head = head;
            interactor.player = rig;
            admin.player = rig;
            view.input = input;
            view.motor = motor;
            view.weapon = weapon;
            view.viewCamera = camera;
            rig.input = input;
            rig.motor = motor;
            rig.vitals = vitals;
            rig.modifiers = modifiers;
            rig.interactor = interactor;
            rig.viewCamera = camera;
            rig.viewModel = view;
            rig.weapon = weapon;
            return root;
        }

        private static Weapon BuildPistol(Transform arms, Kit kit, PlayerRig rig)
        {
            Transform root = Node("Pistol", arms);
            var weapon = root.gameObject.AddComponent<Weapon>();
            var stack = root.gameObject.AddComponent<ModifierStack>();
            var animator = root.gameObject.AddComponent<PistolAnimator>();
            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            var groups = new Dictionary<Group, Transform>
            {
                [Group.Frame] = Node("Frame", root),
                [Group.Slide] = Node("Slide", root),
                [Group.Magazine] = Node("Magazine", root),
                [Group.RightHand] = Node("RightHand", root),
                [Group.LeftHand] = Node("LeftHand", root),
                [Group.Suppressor] = Node("Suppressor", root)
            };
            // Длинный магазин едет вместе с магазином при перезарядке.
            groups[Group.LongMagazine] = Node("LongMagazine", groups[Group.Magazine]);
            foreach (Part part in Blockout.Parts) AddPart(part, groups[part.group], kit);

            Transform muzzle = Node("Muzzle", root, Blockout.Muzzle);
            Transform flash = Node("Flash", muzzle);
            Primitive(PrimitiveType.Cube, "FlashA", flash, Vector3.zero, new Vector3(0.09f, 0.012f, 0.05f), kit.flash, false);
            Primitive(PrimitiveType.Cube, "FlashB", flash, Vector3.zero, new Vector3(0.012f, 0.09f, 0.05f), kit.flash, false);
            var light = flash.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.35f);
            light.range = 7f;
            light.intensity = 3f;

            weapon.source = kit.pistol;
            weapon.player = rig;
            weapon.modifiers = stack;
            weapon.sightPoint = Node("SightPoint", root, Blockout.Sight);
            weapon.muzzleFlash = flash.gameObject;
            weapon.audioSource = audio;
            weapon.impactMaterial = kit.impact;

            animator.weapon = weapon;
            animator.slide = groups[Group.Slide];
            animator.magazine = groups[Group.Magazine];
            animator.leftHand = groups[Group.LeftHand];

            AddWeaponPart(root, stack, kit.suppressor, groups[Group.Suppressor]);
            AddWeaponPart(root, stack, kit.longMagazine, groups[Group.LongMagazine]);
            return weapon;
        }

        private static void AddWeaponPart(Transform root, ModifierStack stack, ModifierData data, Transform visual)
        {
            var part = root.gameObject.AddComponent<WeaponPart>();
            part.stack = stack;
            part.data = data;
            part.visual = visual.gameObject;
            visual.gameObject.SetActive(false);
        }

        // ---------- Предметы ----------

        private static GameObject BuildDummy(Kit kit)
        {
            var root = new GameObject("TargetDummy");
            Transform pivot = Node("Pivot", root.transform);
            Box("Leg", pivot, new Vector3(0f, 0.4f, 0f), new Vector3(0.12f, 0.8f, 0.08f), kit.crate);
            Box("Body", pivot, new Vector3(0f, 1.1f, 0f), new Vector3(0.5f, 0.65f, 0.12f), kit.target);
            GameObject head = Box("Head", pivot, new Vector3(0f, 1.58f, 0f), new Vector3(0.24f, 0.28f, 0.14f), kit.targetHead);
            head.AddComponent<HeadHitbox>();
            root.AddComponent<TargetDummy>().pivot = pivot;
            return root;
        }

        private static GameObject BuildAmmoCrate(Kit kit)
        {
            var root = new GameObject("AmmoCrate");
            Box("Case", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.4f, 0.45f), kit.crate);
            Box("Lid", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.74f, 0.05f, 0.49f), kit.stand);
            root.AddComponent<AmmoCrate>();
            return root;
        }

        private static GameObject BuildBoiler(Kit kit)
        {
            var root = new GameObject("Boiler");
            Box("Base", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.8f, 0.3f, 1.8f), kit.concrete);
            Primitive(PrimitiveType.Cylinder, "Tank", root.transform, new Vector3(0f, 1.3f, 0f),
                new Vector3(1.3f, 1f, 1.3f), kit.boiler, true);
            Primitive(PrimitiveType.Cylinder, "Pipe", root.transform, new Vector3(0f, 3.3f, 0f),
                new Vector3(0.35f, 1.2f, 0.35f), kit.concrete, true);

            Transform glow = Node("Glow", root.transform, new Vector3(0f, 2f, 0f));
            var light = glow.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.5f, 0.2f);
            light.range = 9f;
            light.intensity = 4f;

            Transform zone = Node("HeatZone", root.transform);
            var trigger = zone.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 4f;
            zone.gameObject.AddComponent<HeatZone>();
            return root;
        }

        private static GameObject BuildStand(Kit kit)
        {
            var root = new GameObject("ModifierStand");
            Box("Post", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.4f, 1f, 0.4f), kit.stand);
            Node("Item", root.transform, new Vector3(0f, 1.15f, 0f));
            root.AddComponent<ModifierPickup>().data = kit.suppressor;
            return root;
        }

        // ---------- Комната ----------

        private static void BuildRoom(Kit kit, GameObject player, GameObject hud, GameObject dummy,
            GameObject crate, GameObject boiler, GameObject stand)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.5f, 0.55f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Snow;
            RenderSettings.fogDensity = 0.022f;

            Transform world = new GameObject("World").transform;
            var sun = Node("Sun", world).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.95f, 0.96f, 1f);
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            Box("Floor", world, new Vector3(0f, -0.25f, 10f), new Vector3(24f, 0.5f, 40f), kit.snow);
            Box("WallLeft", world, new Vector3(-12f, 1.75f, 10f), new Vector3(0.4f, 3.5f, 40f), kit.concrete);
            Box("WallRight", world, new Vector3(12f, 1.75f, 10f), new Vector3(0.4f, 3.5f, 40f), kit.concrete);
            Box("WallBack", world, new Vector3(0f, 1.75f, -10f), new Vector3(24f, 3.5f, 0.4f), kit.concrete);
            Box("WallFront", world, new Vector3(0f, 1.75f, 30f), new Vector3(24f, 3.5f, 0.4f), kit.concrete);

            // Проверка движения: шаг, прыжок, присед.
            Box("Step", world, new Vector3(7f, 0.15f, -3f), new Vector3(2f, 0.3f, 2f), kit.concrete);
            Box("JumpBox", world, new Vector3(7f, 0.4f, 0f), new Vector3(2f, 0.8f, 2f), kit.crate);
            Box("CrouchLeft", world, new Vector3(5.9f, 0.7f, 4f), new Vector3(0.3f, 1.4f, 2.5f), kit.concrete);
            Box("CrouchRight", world, new Vector3(8.1f, 0.7f, 4f), new Vector3(0.3f, 1.4f, 2.5f), kit.concrete);
            Box("CrouchRoof", world, new Vector3(7f, 1.5f, 4f), new Vector3(2.5f, 0.2f, 2.5f), kit.concrete);

            // Тир: 5, 10 и 20 метров от старта.
            Place(dummy, world, new Vector3(-1.5f, 0f, 5f));
            Place(dummy, world, new Vector3(1.5f, 0f, 10f));
            Place(dummy, world, new Vector3(0f, 0f, 20f));

            Place(crate, world, new Vector3(-2.5f, 0f, 1.5f));
            Place(boiler, world, new Vector3(-8.5f, 0f, 9f));

            PlaceStand(stand, world, new Vector3(2f, 0f, 2f), kit.suppressor, item =>
                Primitive(PrimitiveType.Cylinder, "Model", item, Vector3.zero, new Vector3(0.07f, 0.13f, 0.07f),
                    kit.tints[Tint.DarkMetal], false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f));
            PlaceStand(stand, world, new Vector3(3f, 0f, 2f), kit.longMagazine, item =>
                Primitive(PrimitiveType.Cube, "Model", item, Vector3.zero, new Vector3(0.05f, 0.24f, 0.08f),
                    kit.tints[Tint.DarkMetal], false));
            PlaceStand(stand, world, new Vector3(4f, 0f, 2f), kit.talcPinch, item =>
                Primitive(PrimitiveType.Sphere, "Model", item, new Vector3(0f, -0.09f, 0f),
                    new Vector3(0.28f, 0.12f, 0.28f), kit.talc, false));

            GameObject playerInstance = Place(player, null, Vector3.zero);
            GameObject hudInstance = Place(hud, null, Vector3.zero);
            var view = hudInstance.GetComponent<HudView>();
            view.player = playerInstance.GetComponent<PlayerRig>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (parent != null) instance.transform.SetParent(parent, false);
            // HUD это Canvas: его Transform ведёт сам Unity.
            if (instance.GetComponent<Canvas>() == null) instance.transform.position = position;
            return instance;
        }

        private static void PlaceStand(GameObject prefab, Transform world, Vector3 position, ModifierData data,
            System.Action<Transform> addModel)
        {
            GameObject instance = Place(prefab, world, position);
            instance.name = "Stand_" + data.name;
            var pickup = instance.GetComponent<ModifierPickup>();
            pickup.data = data;
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
            addModel(instance.transform.Find("Item"));
        }

        // ---------- HUD ----------

        private static GameObject BuildHud()
        {
            var root = new GameObject("HUD", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var view = root.AddComponent<HudView>();
            Transform canvas = root.transform;

            RectTransform overlay = Panel("DamageOverlay", canvas, new Color(0.45f, 0.03f, 0.02f, 0f));
            Stretch(overlay);
            view.damageOverlay = overlay.GetComponent<UnityEngine.UI.Image>();

            // Слева снизу: жизнь, тепло, тальк.
            var corner = new Vector2(0f, 0f);
            view.healthFill = Bar("Жизнь", canvas, corner, new Vector2(40f, 120f), new Color(0.75f, 0.2f, 0.17f), out _);
            view.heatFill = Bar("Тепло", canvas, corner, new Vector2(40f, 80f), new Color(0.95f, 0.55f, 0.2f), out _);
            view.doseFill = Bar("Тальк", canvas, corner, new Vector2(40f, 40f), new Color(0.5f, 0.54f, 0.56f), out RectTransform doseBack);
            view.awakeFill = Panel("Awake", doseBack, new Color(0.95f, 0.96f, 0.93f));
            Stretch(view.awakeFill);
            view.limitMark = Panel("Limit", doseBack, new Color(0.9f, 0.15f, 0.1f));
            view.limitMark.sizeDelta = new Vector2(4f, 8f);
            view.stateText = Label("State", canvas, corner, new Vector2(40f, 160f), new Vector2(400f, 34f), 26,
                TextAnchor.LowerLeft);

            // Справа снизу: патроны, оружие, модификаторы.
            var right = new Vector2(1f, 0f);
            view.ammoText = Label("Ammo", canvas, right, new Vector2(-40f, 66f), new Vector2(400f, 64f), 52, TextAnchor.LowerRight);
            view.weaponText = Label("Weapon", canvas, right, new Vector2(-40f, 36f), new Vector2(400f, 34f), 24, TextAnchor.LowerRight);
            view.modifiersText = Label("Modifiers", canvas, right, new Vector2(-40f, 140f), new Vector2(500f, 220f), 24, TextAnchor.LowerRight);

            BuildCenter(view, canvas);
            return root;
        }

        private static void BuildCenter(HudView view, Transform canvas)
        {
            var center = new Vector2(0.5f, 0.5f);
            view.promptText = Label("Prompt", canvas, center, new Vector2(0f, -110f), new Vector2(700f, 40f), 28, TextAnchor.MiddleCenter);

            RectTransform cross = CenterGroup("Crosshair", canvas, center);
            view.crosshairGroup = cross.gameObject.AddComponent<CanvasGroup>();
            // Порядок как в HudView: вверх, вниз, влево, вправо. Pivot у ближнего к центру края.
            var pivots = new[] { new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                RectTransform line = Panel("Line" + i, cross, new Color(1f, 1f, 1f, 0.9f));
                line.anchorMin = line.anchorMax = center;
                line.pivot = pivots[i];
                line.sizeDelta = i < 2 ? new Vector2(2f, 10f) : new Vector2(10f, 2f);
                line.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
                view.crosshair[i] = line;
            }

            RectTransform marker = CenterGroup("HitMarker", canvas, center);
            view.hitMarker = marker.gameObject.AddComponent<CanvasGroup>();
            view.hitMarker.alpha = 0f;
            view.hitMarkerLines = new UnityEngine.UI.Graphic[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + i * 90f;
                RectTransform line = Panel("Hit" + i, marker, Color.white);
                line.anchorMin = line.anchorMax = center;
                line.sizeDelta = new Vector2(12f, 3f);
                line.localRotation = Quaternion.Euler(0f, 0f, angle);
                line.anchoredPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.right * 16f;
                view.hitMarkerLines[i] = line.GetComponent<UnityEngine.UI.Image>();
            }
        }

        private static RectTransform CenterGroup(string name, Transform parent, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = new Vector2(100f, 100f);
            return rect;
        }

        private static RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Bar(string title, Transform canvas, Vector2 anchor, Vector2 position,
            Color color, out RectTransform back)
        {
            Label(title + "Label", canvas, anchor, position, new Vector2(90f, 24f), 22, TextAnchor.MiddleLeft).text = title;
            back = Panel(title, canvas, new Color(0.05f, 0.06f, 0.07f, 0.7f));
            back.anchorMin = back.anchorMax = back.pivot = anchor;
            back.anchoredPosition = position + new Vector2(95f, 4f);
            back.sizeDelta = new Vector2(280f, 16f);
            RectTransform fill = Panel("Fill", back, color);
            Stretch(fill);
            return fill;
        }

        private static UnityEngine.UI.Text Label(string name, Transform canvas, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text), typeof(UnityEngine.UI.Outline));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = go.GetComponent<UnityEngine.UI.Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            go.GetComponent<UnityEngine.UI.Outline>().effectColor = new Color(0f, 0f, 0f, 0.75f);
            return label;
        }
    }
}
