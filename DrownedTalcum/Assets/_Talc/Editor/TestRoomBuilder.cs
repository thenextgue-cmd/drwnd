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
    /// Меню «Тальк». Собирает из моделей и текстур префабы и тестовую комнату в папку Generated.
    /// За пределами Generated ничего не пишет.
    /// </summary>
    public static class TestRoomBuilder
    {
        private const string Home = "Assets/_Talc";
        private const string Root = Home + "/Generated";
        public const string ScenePath = Root + "/TalcTestRoom.unity";
        /// <summary>Поднимать, когда меняется состав префабов: старая комната предложит пересборку.</summary>
        public const string Version = "4";
        private const string VersionPath = Root + "/version.txt";
        private const string ArmsModel = Home + "/Models/Arms.fbx";
        private const string PropsModel = Home + "/Models/Props.fbx";
        private const string PistolModel = Home + "/Local/X13.fbx";
        private const string FallbackPistolModel = Home + "/Models/FallbackPistol.fbx";

        private static readonly Color Haze = new Color(0.66f, 0.7f, 0.74f);

        // Точки пистолета в его координатах: метры, ствол по +Z.
        private static readonly Vector3 MuzzlePoint = new Vector3(0f, 0.033f, 0.195f);
        private static readonly Vector3 SightPoint = new Vector3(0f, 0.0535f, -0.015f);

        private class Kit
        {
            /// <summary>Ключ = имя материала внутри FBX.</summary>
            public readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
            public Material snow, hole, flash, spark;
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
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                EditorUtility.DisplayDialog("Тальк", "Нужен рендер URP. Открой проект из репозитория drwnd.", "Ок");
                return;
            }
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Тальк",
                    (IsOutdated ? "Комната собрана старой версией кода, её надо пересобрать. " : "Комната уже собрана. ") + "Пересборка перезапишет материалы, префабы и сцену в папке Generated. " +
                    "Числа оружия и модификаторов останутся твоими.", "Пересобрать", "Отмена")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { "Materials", "Meshes", "Data", "Prefabs" })
                Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();

            // Сцена создаётся первой: временные объекты не должны попасть в открытую сцену автора.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit kit = CreateKit();
            GameObject player = SavePrefab(BuildPlayer(kit), "Player");
            GameObject hud = SavePrefab(BuildHud(), "HUD");
            GameObject target = SavePrefab(BuildTarget(kit), "Target");
            GameObject crate = SavePrefab(BuildAmmoCrate(kit), "AmmoCrate");
            GameObject boiler = SavePrefab(BuildBoiler(kit), "Boiler");
            GameObject stand = SavePrefab(BuildStand(kit), "ModifierStand");

            BuildRoom(kit, player, hud, target, crate, boiler, stand);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            File.WriteAllText(VersionPath, Version);
            Debug.Log("Тальк: комната собрана. Жми Play. F1 открывает админ-меню.");
            if (!File.Exists(PistolModel))
                Debug.LogWarning("Тальк: нет " + PistolModel + ", поставлен запасной пистолет. " +
                                 "Положи туда X13.fbx и пересобери комнату.");
        }

        public static bool IsOutdated =>
            File.Exists(ScenePath) && (!File.Exists(VersionPath) || File.ReadAllText(VersionPath) != Version);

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

            // Тон умножается на текстуру. Имена совпадают с материалами внутри FBX.
            kit.materials["Skin"] = Lit("Skin", "Skin", Color.white, 0f, 0.38f);
            kit.materials["Cloth"] = Lit("Cloth", "Cloth", Color.white, 0f, 1f);
            kit.materials["Steel"] = Lit("Steel", "GunMetal", new Color(0.36f, 0.37f, 0.4f), 0.55f, 0.75f);
            kit.materials["Polymer"] = Lit("Polymer", "GunMetal", new Color(0.24f, 0.24f, 0.25f), 0f, 0.5f);
            kit.materials["Grip"] = Lit("Grip", "Wood", new Color(1f, 0.9f, 0.8f), 0f, 1f);
            kit.materials["Brass"] = Lit("Brass", "GunMetal", new Color(1f, 0.78f, 0.42f), 0.7f, 0.85f);
            kit.materials["RustMetal"] = Lit("RustMetal", "RustMetal", Color.white, 0.25f, 0.9f);
            kit.materials["Red"] = Lit("Red", "RustMetal", new Color(1f, 0.42f, 0.38f), 0.1f, 0.9f);
            kit.materials["Wood"] = Lit("Wood", "Wood", Color.white, 0f, 1f);
            kit.materials["Concrete"] = Lit("Concrete", "Concrete", Color.white, 0f, 1f);
            kit.materials["Talc"] = Lit("Talc", "Snow", new Color(1f, 1f, 0.97f), 0f, 0.4f);
            kit.materials["Hot"] = Lit("Hot", "RustMetal", Color.white, 0f, 0.2f);
            kit.materials["Hot"].EnableKeyword("_EMISSION");
            kit.materials["Hot"].SetColor("_EmissionColor", new Color(5f, 1.3f, 0.25f));
            kit.snow = Lit("Snow", "Snow", new Color(0.93f, 0.94f, 0.95f), 0f, 0.8f);
            kit.hole = Transparent("BulletHole", "BulletHole", Color.white, false);
            kit.flash = Transparent("Flash", "Flash", new Color(4f, 3f, 1.8f, 1f), true);
            kit.spark = Transparent("Spark", null, new Color(5f, 3f, 1.2f, 1f), true);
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

        private static Texture2D Tex(string name)
        {
            string path = Home + "/Textures/" + name + ".png";
            if (!File.Exists(path)) return null;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) Debug.LogError("Тальк: " + path + " импортирована не как 2D-текстура. Правый клик по ней, Reimport.");
            return texture;
        }

        private static Material Asset(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Не найден шейдер " + shaderName);
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>PBR: цвет, нормаль (имя_N), гладкость в альфе цвета.</summary>
        private static Material Lit(string name, string texture, Color tint, float metallic, float smoothness)
        {
            Material material = Asset(name, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", Tex(texture));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            Texture2D normal = Tex(texture + "_N");
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }
            // У кожи в текстуре нет альфы, там гладкость задаёт число.
            if (texture != "Skin")
            {
                material.SetFloat("_SmoothnessTextureChannel", 1f);
                material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }
            return material;
        }

        private static Material Transparent(string name, string texture, Color tint, bool additive)
        {
            Material material = Asset(name, "Universal Render Pipeline/Unlit");
            if (texture != null) material.SetTexture("_BaseMap", Tex(texture));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", additive ? (float)CullMode.Off : (float)CullMode.Back);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        private static GameObject SavePrefab(GameObject instance, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Prefabs/" + name + ".prefab");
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

        /// <summary>Достаёт деталь из FBX и ставит наши материалы. Нет детали с таким именем: вернёт null.</summary>
        private static GameObject Model(string file, string part, Transform parent, Kit kit, bool castShadow = true)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (asset == null) throw new FileNotFoundException("Нет модели " + file);
            foreach (MeshFilter filter in asset.GetComponentsInChildren<MeshFilter>(true))
            {
                // Единственный объект в FBX Unity называет именем файла, поэтому смотрим и на имя меша.
                if (!filter.name.EndsWith(part) && !filter.sharedMesh.name.EndsWith(part)) continue;
                var go = new GameObject(part, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                Transform source = filter.transform;
                go.transform.localPosition = asset.transform.InverseTransformPoint(source.position);
                go.transform.localRotation = Quaternion.Inverse(asset.transform.rotation) * source.rotation;
                go.transform.localScale = source.lossyScale;
                go.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;

                Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = Match(materials[i], kit);
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return go;
            }
            return null;
        }

        private static Material Match(Material imported, Kit kit)
        {
            string name = imported != null ? imported.name : "";
            // Unity может назвать материал «Файл-Материал», а Blender дописать «.001».
            string key = name.Substring(name.LastIndexOf('-') + 1).Split('.')[0];
            if (kit.materials.TryGetValue(key, out Material exact)) return exact;
            Debug.LogWarning("Тальк: неизвестный материал в модели: " + name);
            return kit.materials["Steel"];
        }

        private static GameObject Prop(string part, Transform parent, Kit kit)
        {
            GameObject go = Model(PropsModel, part, parent, kit);
            if (go == null) throw new FileNotFoundException("В Props.fbx нет детали " + part);
            return go;
        }

        private static void FitBox(GameObject go)
        {
            Bounds bounds = go.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box = go.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
        }

        private static GameObject Quad(string name, Transform parent, float size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Коробка с развёрткой в метрах: текстура не тянется на длинных стенах.</summary>
        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size,
            Material material, float metersPerTile)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = BoxMesh(name, size, metersPerTile);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.GetComponent<BoxCollider>().size = size;
            return go;
        }

        private static Mesh BoxMesh(string name, Vector3 size, float metersPerTile)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Vector3[] normals = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 normal in normals)
            {
                // u вправо, v вверх, если смотреть на грань снаружи.
                Vector3 up = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(normal, up);
                float width = Mathf.Abs(Vector3.Dot(right, size));
                float height = Mathf.Abs(Vector3.Dot(up, size));
                Vector3 center = Vector3.Scale(normal, size) * 0.5f;
                int start = vertices.Count;
                for (int i = 0; i < 4; i++)
                {
                    float x = i == 1 || i == 2 ? 0.5f : -0.5f;
                    float y = i >= 2 ? 0.5f : -0.5f;
                    vertices.Add(center + right * (x * width) + up * (y * height));
                    uv.Add(new Vector2((x + 0.5f) * width, (y + 0.5f) * height) / metersPerTile);
                }
                triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }

            string path = Root + "/Meshes/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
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
            var traversal = root.AddComponent<PlayerTraversal>();
            var melee = root.AddComponent<PlayerMelee>();
            var targetLock = root.AddComponent<PlayerTargetLock>();
            var locomotion = root.AddComponent<LocomotionState>();
            var admin = root.AddComponent<AdminMenu>();

            Transform head = Node("Head", root.transform, new Vector3(0f, 1.65f, 0f));
            Transform bobNode = Node("HeadBob", head);
            var bob = bobNode.gameObject.AddComponent<HeadbobSystem>();
            Transform cameraNode = Node("Camera", bobNode);
            var shake = cameraNode.gameObject.AddComponent<CameraShake>();
            cameraNode.gameObject.tag = "MainCamera";
            var camera = cameraNode.gameObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 300f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Haze;
            cameraNode.gameObject.AddComponent<AudioListener>();
            EnablePostProcessing(cameraNode.gameObject);

            Transform arms = Node("Arms", cameraNode);
            var view = arms.gameObject.AddComponent<ViewModelMotion>();
            arms.localPosition = view.hipPosition;
            camera.fieldOfView = view.baseFov;

            // Процедурная анимация рук из Dynamic_Fps: качание и наклон вслед за мышью.
            Transform swayNode = Node("Sway", arms);
            var sway = swayNode.gameObject.AddComponent<MotionController>();
            sway.moveSway = true;
            sway.maxMoveX = sway.maxMoveY = 0.02f;
            sway.moveAmountX = sway.moveAmountY = 0.01f;
            sway.inverseMoveX = sway.inverseMoveY = true;
            sway.rotationAmountX = sway.rotationAmountY = sway.rotationAmountZ = 2f;
            sway.maxYrotation = sway.maxZrotation = 7f;
            // Ствол отстаёт от взгляда, а не обгоняет его.
            sway.inverseRotationX = true;
            sway.inverseRotationY = true;

            Weapon weapon = BuildPistol(swayNode, kit, rig);

            motor.input = input;
            motor.modifiers = modifiers;
            motor.head = head;
            interactor.player = rig;
            admin.player = rig;
            traversal.player = rig;
            melee.player = rig;
            targetLock.player = rig;
            locomotion.player = rig;
            bob.motor = motor;
            view.input = input;
            view.motor = motor;
            view.weapon = weapon;
            view.viewCamera = camera;
            view.sway = sway;
            rig.input = input;
            rig.motor = motor;
            rig.vitals = vitals;
            rig.modifiers = modifiers;
            rig.interactor = interactor;
            rig.viewCamera = camera;
            rig.viewModel = view;
            rig.weapon = weapon;
            rig.traversal = traversal;
            rig.melee = melee;
            rig.targetLock = targetLock;
            rig.shake = shake;
            rig.locomotion = locomotion;
            return root;
        }

        /// <summary>Включает постобработку URP на камере без жёсткой ссылки на сборку URP.</summary>
        private static void EnablePostProcessing(GameObject camera)
        {
            System.Type type = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return;
            var serialized = new SerializedObject(camera.AddComponent(type));
            SerializedProperty property = serialized.FindProperty("m_RenderPostProcessing");
            if (property == null) return;
            property.boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Weapon BuildPistol(Transform parent, Kit kit, PlayerRig rig)
        {
            Transform root = Node("Pistol", parent);
            var weapon = root.gameObject.AddComponent<Weapon>();
            var stack = root.gameObject.AddComponent<ModifierStack>();
            var animator = root.gameObject.AddComponent<PistolAnimator>();
            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            string file = File.Exists(PistolModel) ? PistolModel : FallbackPistolModel;
            Transform frame = Node("FrameNode", root);
            Transform slide = Node("SlideNode", root);
            Transform magazine = Node("MagazineNode", root);
            Transform leftArm = Node("LeftArmNode", root);
            GameObject frameModel = Model(file, "_Frame", frame, kit, false);
            Model(file, "_Slide", slide, kit, false);
            Model(file, "_Magazine", magazine, kit, false);
            Model(ArmsModel, "ArmRight", root, kit, false);
            Model(ArmsModel, "ArmLeft", leftArm, kit, false);
            CheckAxes(frameModel);

            Transform suppressor = Node("SuppressorNode", root, MuzzlePoint);
            Model(PropsModel, "Suppressor", suppressor, kit, false);
            Transform longMagazine = Node("LongMagazineNode", magazine);
            Model(PropsModel, "LongMagazine", longMagazine, kit, false);

            Transform flash = Node("Flash", root, MuzzlePoint + Vector3.forward * 0.03f);
            Quad("Front", flash, 0.2f, kit.flash);
            Quad("Side", flash, 0.17f, kit.flash).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Quad("Top", flash, 0.17f, kit.flash).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var light = flash.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.35f);
            light.range = 8f;
            light.intensity = 6f;

            weapon.source = kit.pistol;
            weapon.player = rig;
            weapon.modifiers = stack;
            weapon.sightPoint = Node("SightPoint", root, SightPoint);
            weapon.muzzleFlash = flash.gameObject;
            weapon.audioSource = audio;
            weapon.impactMaterial = kit.hole;
            weapon.sparkMaterial = kit.spark;

            animator.weapon = weapon;
            animator.slide = slide;
            animator.magazine = magazine;
            animator.leftHand = leftArm;

            AddWeaponPart(root, stack, kit.suppressor, suppressor);
            AddWeaponPart(root, stack, kit.longMagazine, longMagazine);
            return weapon;
        }

        /// <summary>Страховка от чужих настроек импорта: ствол обязан смотреть по +Z, рукоять вниз.</summary>
        private static void CheckAxes(GameObject frame)
        {
            Bounds bounds = frame.GetComponent<Renderer>().bounds;
            Vector3 min = bounds.min - frame.transform.parent.position;
            Vector3 max = bounds.max - frame.transform.parent.position;
            bool good = max.z > 0.1f && max.z < 0.4f && min.y < -0.05f && max.z > -min.z;
            if (!good) Debug.LogError("Тальк: пистолет импортирован не в тех осях или масштабе: " + min + " " + max);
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

        private static GameObject BuildTarget(Kit kit)
        {
            var root = new GameObject("Target");
            Transform pivot = Node("Pivot", root.transform);
            Prop("TargetPost", pivot, kit).AddComponent<MeshCollider>();
            FitBox(Prop("TargetBody", pivot, kit));
            GameObject head = Prop("TargetHead", pivot, kit);
            FitBox(head);
            head.AddComponent<HeadHitbox>();
            var dummy = root.AddComponent<TargetDummy>();
            dummy.pivot = pivot;
            dummy.flash = root.AddComponent<HitFlash>();
            return root;
        }

        private static GameObject BuildAmmoCrate(Kit kit)
        {
            var root = new GameObject("AmmoCrate");
            FitBox(Prop("AmmoCrate", root.transform, kit));
            root.AddComponent<AmmoCrate>();
            return root;
        }

        private static GameObject BuildBoiler(Kit kit)
        {
            var root = new GameObject("Boiler");
            Prop("Boiler", root.transform, kit).AddComponent<MeshCollider>();

            // Свет перед топкой: топка смотрит по +Z.
            Transform glow = Node("Glow", root.transform, new Vector3(0f, 1f, 1.1f));
            var light = glow.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.15f);
            light.range = 7f;
            light.intensity = 7f;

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
            FitBox(Prop("Barrel", root.transform, kit));
            Node("Item", root.transform, new Vector3(0f, 0.87f, 0f));
            root.AddComponent<ModifierPickup>().data = kit.suppressor;
            return root;
        }

        // ---------- Комната ----------

        private static void BuildRoom(Kit kit, GameObject player, GameObject hud, GameObject target,
            GameObject crate, GameObject boiler, GameObject stand)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.56f, 0.63f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.43f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.35f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Haze;
            RenderSettings.fogDensity = 0.03f;
            // Без неба металлу нечего отражать, он выходит чёрным. Даём ему пасмурное отражение.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = OvercastReflection();

            Transform world = new GameObject("World").transform;
            var sun = Node("Sun", world).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(34f, -40f, 0f);

            Material concrete = kit.materials["Concrete"];
            Material wood = kit.materials["Wood"];
            Box("Floor", world, new Vector3(0f, -0.25f, 10f), new Vector3(24f, 0.5f, 40f), kit.snow, 4f);
            Box("WallLeft", world, new Vector3(-12f, 2f, 10f), new Vector3(0.4f, 4f, 40f), concrete, 4f);
            Box("WallRight", world, new Vector3(12f, 2f, 10f), new Vector3(0.4f, 4f, 40f), concrete, 4f);
            Box("WallBack", world, new Vector3(0f, 2f, -10f), new Vector3(24f, 4f, 0.4f), concrete, 4f);
            Box("WallFront", world, new Vector3(0f, 2f, 30f), new Vector3(24f, 4f, 0.4f), concrete, 4f);

            foreach (string wall in new[] { "WallLeft", "WallRight", "WallBack", "WallFront" })
                world.Find(wall).gameObject.AddComponent<NoClimb>();

            // Лазанье и перелезание: блок 3 м, бортик 0.9 м, ящик 1.3 м.
            Box("ClimbBlock", world, new Vector3(-8f, 1.5f, -4f), new Vector3(3f, 3f, 3f), concrete, 4f);
            Box("VaultFence", world, new Vector3(3f, 0.45f, -4.5f), new Vector3(3f, 0.9f, 0.3f), concrete, 2f);
            Box("VaultBox", world, new Vector3(-3.5f, 0.65f, -5f), new Vector3(1.6f, 1.3f, 1.6f), wood, 1.2f);

            // Проверка движения: шаг, прыжок, присед.
            Box("Step", world, new Vector3(7f, 0.15f, -3f), new Vector3(2f, 0.3f, 2f), concrete, 2f);
            Box("JumpBox", world, new Vector3(7f, 0.4f, 0f), new Vector3(2f, 0.8f, 2f), wood, 1.2f);
            Box("CrouchLeft", world, new Vector3(5.9f, 0.7f, 4f), new Vector3(0.3f, 1.4f, 2.5f), concrete, 2f);
            Box("CrouchRight", world, new Vector3(8.1f, 0.7f, 4f), new Vector3(0.3f, 1.4f, 2.5f), concrete, 2f);
            Box("CrouchRoof", world, new Vector3(7f, 1.5f, 4f), new Vector3(2.5f, 0.2f, 2.5f), wood, 1.2f);

            // Тир: 5, 10 и 20 метров от старта.
            Place(target, world, new Vector3(-1.5f, 0f, 5f), 180f);
            Place(target, world, new Vector3(1.5f, 0f, 10f), 180f);
            Place(target, world, new Vector3(0f, 0f, 20f), 180f);

            Place(crate, world, new Vector3(-2.5f, 0f, 1.5f), 155f);
            Place(boiler, world, new Vector3(-8.5f, 0f, 9f), 135f);

            PlaceStand(stand, world, new Vector3(2f, 0f, 2f), kit, kit.suppressor, "Suppressor", new Vector3(0f, 0.02f, -0.07f));
            PlaceStand(stand, world, new Vector3(3f, 0f, 2f), kit, kit.longMagazine, "LongMagazine", new Vector3(0f, 0.175f, 0.05f));
            PlaceStand(stand, world, new Vector3(4f, 0f, 2f), kit, kit.talcPinch, "TalcTin", Vector3.zero);

            GameObject playerInstance = Place(player, null, Vector3.zero, 0f);
            var view = ((GameObject)PrefabUtility.InstantiatePrefab(hud)).GetComponent<HudView>();
            view.player = playerInstance.GetComponent<PlayerRig>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
        }

        private static Cubemap OvercastReflection()
        {
            const int size = 64;
            string path = Root + "/Materials/OvercastReflection.asset";
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            bool isNew = cube == null;
            if (isNew) cube = new Cubemap(size, TextureFormat.RGBAHalf, true);
            for (int face = 0; face < 6; face++)
            {
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    // Верх светлый, низ снежный, у горизонта тёмная полоса стен.
                    float side = 1f - (y + 0.5f) / size * 2f;
                    float up = face == (int)CubemapFace.PositiveY ? 1f : face == (int)CubemapFace.NegativeY ? -1f : side * 0.7f;
                    float value = up > 0f ? Mathf.Lerp(0.3f, 1.05f, up) : Mathf.Lerp(0.3f, 0.6f, -up);
                    for (int x = 0; x < size; x++) pixels[y * size + x] = new Color(value * 0.94f, value * 0.98f, value * 1.04f);
                }
                cube.SetPixels(pixels, (CubemapFace)face);
            }
            cube.Apply(true);
            if (isNew) AssetDatabase.CreateAsset(cube, path);
            else EditorUtility.SetDirty(cube);
            return cube;
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (parent != null) instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return instance;
        }

        private static void PlaceStand(GameObject prefab, Transform world, Vector3 position, Kit kit,
            ModifierData data, string part, Vector3 offset)
        {
            GameObject instance = Place(prefab, world, position, 0f);
            instance.name = "Stand_" + data.name;
            var pickup = instance.GetComponent<ModifierPickup>();
            pickup.data = data;
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
            Prop(part, instance.transform.Find("Item"), kit).transform.localPosition += offset;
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

            // Метка захвата цели: ромб.
            view.lockMarker = CenterGroup("LockMarker", canvas, center);
            view.lockMarker.sizeDelta = new Vector2(22f, 22f);
            view.lockMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
            for (int i = 0; i < 4; i++)
            {
                RectTransform edge = Panel("Edge" + i, view.lockMarker, new Color(1f, 0.35f, 0.2f));
                bool horizontal = i < 2;
                float end = i % 2;
                edge.anchorMin = horizontal ? new Vector2(0f, end) : new Vector2(end, 0f);
                edge.anchorMax = horizontal ? new Vector2(1f, end) : new Vector2(end, 1f);
                edge.sizeDelta = new Vector2(2f, 2f);
                edge.anchoredPosition = Vector2.zero;
            }
            view.lockMarker.gameObject.SetActive(false);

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
