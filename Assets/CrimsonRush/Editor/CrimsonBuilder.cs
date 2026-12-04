using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace CrimsonRush.EditorTools
{
    /// <summary>Aplica la configuración de importación correcta a todo el arte de Crimson Rush.</summary>
    public class CrimsonArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.Replace('\\', '/').StartsWith(CrimsonBuilder.Art + "/"))
                CrimsonBuilder.Configure((TextureImporter)assetImporter, assetPath);
        }
    }

    /// <summary>
    /// Menú "Crimson Rush": genera animaciones, Animator Controllers, tiles y las escenas de cada nivel
    /// a partir de los sprites recortados y de los archivos de diseño en Levels/*.txt.
    /// </summary>
    public static class CrimsonBuilder
    {
        public const string Root = "Assets/CrimsonRush";
        public const string Art = Root + "/Art";
        const string Gen = Root + "/Generated";
        const string Au = Root + "/Audio";
        static int Rows = 12;   // filas del nivel actual (12 en los niveles 1-3; la Rectoría es más alta)

        // ------------------------------------------------------------------------------ definición de niveles
        class LevelDef
        {
            public string key, levelFile, scenePath, tiles, genTiles, title, objective, victory, constancia, next;
            public string musicLevel, musicBoss, checkpoint, credential;
            public Color bg, farTint, midTint, nearTint, decorTint;
            public string[] floorDecor = new string[0]; public float[] floorDecorH = new float[0];
            public string[] ceilDecor = new string[0];
            public string[] midLayer = new string[0]; public float midY, midMinH, midMaxH, midGap, midGapRand;
            public string[] nearLayer = new string[0]; public float nearY, nearMinH, nearMaxH;
            public float parTime = 360f;
            public string sheet = "falling_sheet";
            public string objLabel, objDone, objOne, objAll, objMissing;
            public int rows = 12;
            public string cage = "cage", door = "door_card";
            public float doorW = 1.4f;
            public bool finalLevel;
            public string ending = "", endingAllRescued = "";
        }

        static readonly LevelDef L1 = new LevelDef
        {
            key = "TICs", levelFile = Root + "/Levels/Nivel1_TICs.txt", scenePath = Root + "/Scenes/Nivel1_TICs.unity",
            tiles = "Tiles", genTiles = "Tiles",
            title = "Nivel 1 · Edificio de TICs", objective = "Restablece la red del campus",
            victory = "¡RED DEL CAMPUS RESTABLECIDA!",
            constancia = "\"Expediente R-01: la Rectora Vipera ordenó cortar la red del campus la noche del apagón...\"",
            next = "Nivel2_DN", musicLevel = "level_tics", musicBoss = "boss_kenji", checkpoint = "terminal", credential = "credential",
            bg = new Color(0.03f, 0.04f, 0.1f), farTint = new Color(.28f, .34f, .55f), midTint = new Color(.2f, .26f, .45f),
            nearTint = new Color(.38f, .45f, .66f), decorTint = new Color(.62f, .68f, .85f),
            floorDecor = new[] { "door_class", "server_tall", "error_pc", "server_b", "broken_pc", "server_box" },
            floorDecorH = new[] { 2.8f, 2.4f, 1.3f, 2.2f, 1.4f, 1.1f },
            ceilDecor = new[] { "pipe_drip", "pipe_drip2", "cable_hang", "pipe_broken" },
            midLayer = new[] { "server_tall", "server_rack", "door_class", "server_a", "server_b", "terminal" },
            midY = 1.5f, midMinH = 2.5f, midMaxH = 4.3f, midGap = 2.2f, midGapRand = 2.5f,
            nearLayer = new[] { "pipe_drip", "pipe_drip2", "cable_hang", "pipe_broken", "neon_ledge" },
            nearY = 10.6f, nearMinH = 1.3f, nearMaxH = 2.3f, parTime = 420f,
        };

        static readonly LevelDef L2 = new LevelDef
        {
            key = "DN", levelFile = Root + "/Levels/Nivel2_DN.txt", scenePath = Root + "/Scenes/Nivel2_DN.unity",
            tiles = "Tiles/DN", genTiles = "Tiles/DN",
            title = "Nivel 2 · Edificio de DN", objective = "Destruye los contratos de venta del campus",
            victory = "¡CONTRATOS DE VENTA ANULADOS!",
            constancia = "\"Expediente R-02: Vipera compró el título de Rectora con los fondos de becas. Haena firmó el recibo.\"",
            next = "Nivel3_Quimica", musicLevel = "level_dn", musicBoss = "boss_haena", checkpoint = "DN/panel_dn", credential = "DN/card_id",
            bg = new Color(0.16f, 0.12f, 0.1f), farTint = new Color(.78f, .7f, .62f), midTint = new Color(.92f, .9f, .86f),
            nearTint = new Color(.42f, .34f, .3f), decorTint = new Color(.9f, .88f, .84f),
            floorDecor = new[] { "DN/plant", "DN/filing_cabinet", "DN/desk_exec", "DN/paper_stack", "DN/trash", "DN/rope_barrier", "DN/plant_small", "DN/sign_dn_gold" },
            floorDecorH = new[] { 1.7f, 1.8f, 1.6f, 1.1f, .9f, 1f, .8f, 1.3f },
            midLayer = new[] { "DN/window_hills", "DN/window_tower", "DN/window_hills", "DN/window_dark_tower" },
            midY = 3.4f, midMinH = 4.4f, midMaxH = 4.6f, midGap = 5f, midGapRand = .6f,
            nearLayer = new[] { "DN/desk_dark", "DN/desk_wood", "DN/plant", "DN/filing_cabinet2", "DN/chair_office", "DN/lamp" },
            nearY = 1.4f, nearMinH = 1.2f, nearMaxH = 2f, parTime = 360f,
        };

        static readonly LevelDef L3 = new LevelDef
        {
            key = "QU", levelFile = Root + "/Levels/Nivel3_Quimica.txt", scenePath = Root + "/Scenes/Nivel3_Quimica.unity",
            tiles = "Tiles/QU", genTiles = "Tiles/QU",
            title = "Nivel 3 · Edificio de Química", objective = "Detén la fuga de gas y vence a Warningbug",
            victory = "¡FUGA DE GAS CONTROLADA!",
            constancia = "\"Expediente R-03: Warningbug era una alumna de Química. Vipera la usó en un experimento para vender la patente.\"",
            next = "Nivel4_Rectoria", musicLevel = "level_qu", musicBoss = "boss_warningbug", checkpoint = "terminal", credential = "credential",
            bg = new Color(0.07f, 0.05f, 0.09f), farTint = new Color(.55f, .62f, .55f), midTint = new Color(.8f, .85f, .8f),
            nearTint = new Color(.32f, .28f, .38f), decorTint = new Color(.85f, .92f, .85f),
            floorDecor = new[] { "QU/table_dark", "QU/tank", "QU/sink", "QU/flask_set", "QU/tube_rack", "QU/flasks_coil", "QU/tank_big", "QU/table_metal" },
            floorDecorH = new[] { 1.5f, 1.9f, 1.6f, 1.2f, 1f, 1.3f, 2.8f, 1.4f },
            ceilDecor = new[] { "QU/pipe", "QU/pipe_drip_a", "QU/pipe_crack", "QU/pipe_leak" },
            midLayer = new[] { "QU/board_formula", "QU/window_a", "QU/window_b", "QU/board_formula2", "QU/window_c" },
            midY = 4f, midMinH = 3f, midMaxH = 3.4f, midGap = 4.5f, midGapRand = 1.2f,
            nearLayer = new[] { "QU/table_dark", "QU/tank_big", "QU/tube_stand", "QU/flask_stand", "QU/table_drawers" },
            nearY = 1.4f, nearMinH = 1.3f, nearMaxH = 2.4f, parTime = 400f, sheet = "QU/falling_panel",
            objLabel = "VÁLVULAS", objDone = "¡FUGA CONTROLADA!", objOne = "Válvula cerrada",
            objAll = "¡Todas las válvulas cerradas! La compuerta de seguridad se abre", objMissing = "válvulas por cerrar",
        };

        static readonly LevelDef L4 = new LevelDef
        {
            key = "RE", levelFile = Root + "/Levels/Nivel4_Rectoria.txt", scenePath = Root + "/Scenes/Nivel4_Rectoria.unity",
            tiles = "Tiles/RE", genTiles = "Tiles/RE", rows = 52,
            title = "Nivel 4 · Rectoría", objective = "Sube a la cima, vence a la Rectora Vipera y escapa de la torre",
            victory = "¡LA UNIVERSIDAD ES DE LOS ESTUDIANTES!",
            constancia = "\"Expediente R-04: el Consejo Universitario nunca firmó el nombramiento. Vipera jamás fue Rectora: compró la silla.\"",
            next = "Nivel1_TICs", musicLevel = "level_re", musicBoss = "boss_vipera", checkpoint = "RE/globe_a", credential = "RE/card_id",
            cage = "RE/cage", door = "RE/door_a", doorW = 2f, sheet = "RE/chandelier_fall",
            bg = new Color(0.09f, 0.03f, 0.05f), farTint = new Color(.55f, .36f, .4f), midTint = new Color(.8f, .66f, .66f),
            nearTint = new Color(.3f, .16f, .2f), decorTint = new Color(.95f, .9f, .86f),
            floorDecor = new[] { "RE/bookshelf_a", "RE/pillar_a", "RE/statue_jackal", "RE/bookshelf_b", "RE/pillar_lion_a", "RE/globe_b",
                                 "RE/bags_pile", "RE/statue_anubis", "RE/bookshelf_c", "RE/pillar_c", "RE/money_bag_big", "RE/bust" },
            floorDecorH = new[] { 2.6f, 3.2f, 2.3f, 2.6f, 3.2f, 1.1f, .8f, 2.4f, 2.6f, 3.2f, 1f, .9f },
            ceilDecor = new[] { "RE/chandelier_a", "RE/chandelier_b", "RE/chandelier_c" },
            midLayer = new[] { "RE/window_a", "RE/panel_a", "RE/window_b", "RE/panel_b", "RE/window_c", "RE/door_b", "RE/window_d", "RE/panel_c" },
            midY = 3.2f, midMinH = 3.6f, midMaxH = 4.2f, midGap = 3.6f, midGapRand = 1.2f,
            nearLayer = new[] { "RE/pillar_b", "RE/bookshelf_d", "RE/pillar_lion_b", "RE/statue_anubis", "RE/pillar_d", "RE/stairs_side" },
            nearY = 1.4f, nearMinH = 2.2f, nearMaxH = 3.4f, parTime = 600f,
            finalLevel = true,
            ending = "La torre de Rectoría cayó, pero el campus sigue en pie. Los fondos de becas vuelven a los estudiantes " +
                     "y ningún edificio será demolido.\nCrimson nunca había usado su velocidad para algo importante… hasta hoy.\n" +
                     "«La universidad no se vende. Se recupera a toda velocidad.»",
            endingAllRescued = "FINAL EXTRA · Rescataste a todos tus compañeros: el campus entero te espera abajo de la torre coreando tu nombre. ¡CRIMSON! ¡CRIMSON!",
        };

        static readonly LevelDef[] AllLevels = { L1, L2, L3, L4 };
        static LevelDef cur = L1;

        // ------------------------------------------------------------------------------ menú
        [MenuItem("Crimson Rush/Construir TODO (Niveles 1 a 4)", priority = 0)]
        public static void BuildAll() => Build(AllLevels);

        [MenuItem("Crimson Rush/Construir sólo Nivel 1", priority = 1)]
        public static void BuildL1() => Build(new[] { L1 });

        [MenuItem("Crimson Rush/Construir sólo Nivel 2", priority = 2)]
        public static void BuildL2() => Build(new[] { L2 });

        [MenuItem("Crimson Rush/Construir sólo Nivel 3", priority = 3)]
        public static void BuildL3() => Build(new[] { L3 });

        [MenuItem("Crimson Rush/Construir sólo Nivel 4 (Rectoría · jefa final)", priority = 4)]
        public static void BuildL4() => Build(new[] { L4 });

        static void Build(LevelDef[] defs)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EditorUtility.DisplayProgressBar("Crimson Rush", "Capas…", 0.05f); EnsureLayers();
                EditorUtility.DisplayProgressBar("Crimson Rush", "Importando sprites…", 0.15f); ImportArt();
                EditorUtility.DisplayProgressBar("Crimson Rush", "Animaciones…", 0.4f); BuildAnimations();
                for (int i = 0; i < defs.Length; i++)
                {
                    cur = defs[i];
                    EditorUtility.DisplayProgressBar("Crimson Rush", $"Construyendo {cur.title}…", 0.5f + 0.45f * i / defs.Length);
                    BuildTiles();
                    BuildLevel();
                }
                UpdateBuildSettings();
                EditorSceneManager.OpenScene(defs[0].scenePath);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void UpdateBuildSettings()
        {
            var levelPaths = AllLevels.Select(d => d.scenePath).Where(File.Exists).ToList();
            var others = EditorBuildSettings.scenes.Where(s => !levelPaths.Contains(s.path));
            EditorBuildSettings.scenes = levelPaths.Select(p => new EditorBuildSettingsScene(p, true)).Concat(others).ToArray();
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------------------ capas
        static void EnsureLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            foreach (var n in new[] { "Ground", "Player", "Enemy" })
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).stringValue == n) exists = true;
                if (exists) continue;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    var p = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = n; break; }
                }
            }
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------------------ importación
        static readonly HashSet<string> TopPivot = new HashSet<string> { "cable_spark", "cable_hang", "pipe_drip", "pipe_drip2", "pipe_broken", "ceiling_sheet",
            "chandelier_a", "chandelier_b", "chandelier_c", "camera" };
        static readonly HashSet<string> CenterPivot = new HashSet<string> {
            "falling_sheet", "wifi_wave", "feather", "feather_blade", "coffee", "credential", "constancia", "chip", "debris", "debris2", "shadow", "router_wave",
            "folder", "paper_fly", "paper_loose", "debris_tile", "debris_wood", "card_id", "haena_folder",
            "acid_blob", "bomb", "gas_purple", "gas_green_up", "gas_pink", "gas_green", "gas_purple_angry", "gas_green_broken", "glass",
            "vipera_sack", "vipera_sack_spin", "vipera_coin", "torreta_coinburst", "coin", "coin2", "chandelier_fall", "card_id", "card_id2", "card_small" };

        public static void Configure(TextureImporter imp, string path)
        {
            path = path.Replace('\\', '/');
            string file = Path.GetFileNameWithoutExtension(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            float ppu = 100f; Vector2 pivot = new Vector2(.5f, .5f);
            if (path.Contains("/Characters/")) { ppu = 115f; pivot = CenterPivot.Contains(file) || file.StartsWith("dron_") ? new Vector2(.5f, .5f) : new Vector2(.5f, 0f); }
            else if (path.Contains("/Tiles/"))
            {
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);
                ppu = Mathf.Max(1, w); // cada tile mide exactamente 1 unidad de ancho
                if (file == "tile_wall_back") imp.wrapMode = TextureWrapMode.Repeat;
            }
            else if (path.Contains("/Props/"))
            {
                ppu = 145f;
                pivot = TopPivot.Contains(file) ? new Vector2(.5f, 1f) : CenterPivot.Contains(file) ? new Vector2(.5f, .5f) : new Vector2(.5f, 0f);
            }
            imp.spritePixelsPerUnit = ppu;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteExtrude = 1;
            imp.SetTextureSettings(s);
        }

        static void ImportArt()
        {
            var paths = Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToList();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in paths)
                {
                    if (AssetImporter.GetAtPath(p) is TextureImporter imp) { Configure(imp, p); imp.SaveAndReimport(); }
                    else AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }

        static Sprite S(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}.png");
            if (!s) Debug.LogWarning($"[Crimson Rush] Falta sprite: {rel}");
            return s;
        }
        static Sprite Prop(string n) => S("Props/" + n);
        static Sprite Tl(string n) => S(cur.tiles + "/" + n);

        // ------------------------------------------------------------------------------ animaciones
        struct Clip { public string state; public Sprite[] frames; public float fps; public bool loop; }

        static Sprite[] F(string who, string anim, params int[] idx)
        {
            string folder = char.ToUpper(who[0]) + who.Substring(1);
            return idx.Select(i => S($"Characters/{folder}/{who}_{anim}_{i:00}")).Where(s => s).ToArray();
        }
        static int[] R(int a, int b) => Enumerable.Range(a, b - a + 1).ToArray();
        static Sprite[] Cat(params Sprite[][] arr) => arr.SelectMany(x => x).ToArray();
        static Clip C(string st, Sprite[] f, float fps, bool loop) => new Clip { state = st, frames = f, fps = fps, loop = loop };

        static readonly Dictionary<string, AnimatorController> controllers = new Dictionary<string, AnimatorController>();

        static void BuildAnimations()
        {
            controllers["crimson"] = MakeController("Crimson", new[] {
                C("idle", F("crimson", "idle", R(0, 9)), 8, true),
                C("run", F("crimson", "run", R(0, 7)), 14, true),
                C("jump", F("crimson", "jump", 0, 1), 10, false),
                C("fall", F("crimson", "jump", 2), 1, true),
                C("doublejump", F("crimson", "jump", 3), 1, true),
                C("slide", F("crimson", "slide", R(0, 3)), 12, false),
                C("dash", F("crimson", "dash", R(0, 2)), 18, true),
                C("kick", F("crimson", "kick", R(0, 3)), 16, false),
                C("hurt", F("crimson", "jump", 0), 1, true),
                C("zipline", F("crimson", "jump", 2), 1, true),
                C("chair", F("crimson", "slide", 1), 1, true),
            });
            controllers["virus"] = MakeController("Virus", new[] {
                C("walk", Cat(F("virus", "walk", R(0, 5)), F("virus", "walkb", R(0, 3))), 12, true),
                C("idle", F("virus", "shake", R(0, 4)), 8, true),
                C("hurt", F("virus", "hurt", R(0, 3)), 10, false),
                C("split", F("virus", "split", R(0, 4)), 14, false),
            });
            controllers["kenji"] = MakeController("Kenji", new[] {
                C("idle", F("kenji", "idle", 0, 1), 3, true),
                C("stance", F("kenji", "idle", R(2, 4)), 6, true),
                C("run", F("kenji", "tele", 0), 1, true),
                C("windup", F("kenji", "slash", 0), 1, true),
                C("slash", Cat(F("kenji", "slash", R(1, 4)), F("kenji", "slash2", 0, 1)), 22, false),
                C("tele", F("kenji", "tele", R(0, 3)), 12, false),
                C("appear", Cat(F("kenji", "tele", 3, 2), F("kenji", "tele", 4)), 10, false),
                C("exposed", F("kenji", "tele", 4), 1, true),
                C("summon", F("kenji", "clone", 0), 1, true),
            });
            controllers["sello"] = MakeController("Sello", new[] {
                C("fly", F("sello", "fly", R(0, 5)), 12, true),
                C("dive", F("sello", "dive", R(0, 2)), 12, false),
                C("stuck", F("sello", "dive", 3, 4), 6, true),
            });
            controllers["guardia"] = MakeController("Guardia", new[] {
                C("walk", Cat(F("guardia", "walk", R(0, 5)), F("guardia", "walkb", R(0, 5))), 10, true),
                C("idle", F("guardia", "atk", 5), 1, true),
                C("alert", F("guardia", "atkb", 5), 1, true),
                C("charge", Cat(F("guardia", "atk", R(0, 4)), F("guardia", "atkb", R(0, 4))), 14, true),
            });
            controllers["haena"] = MakeController("Haena", new[] {
                C("desk", F("haena", "desk", 1, 3), 2, true),
                C("idle", F("haena", "desk", 4, 5), 3, true),
                C("walk", F("haena", "desk", 4, 5), 6, true),
                C("throw", F("haena", "throw", R(0, 4)), 14, false),
                C("laugh", F("haena", "laugh", R(3, 5)), 8, true),
                C("whip", F("haena", "whip", 0, 1, 2, 4, 5), 14, false),
            });
            controllers["matraz"] = MakeController("Matraz", new[] {
                C("run", F("matraz", "run", R(0, 5)), 12, true),
                C("fuse", F("matraz", "fuse", R(0, 4)), 10, true),
                C("boom", F("matraz", "boom", R(0, 5)), 14, false),
            });
            controllers["warningbug"] = MakeController("Warningbug", new[] {
                C("idle", F("warningbug", "idle", R(0, 5)), 6, true),
                C("aim", F("warningbug", "shoot", 0, 1), 6, true),
                C("shoot", Cat(F("warningbug", "shootb", 0, 1), F("warningbug", "shootc", 0)), 12, false),
                C("cool", Cat(F("warningbug", "shootc", 1), F("warningbug", "cool", R(0, 5))), 6, true),
                C("fly", Cat(F("warningbug", "fly", 0, 3), F("warningbug", "flyb", 0)), 12, true),
                C("drop", F("warningbug", "fly", 1), 1, true),
            });
            controllers["vipera"] = MakeController("Vipera", new[] {
                C("idle", F("vipera", "idle", 0, 1, 2, 3, 4, 3, 2, 1), 7, true),
                C("slither", F("vipera", "slither", R(0, 3)), 10, true),
                C("throw", F("vipera", "throw", 0, 1), 7, false),
                C("rain", F("vipera", "rain", R(0, 5)), 9, false),
                C("bite", F("vipera", "bite", 1, 3), 8, true),
                C("spit", F("vipera", "bite", 0, 2), 8, true),
                C("hurt", F("vipera", "hurt", R(0, 3)), 10, false),
                C("dizzy", F("vipera", "defeat", 1), 1, true),
                C("defeat", F("vipera", "defeat", 0), 1, true),
            });
            AssetDatabase.SaveAssets();
        }

        static AnimatorController MakeController(string name, Clip[] clips)
        {
            string dir = $"{Gen}/Anim/{name}";
            Directory.CreateDirectory(dir);
            string ctrlPath = $"{Gen}/Anim/{name}.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            bool first = true;
            foreach (var c in clips)
            {
                if (c.frames.Length == 0) { Debug.LogWarning($"[Crimson Rush] {name}/{c.state} sin frames"); continue; }
                string clipPath = $"{dir}/{name}_{c.state}.anim";
                AssetDatabase.DeleteAsset(clipPath);
                var clip = new AnimationClip { frameRate = c.fps };
                var keys = new List<ObjectReferenceKeyframe>();
                for (int i = 0; i < c.frames.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / c.fps, value = c.frames[i] });
                // último fotograma repetido para que el clip dure lo que debe
                keys.Add(new ObjectReferenceKeyframe { time = c.frames.Length / c.fps - 0.0001f, value = c.frames[c.frames.Length - 1] });
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
                var set = AnimationUtility.GetAnimationClipSettings(clip);
                set.loopTime = c.loop;
                AnimationUtility.SetAnimationClipSettings(clip, set);
                AssetDatabase.CreateAsset(clip, clipPath);
                var st = sm.AddState(c.state);
                st.motion = clip;
                if (first) { sm.defaultState = st; first = false; }
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static AnimatorController Ctrl(string key, string name)
        {
            if (controllers.TryGetValue(key, out var c) && c) return c;
            c = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Gen}/Anim/{name}.controller");
            if (!c) { BuildAnimations(); c = controllers[key]; }
            return c;
        }

        // ------------------------------------------------------------------------------ tiles
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();

        static void BuildTiles()
        {
            tiles.Clear();
            string dir = $"{Gen}/{cur.genTiles}";
            Directory.CreateDirectory(dir);
            foreach (var n in new[] { "tile_ground_top", "tile_ground_fill", "tile_ground_fill2", "tile_ground_crack", "tile_ground_brick", "tile_ceiling", "tile_platform", "tile_marble" })
            {
                if (!File.Exists($"{Art}/{cur.tiles}/{n}.png")) continue;
                string p = $"{dir}/{n}.asset";
                var t = AssetDatabase.LoadAssetAtPath<Tile>(p);
                if (!t) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, p); }
                t.sprite = Tl(n);
                t.colliderType = Tile.ColliderType.Grid;
                EditorUtility.SetDirty(t);
                tiles[n] = t;
            }
            if (!tiles.ContainsKey("tile_marble")) tiles["tile_marble"] = tiles["tile_ground_top"];
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------------------ materiales
        static PhysicsMaterial2D noFriction;
        static Material lineMat;
        static void BuildMaterials()
        {
            Directory.CreateDirectory(Gen);
            string pm = $"{Gen}/SinFriccion.physicsMaterial2D";
            noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(pm);
            if (!noFriction) { noFriction = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f }; AssetDatabase.CreateAsset(noFriction, pm); }
            string lm = $"{Gen}/Linea.mat";
            lineMat = AssetDatabase.LoadAssetAtPath<Material>(lm);
            if (!lineMat) { lineMat = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(lineMat, lm); }
        }

        // ------------------------------------------------------------------------------ nivel
        class Level
        {
            public List<string> hints = new List<string>();
            public List<(int x0, int w)> zones = new List<(int, int)>();
            public char[,] map; public int width;
            public char At(int x, int row) => x < 0 || x >= width || row < 0 || row >= Rows ? ' ' : map[x, row];
            public bool Solid(int x, int row) { char c = At(x, row); return c == '#' || c == '^' || c == 'M'; }
            public int Zone(int x) { for (int i = 0; i < zones.Count; i++) if (x >= zones[i].x0 && x < zones[i].x0 + zones[i].w) return i; return 0; }
        }

        static Level Parse()
        {
            Rows = cur.rows;
            var lines = File.ReadAllLines(cur.levelFile);
            var lv = new Level();
            var blocks = new List<string[]>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("@@"))
                {
                    var b = new string[Rows];
                    for (int r = 0; r < Rows; r++) b[r] = i + 1 + r < lines.Length ? lines[i + 1 + r].TrimEnd('\r') : "";
                    blocks.Add(b); i += Rows; continue;
                }
                if (blocks.Count == 0 && lines[i].StartsWith("hint:")) lv.hints.Add(lines[i].Substring(5).Trim());
            }
            int x0 = 0;
            foreach (var b in blocks) { int w = b.Max(l => l.Length); lv.zones.Add((x0, w)); x0 += w; }
            lv.width = x0;
            lv.map = new char[lv.width, Rows];
            for (int z = 0; z < blocks.Count; z++)
                for (int r = 0; r < Rows; r++)
                    for (int x = 0; x < lv.zones[z].w; x++)
                        lv.map[lv.zones[z].x0 + x, r] = x < blocks[z][r].Length ? blocks[z][r][x] : ' ';
            return lv;
        }

        static float Bottom(int row) => Rows - 1 - row;               // y inferior de la celda
        static Vector2 Cell(int x, int row) => new Vector2(x + .5f, Bottom(row)); // centro-x, base-y

        static int L(string n) { int l = LayerMask.NameToLayer(n); return l < 0 ? 0 : l; }
        const int IgnoreRaycast = 2;

        static AudioClip Music(string n) => string.IsNullOrEmpty(n) ? null : AssetDatabase.LoadAssetAtPath<AudioClip>($"{Au}/Music/{n}.wav");

        static void BuildLevel()
        {
            BuildMaterials();
            if (tiles.Count == 0) BuildTiles();
            var lv = Parse();
            bool tall = Rows != 12;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int lGround = L("Ground"), lPlayer = L("Player"), lEnemy = L("Enemy");

            // --- cámara y luz
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = cur.bg;
            camGo.transform.position = new Vector3(11f, 6f, -10f);
            var follow = camGo.AddComponent<CameraFollow>();
            follow.minBounds = new Vector2(10.7f, 6f); follow.maxBounds = new Vector2(lv.width - 10.7f, Rows - 6f);

            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.levelName = cur.title; gm.objective = cur.objective; gm.victoryTitle = cur.victory;
            gm.constanciaText = cur.constancia; gm.nextScene = cur.next; gm.parTime = cur.parTime;
            gm.finalLevel = cur.finalLevel; gm.endingText = cur.ending; gm.endingAllRescued = cur.endingAllRescued;
            gm.killY = -4f;
            gm.totalStudents = Count(lv, 'J');
            gm.totalContracts = Count(lv, 'O') + Count(lv, 'o');
            if (!string.IsNullOrEmpty(cur.objLabel))
            {
                gm.objectiveLabel = cur.objLabel; gm.objectiveDone = cur.objDone; gm.objectiveOne = cur.objOne;
                gm.objectiveAll = cur.objAll; gm.objectiveMissing = cur.objMissing;
            }

            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<HUD>();
            hud.heart = S("UI/heart"); hud.heartEmpty = S("UI/heart_empty");
            hud.credential = Prop(cur.credential); hud.cage = Prop(cur.cage); hud.constancia = Prop("constancia"); hud.feather = Prop("feather");

            // --- audio
            camGo.AddComponent<AudioListener>();
            var am = new GameObject("AudioManager").AddComponent<AudioManager>();
            am.levelMusic = Music(cur.musicLevel);
            am.bossMusic = Music(cur.musicBoss);
            am.victoryMusic = Music("victory");
            am.sfx = Directory.Exists($"{Au}/SFX")
                ? Directory.GetFiles($"{Au}/SFX", "*.wav").Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'))).Where(c => c).ToArray()
                : new AudioClip[0];
            if (!am.levelMusic) Debug.LogWarning($"[Crimson Rush] No se encontró la música '{cur.musicLevel}' en {Au}/Music");

            // --- tilemaps
            var gridGo = new GameObject("Grid"); gridGo.AddComponent<Grid>();
            var solids = MakeTilemap("Solidos", gridGo.transform, 0, lGround);
            var plats = MakeTilemap("Plataformas", gridGo.transform, 1, lGround);
            var marble = MakeTilemap("Marmol", gridGo.transform, 0, lGround);
            bool anyMarble = false;

            for (int x = 0; x < lv.width; x++)
                for (int r = 0; r < Rows; r++)
                {
                    char c = lv.At(x, r);
                    var cell = new Vector3Int(x, (int)Bottom(r), 0);
                    if (c == '#')
                    {
                        string t = !lv.Solid(x, r - 1) ? "tile_ground_top" : PickFill(x, r);
                        solids.SetTile(cell, tiles[t]);
                    }
                    else if (c == '^') solids.SetTile(cell, tiles[!lv.Solid(x, r + 1) && r + 1 < Rows ? "tile_ceiling" : PickFill(x, r)]);
                    else if (c == '-') plats.SetTile(cell, tiles["tile_platform"]);
                    else if (c == 'M') { marble.SetTile(cell, tiles["tile_marble"]); anyMarble = true; }
                }
            // pared invisible a la izquierda
            for (int r = 0; r < Rows; r++) solids.SetTile(new Vector3Int(-1, (int)Bottom(r), 0), tiles[PickFill(-1, r)]);

            // Colisionadores DESPUÉS de pintar los tiles (sin CompositeCollider2D: se guardaba vacío).
            var col = solids.gameObject.AddComponent<TilemapCollider2D>();
            col.sharedMaterial = noFriction;
            col.ProcessTilemapChanges();
            solids.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            var pcol = plats.gameObject.AddComponent<TilemapCollider2D>();
            pcol.usedByEffector = true;
            pcol.ProcessTilemapChanges();
            var eff = plats.gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true; eff.surfaceArc = 160f; eff.useSideFriction = false;
            plats.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            if (anyMarble)
            {
                var mcol = marble.gameObject.AddComponent<TilemapCollider2D>();
                mcol.sharedMaterial = noFriction;
                mcol.ProcessTilemapChanges();
                marble.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
                marble.gameObject.AddComponent<SlipperySurface>();
            }
            else Object.DestroyImmediate(marble.gameObject);

            // --- contenedores
            Transform props = new GameObject("Objetos").transform;
            Transform hazards = new GameObject("Obstaculos").transform;
            Transform enemies = new GameObject("Enemigos").transform;
            Transform pickups = new GameObject("Recolectables").transform;
            Transform tutorial = new GameObject("Tutorial").transform;
            Transform deco = new GameObject("Decoracion").transform;

            int hintIdx = 0;
            var zipStarts = new List<Vector2>();
            var zipEnds = new List<Vector2>();
            int waveIdx = 0;
            Vector2 spawn = new Vector2(2.5f, 2f);
            int arenaX = -1, arenaRow = 9;
            Vector2 bossPos = Vector2.zero; char bossChar = '\0';
            // Nivel 4: ruta de Vipera, derrumbe, barreras y salida
            var perches = new List<Vector2>();
            Vector2 roofStart = Vector2.zero, roofEnd = Vector2.zero, cp2 = Vector2.zero, cp3 = Vector2.zero, collapseAt = Vector2.zero;
            int roofEndX = -1, roofEndRow = 0;
            bool hasCollapse = false;

            for (int x = 0; x < lv.width; x++)
                for (int r = 0; r < Rows; r++)
                    if (lv.At(x, r) == 'E') { arenaX = x; arenaRow = r; }

            BuildGas(lv, hazards, 'Q', GasZone.Kind.Slow);
            BuildGas(lv, hazards, 'I', GasZone.Kind.Invert);

            for (int x = 0; x < lv.width; x++)
                for (int r = 0; r < Rows; r++)
                {
                    char c = lv.At(x, r);
                    Vector2 p = Cell(x, r);
                    int zone = lv.Zone(x);
                    switch (c)
                    {
                        case '@': spawn = p; break;
                        case 'H':
                        {
                            var go = Obj($"Pista_{hintIdx + 1}", tutorial, new Vector2(p.x, tall ? p.y + 4f : 6f), IgnoreRaycast);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(5f, 10f);
                            var h = go.AddComponent<TutorialHint>();
                            h.text = hintIdx < lv.hints.Count ? lv.hints[hintIdx] : "";
                            hintIdx++;
                            break;
                        }
                        case 'f':
                        {
                            var go = MakePickup(pickups, "PlumaCarmesi", p + Vector2.up * .5f, Prop("feather"), .9f, Pickup.Kind.CrimsonFeather);
                            if (arenaX >= 0 && x > arenaX) go.GetComponent<Pickup>().respawnTime = 6f; // plumas infinitas en la arena
                            break;
                        }
                        case 'c': MakePickup(pickups, "Cafe", p + Vector2.up * .5f, Prop("coffee"), .75f, Pickup.Kind.Coffee); break;
                        case 'C': MakePickup(pickups, "Credencial", p + Vector2.up * .5f, Prop(cur.credential), .8f, Pickup.Kind.Credential); break;
                        case 'N': MakePickup(pickups, "Constancia", p + Vector2.up * .5f, Prop("constancia"), .8f, Pickup.Kind.Constancia); break;
                        case 'J':
                        {
                            var go = Obj("JaulaEstudiante", props, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop(cur.cage), 6, Vector2.zero); FitHeight(sr, 1.7f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.3f, 1.7f); box.offset = new Vector2(0, .85f);
                            var cg = go.AddComponent<StudentCage>(); cg.requiresDash = false; cg.hp = 2; cg.debris = Prop("debris2");
                            break;
                        }
                        case 'B':
                        {
                            var go = Obj("ParedAgrietada", props, p, lGround);
                            for (int i = 0; i < 3; i++)
                            {
                                var sr = Spr(go.transform, Prop(i == 1 ? "wall_breakable" : "wall_breakable2"), 3, new Vector2(0, i));
                                FitSize(sr, 1.02f, 1.02f);
                                if (cur != L1) sr.color = new Color(.95f, .85f, .7f);
                            }
                            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 3f); box.offset = new Vector2(0, 1.5f);
                            box.sharedMaterial = noFriction;
                            var br = go.AddComponent<Breakable>(); br.debris = Prop("debris"); br.requiresDash = true;
                            if (r <= 4) br.message = "¡Un cuarto secreto!";
                            break;
                        }
                        case 'S':
                        {
                            var go = Obj("ServidorPlataforma", props, p, lGround);
                            var sr = Spr(go.transform, Prop("server_a"), 4, Vector2.zero); FitHeight(sr, 2f);
                            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(Mathf.Min(1.4f, sr.bounds.size.x * .85f), 2f); box.offset = new Vector2(0, 1f);
                            box.sharedMaterial = noFriction;
                            break;
                        }
                        case 'X':
                        {
                            var go = Obj("ServidorExplosivo", hazards, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("server_rack"), 4, Vector2.zero); FitHeight(sr, 2.2f);
                            var ex = go.AddComponent<ExplosiveServer>();
                            ex.sprite = sr; ex.normalSprite = Prop("server_rack"); ex.overheatSprite = Prop("server_hot"); ex.debris = Prop("debris2");
                            break;
                        }
                        case 'W':
                        {
                            var go = Obj("OndaWiFi", hazards, p, IgnoreRaycast);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(.8f, 4.2f); box.offset = new Vector2(0, 2.1f);
                            var w = go.AddComponent<WifiWave>(); w.zone = zone; w.timeOffset = (waveIdx++ % 3) * .45f;
                            var v0 = Spr(go.transform, Prop("router_wave"), 7, new Vector2(0, .6f)); FitHeight(v0, 1.2f);
                            var v1 = Spr(go.transform, Prop("wifi_wave"), 7, new Vector2(0, 1.9f)); FitHeight(v1, 1.3f);
                            var v2 = Spr(go.transform, Prop("wifi_wave"), 7, new Vector2(0, 3.2f)); FitHeight(v2, 1.3f);
                            w.visuals = new[] { v0, v1, v2 };
                            break;
                        }
                        case 'P':
                        {
                            var go = Obj("InterruptorEnergia", hazards, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("switch"), 6, Vector2.zero); FitHeight(sr, 1.1f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1f, 1.6f); box.offset = new Vector2(0, .8f);
                            var sw = go.AddComponent<PowerSwitch>(); sw.zone = zone; sw.sprite = sr;
                            break;
                        }
                        case 'K':
                        {
                            float tip = Bottom(r), top = CeilY(lv, x, r);
                            var go = Obj("CableChispas", hazards, new Vector2(p.x, tip), IgnoreRaycast);
                            var lr = new GameObject("cable").AddComponent<LineRenderer>();
                            lr.transform.SetParent(go.transform, false);
                            lr.useWorldSpace = false; lr.positionCount = 2;
                            lr.SetPosition(0, new Vector3(0, top - tip, 0)); lr.SetPosition(1, new Vector3(0, .9f, 0));
                            lr.widthMultiplier = .14f; lr.sharedMaterial = lineMat; lr.startColor = lr.endColor = new Color(.1f, .12f, .2f); lr.sortingOrder = 5;
                            var sr = Spr(go.transform, Prop("cable_spark"), 6, new Vector2(0, 1.1f)); FitHeight(sr, 1.3f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true;
                            float len = top - tip + .2f; box.size = new Vector2(.4f, len); box.offset = new Vector2(0, len * .5f - .2f);
                            go.AddComponent<SparkCable>().sprite = sr;
                            break;
                        }
                        case 'F':
                        {
                            var go = Obj(cur == L4 ? "Candelabro" : "LaminaTecho", hazards, new Vector2(p.x, CeilY(lv, x, r) - .7f), IgnoreRaycast);
                            var sh = go.AddComponent<FallingSheet>();
                            sh.sheet = Spr(go.transform, Prop(cur.sheet), 9, Vector2.zero); FitHeight(sh.sheet, 1.3f);
                            sh.shadow = Spr(go.transform, Prop("shadow"), 1, Vector2.zero);
                            sh.groundY = GroundBelow(lv, x, r);
                            sh.debris = Prop("debris2");
                            break;
                        }
                        case 'Z': zipStarts.Add(new Vector2(p.x, p.y + .5f)); break;
                        case 'z': zipEnds.Add(new Vector2(p.x, p.y + .5f)); break;
                        case 'D':
                        {
                            var go = Obj("PuertaLector", props, p, lGround);
                            var sr = Spr(go.transform, Prop(cur.door), 4, Vector2.zero); FitSize(sr, cur.doorW, 3f);
                            var lamp = MakeLamp(go.transform, new Vector2(.42f, 1.45f));
                            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 3f); box.offset = new Vector2(0, 1.5f); box.sharedMaterial = noFriction;
                            var d = go.AddComponent<KeycardDoor>(); d.solid = box; d.sprite = sr; d.lamp = lamp;
                            break;
                        }
                        case 'R':
                        {
                            var go = Obj("PuntoControl", props, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop(cur.checkpoint), 3, Vector2.zero); FitHeight(sr, 1.6f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.5f, 4f); box.offset = new Vector2(0, 2f);
                            go.AddComponent<Checkpoint>().screen = sr;
                            break;
                        }
                        // ---------------------------------------------------- Nivel 2 · DN
                        case 'O':
                        {
                            var go = Obj("PilaContratos", props, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("DN/contracts_pile"), 5, Vector2.zero); FitHeight(sr, 1.8f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true;
                            box.size = new Vector2(Mathf.Max(1.2f, sr.bounds.size.x * .8f), 1.8f); box.offset = new Vector2(0, .9f);
                            var cp = go.AddComponent<ContractPile>(); cp.sprite = sr; cp.paper = Prop("DN/paper_fly");
                            break;
                        }
                        case 'G':
                        {
                            var go = Obj("CompuertaArchivo", props, p, lGround);
                            var sr = Spr(go.transform, Tl("tile_ground_brick"), 4, new Vector2(0, 1.5f));
                            sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(1f, 3f); sr.color = new Color(1f, .9f, .7f);
                            var sign = Spr(sr.transform, Prop("DN/contract_stack"), 5, new Vector2(0, -.2f)); FitHeight(sign, .8f);
                            var lamp = MakeLamp(go.transform, new Vector2(0f, 2.5f));
                            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 3f); box.offset = new Vector2(0, 1.5f); box.sharedMaterial = noFriction;
                            var g = go.AddComponent<ContractGate>(); g.solid = box; g.sprite = sr; g.lamp = lamp;
                            break;
                        }
                        case 'V':
                        {
                            var go = Obj("SillaEjecutiva", props, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("DN/chair_exec"), 6, Vector2.zero); FitHeight(sr, 1.5f);
                            go.AddComponent<ExecutiveChair>().sprite = sr;
                            break;
                        }
                        case 'T':
                        {
                            var go = Obj("Trituradora", hazards, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("DN/shredder_b"), 6, Vector2.zero); FitHeight(sr, 1.4f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1f, 1.3f); box.offset = new Vector2(0, .65f);
                            var s = go.AddComponent<Shredder>();
                            s.sprite = sr; s.idleSprite = Prop("DN/shredder_b"); s.activeSprite = Prop("DN/shredder_b_on"); s.paper = Prop("DN/paper_fly");
                            break;
                        }
                        case 'Y':
                        {
                            var go = Obj("MaletinTrampa", hazards, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("DN/briefcase"), 6, Vector2.zero); FitHeight(sr, .9f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1f, .9f); box.offset = new Vector2(0, .45f);
                            var b = go.AddComponent<BriefcaseTrap>();
                            b.sprite = sr; b.closedSprite = Prop("DN/briefcase"); b.angrySprite = Prop("DN/briefcase_angry2");
                            b.snapSprite = Prop("DN/briefcase_trap"); b.debris = Prop("DN/debris_wood");
                            break;
                        }
                        case 'L':
                        {
                            var go = Obj("PlataformaElevadora", props, new Vector2(p.x, Bottom(r)), lGround);
                            var sr = Spr(go.transform, Tl("tile_platform"), 4, new Vector2(0, -.5f));
                            sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(3f, 1f);
                            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(3f, .35f); box.offset = new Vector2(0, -.17f);
                            box.usedByEffector = true;
                            var ef = go.AddComponent<PlatformEffector2D>(); ef.useOneWay = true; ef.surfaceArc = 160f;
                            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                            go.AddComponent<Elevator>().travel = 5.5f;
                            break;
                        }
                        case 's': MakeStamp(enemies, p, lEnemy); break;
                        // ---------------------------------------------------- Nivel 3 · Química
                        case 'A':
                        {
                            var go = Obj("CharcoAcido", hazards, new Vector2(p.x, Bottom(r)), IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("QU/puddle_bubbles"), 2, new Vector2(0, -1f)); FitSize(sr, 1.02f, 1.02f);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(.95f, .5f); box.offset = new Vector2(0, .2f);
                            go.AddComponent<AcidPuddle>();
                            break;
                        }
                        case 'U':
                        {
                            var go = Obj("TuboAcido", hazards, new Vector2(p.x, CeilY(lv, x, r)), IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("QU/pipe_drip"), 5, Vector2.zero); FitHeight(sr, 1.1f);
                            var d = go.AddComponent<AcidDrip>(); d.dropSprite = Prop("QU/acid_blob"); d.offset = (x % 5) * .3f;
                            break;
                        }
                        case 'o':
                        {
                            var go = Obj("ValvulaGas", props, p, IgnoreRaycast);
                            var sr = Spr(go.transform, Prop("QU/lever_switch"), 6, Vector2.zero); FitHeight(sr, 1.4f);
                            var lamp = MakeLamp(go.transform, new Vector2(0f, 1.75f));
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.1f, 1.5f); box.offset = new Vector2(0, .75f);
                            var v = go.AddComponent<Valve>(); v.zone = zone; v.sprite = sr; v.closedSprite = Prop("QU/vent_switch"); v.lamp = lamp;
                            break;
                        }
                        case 'x': MakeFlask(enemies, p, lEnemy); break;
                        case 'g': MakeGuard(enemies, p, lEnemy); break;
                        // ---------------------------------------------------- enemigos y jefes
                        case 'v': MakeVirus(enemies, p, lEnemy); break;
                        case 'E': arenaX = x; break;
                        case 'k': case 'h': case 'w': case 'r': bossPos = p; bossChar = c; break;
                        // ---------------------------------------------------- Nivel 4 · Rectoría
                        case 't': MakeTurret(enemies, p); break;
                        case 'd': MakeDrone(enemies, p + Vector2.up * .5f, lEnemy); break;
                        case '*': perches.Add(p); break;
                        case '2': roofStart = p; break;
                        case '3': roofEnd = p; roofEndX = x; roofEndRow = r; break;
                        case '4': collapseAt = p; hasCollapse = true; break;
                        case '7': cp2 = p; break;
                        case '8': cp3 = p; break;
                        case '6':
                        {
                            var go = Obj("SalidaTorre", props, p, IgnoreRaycast);
                            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.5f, 6f); box.offset = new Vector2(0, 3f);
                            go.AddComponent<LevelExit>();
                            var sr = Spr(go.transform, Prop("RE/door_c"), 4, Vector2.zero); FitHeight(sr, 3f);
                            break;
                        }
                    }
                }

            // --- tirolesas: cada 'Z' se une con la primera 'z' que tenga a su derecha
            zipStarts.Sort((u, v) => u.x.CompareTo(v.x));
            zipEnds.Sort((u, v) => u.x.CompareTo(v.x));
            foreach (var startPt in zipStarts)
            {
                int ei = zipEnds.FindIndex(e => e.x > startPt.x);
                if (ei < 0) continue;
                var end = zipEnds[ei]; zipEnds.RemoveAt(ei);
                var go = new GameObject("CableTirolesa");
                go.transform.SetParent(props, false);
                var a = new GameObject("Inicio").transform; a.SetParent(go.transform, false); a.position = startPt;
                var b = new GameObject("Fin").transform; b.SetParent(go.transform, false); b.position = end;
                var z = go.AddComponent<Zipline>(); z.start = a; z.end = b;
                foreach (var pt in new[] { startPt, end })
                {
                    var anchor = Spr(go.transform, Prop("neon_ledge"), 14, Vector2.zero);
                    anchor.transform.position = pt + Vector2.up * .1f; FitHeight(anchor, .6f);
                }
                foreach (var lr in go.GetComponentsInChildren<LineRenderer>()) lr.sharedMaterial = lineMat;
            }

            // --- jugador
            var player = MakePlayer(spawn, lPlayer);
            follow.target = player.transform;
            camGo.transform.position = new Vector3(Mathf.Max(10.7f, spawn.x), Mathf.Clamp(spawn.y + 1.5f, 6f, Rows - 6f), -10f);

            // --- jefe y arena
            if (bossChar != '\0' && arenaX >= 0)
            {
                float arenaBase = tall ? Bottom(arenaRow) : 2f;           // y del suelo de la arena
                int probeRow = tall ? arenaRow - 8 : 1;
                int wallX = arenaX + 1;
                while (wallX < lv.width && !lv.Solid(wallX, probeRow)) wallX++;
                MonoBehaviour boss;
                if (bossChar == 'k')
                {
                    var k = MakeKenji(enemies, bossPos, lEnemy);
                    k.arenaMinX = arenaX + 1.5f; k.arenaMaxX = wallX - .5f; k.groundY = bossPos.y;
                    boss = k;
                }
                else if (bossChar == 'w')
                {
                    var wb = MakeWarningbug(enemies, bossPos, lEnemy);
                    wb.arenaMinX = arenaX + 1.5f; wb.arenaMaxX = wallX - .5f; wb.floorY = bossPos.y; wb.flyY = 7.2f;
                    boss = wb;
                }
                else if (bossChar == 'r')
                {
                    var v = MakeVipera(enemies, bossPos, lEnemy);
                    v.arenaMinX = arenaX + 1.5f; v.arenaMaxX = wallX - 1f; v.floorY = bossPos.y;
                    v.arenaCeilY = CeilY(lv, arenaX + 2, arenaRow);
                    perches.Sort((a, b) => a.y.CompareTo(b.y));
                    perches.Add(roofStart);
                    v.perches = perches.ToArray();
                    v.checkpoint2 = cp2; v.checkpoint3 = cp3;
                    v.roofEnd = roofEnd;
                    v.roofCeilY = roofEndX >= 0 ? CeilY(lv, roofEndX, roofEndRow) : roofEnd.y + 7f;
                    v.trapdoor = BuildBlock(lv, '1', props, lGround, "TrampillaTorre", new Color(1f, .85f, .6f));
                    v.barriers = BuildBlocks(lv, '5', props, lGround, "BarreraAzotea", new Color(1f, .8f, .55f));
                    if (hasCollapse) v.collapse = MakeCollapse(hazards, collapseAt, v.roofCeilY);
                    var tmpl = MakeDrone(enemies, new Vector2(-50f, -50f), lEnemy);
                    tmpl.name = "DronPrensa_Plantilla"; tmpl.SetActive(false);
                    v.dronePrefab = tmpl;
                    v.finalMusic = Music("boss_vipera_final");
                    boss = v;
                }
                else
                {
                    var h = MakeHaena(enemies, bossPos, lEnemy);
                    h.arenaMinX = arenaX + 1.5f; h.arenaMaxX = wallX - .5f; h.floorY = GroundBelow(lv, arenaX + 2, 0);
                    boss = h;
                }

                var arenaGo = Obj("ArenaJefe", props, new Vector2((arenaX + 1 + wallX) * .5f + 1f, arenaBase + 4f), IgnoreRaycast);
                var abox = arenaGo.AddComponent<BoxCollider2D>(); abox.isTrigger = true; abox.size = new Vector2(wallX - arenaX - 4f, 10f);
                var arena = arenaGo.AddComponent<BossArena>();
                var gate = Obj("Compuerta", arenaGo.transform, new Vector2(arenaX + .5f, arenaBase), lGround);
                var gs = Spr(gate.transform, Tl("tile_ground_fill"), 2, new Vector2(0, 4.5f));
                gs.drawMode = SpriteDrawMode.Tiled; gs.size = new Vector2(1f, 9f); gs.color = cur == L1 ? new Color(.7f, .9f, 1f) : new Color(1f, .9f, .7f);
                var gb = gate.AddComponent<BoxCollider2D>(); gb.size = new Vector2(1f, 9f); gb.offset = new Vector2(0, 4.5f);
                arena.gates = new[] { gate };
                arena.boss = boss;
                arena.cameraCenter = new Vector2(Mathf.Clamp((arenaX + wallX + 1) * .5f, 10.7f, lv.width - 10.7f), Mathf.Clamp(arenaBase + 4f, 6f, Rows - 6f));
            }

            // --- decoración y parallax
            if (tall) BuildDecorTall(lv, deco); else BuildDecor(lv, deco);
            BuildParallax(lv, cam);

            Directory.CreateDirectory(Path.GetDirectoryName(cur.scenePath));
            EditorSceneManager.SaveScene(scene, cur.scenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[Crimson Rush] {cur.title} construido: {lv.width} tiles, {lv.hints.Count} pistas, {gm.totalStudents} jaulas, {gm.totalContracts} contratos.");
        }

        static int Count(Level lv, char ch) { int n = 0; for (int x = 0; x < lv.width; x++) for (int r = 0; r < Rows; r++) if (lv.At(x, r) == ch) n++; return n; }

        static float GroundBelow(Level lv, int x, int row)
        {
            for (int r = row + 1; r < Rows; r++) if (lv.Solid(x, r) || lv.At(x, r) == '-') return Bottom(r) + 1f;
            return 0f;
        }

        /// <summary>y del techo sobre la celda (en los niveles de 12 filas siempre es la fila 0).</summary>
        static float CeilY(Level lv, int x, int row)
        {
            if (Rows == 12) return Rows - 1;
            for (int r = row - 1; r >= 0; r--) if (lv.Solid(x, r)) return Bottom(r);
            return Rows - 1;
        }

        /// <summary>Convierte cada grupo de casillas contiguas de 'ch' en un bloque sólido (trampilla, barreras…).</summary>
        static GameObject[] BuildBlocks(Level lv, char ch, Transform parent, int layer, string name, Color tint)
        {
            var list = new List<GameObject>();
            var seen = new bool[lv.width, Rows];
            for (int x0 = 0; x0 < lv.width; x0++)
                for (int r0 = 0; r0 < Rows; r0++)
                {
                    if (seen[x0, r0] || lv.At(x0, r0) != ch) continue;
                    int minX = x0, maxX = x0, minR = r0, maxR = r0;
                    var stack = new Stack<(int, int)>(); stack.Push((x0, r0)); seen[x0, r0] = true;
                    while (stack.Count > 0)
                    {
                        var (x, r) = stack.Pop();
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                        foreach (var (nx, nr) in new[] { (x + 1, r), (x - 1, r), (x, r + 1), (x, r - 1) })
                            if (nx >= 0 && nx < lv.width && nr >= 0 && nr < Rows && !seen[nx, nr] && lv.At(nx, nr) == ch) { seen[nx, nr] = true; stack.Push((nx, nr)); }
                    }
                    float w = maxX - minX + 1, h = maxR - minR + 1;
                    var go = Obj(name, parent, new Vector2(minX + w * .5f, Bottom(maxR)), layer);
                    var sr = Spr(go.transform, Tl("tile_ground_brick"), 4, new Vector2(0, h * .5f));
                    sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(w, h); sr.color = tint;
                    var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(w, h); box.offset = new Vector2(0, h * .5f);
                    box.sharedMaterial = noFriction;
                    list.Add(go);
                }
            return list.ToArray();
        }

        static GameObject BuildBlock(Level lv, char ch, Transform parent, int layer, string name, Color tint)
        {
            var all = BuildBlocks(lv, ch, parent, layer, name, tint);
            return all.Length > 0 ? all[0] : null;
        }

        static string PickFill(int x, int r)
        {
            int h = (x * 73856093) ^ (r * 19349663);
            h = Mathf.Abs(h) % 10;
            return h < 5 ? "tile_ground_fill" : h < 8 ? "tile_ground_fill2" : h < 9 ? "tile_ground_crack" : "tile_ground_brick";
        }

        // ------------------------------------------------------------------------------ fábricas
        static Tilemap MakeTilemap(string name, Transform parent, int order, int layer)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = layer;
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>(); tr.sortingOrder = order;
            return tm;
        }

        static GameObject Obj(string name, Transform parent, Vector2 pos, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            if (parent) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        static SpriteRenderer Spr(Transform parent, Sprite s, int order, Vector2 localPos)
        {
            var go = new GameObject(s ? s.name : "sprite");
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = order;
            return sr;
        }

        static SpriteRenderer MakeLamp(Transform parent, Vector2 localPos)
        {
            var lamp = Spr(parent, S("UI/white"), 6, localPos);
            if (lamp.sprite)
                lamp.transform.localScale = new Vector3(.18f / Mathf.Max(.01f, lamp.sprite.bounds.size.x), .35f / Mathf.Max(.01f, lamp.sprite.bounds.size.y), 1);
            return lamp;
        }

        static void FitHeight(SpriteRenderer sr, float h)
        {
            if (!sr.sprite) return;
            float k = h / sr.sprite.bounds.size.y; sr.transform.localScale = new Vector3(k, k, 1);
        }

        static void FitSize(SpriteRenderer sr, float w, float h)
        {
            if (!sr.sprite) return;
            sr.transform.localScale = new Vector3(w / sr.sprite.bounds.size.x, h / sr.sprite.bounds.size.y, 1);
        }

        static GameObject MakePickup(Transform parent, string name, Vector2 pos, Sprite s, float h, Pickup.Kind kind)
        {
            var go = Obj(name, parent, pos, IgnoreRaycast);
            var sr = Spr(go.transform, s, 8, Vector2.zero); FitHeight(sr, h);
            var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = .5f;
            go.AddComponent<Pickup>().kind = kind;
            return go;
        }

        static (GameObject go, SpriteRenderer sr, AnimPlayer ap, Transform vis) Character(string name, Transform parent, Vector2 pos, int layer,
            string firstSprite, string ctrlKey, string ctrlName, int order, float visScale)
        {
            var go = Obj(name, parent, pos, layer);
            var vis = new GameObject("Visual"); vis.layer = layer; vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = new Vector3(visScale, visScale, 1f);
            var sr = vis.AddComponent<SpriteRenderer>(); sr.sprite = S(firstSprite); sr.sortingOrder = order;
            var an = vis.AddComponent<Animator>(); an.runtimeAnimatorController = Ctrl(ctrlKey, ctrlName);
            var ap = vis.AddComponent<AnimPlayer>();
            return (go, sr, ap, vis.transform);
        }

        static GameObject MakePlayer(Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Crimson", null, pos, layer, "Characters/Crimson/crimson_idle_00", "crimson", "Crimson", 12, 1f);
            go.tag = "Player";
            var pc = go.AddComponent<PlayerController>();
            var cap = go.GetComponent<CapsuleCollider2D>();
            cap.size = new Vector2(.7f, 1.6f); cap.offset = new Vector2(0, .8f); cap.sharedMaterial = noFriction;
            var rb = go.GetComponent<Rigidbody2D>();
            rb.gravityScale = pc.gravityScale; rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            pc.visual = vis; pc.spriteRenderer = sr; pc.anim = ap; pc.featherSprite = Prop("feather_blade");
            return go;
        }

        static void MakeVirus(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("VirusCaminante", parent, pos, layer, "Characters/Virus/virus_walk_00", "virus", "Virus", 10, 1f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(.9f, 1.05f); box.offset = new Vector2(0, .53f); box.sharedMaterial = noFriction;
            var v = go.AddComponent<VirusWalker>(); v.anim = ap; v.sprite = sr; v.visual = vis;
        }

        static void MakeStamp(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("SelloVolador", parent, pos, layer, "Characters/Sello/sello_fly_00", "sello", "Sello", 10, 1f);
            var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = .55f; cc.offset = new Vector2(0, .55f);
            var s = go.AddComponent<FlyingStamp>(); s.anim = ap; s.sprite = sr;
        }

        static void MakeGuard(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Guardia", parent, pos, layer, "Characters/Guardia/guardia_walk_00", "guardia", "Guardia", 10, 1.4f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(.9f, 1.7f); box.offset = new Vector2(0, .85f); box.sharedMaterial = noFriction;
            var g = go.AddComponent<Guard>(); g.anim = ap; g.sprite = sr; g.visual = vis;
        }

        static KenjiBoss MakeKenji(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Kenji_ZorroNinja", parent, pos, layer, "Characters/Kenji/kenji_idle_00", "kenji", "Kenji", 11, 1.15f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(.9f, 2.1f); box.offset = new Vector2(0, 1.05f); box.sharedMaterial = noFriction;
            var k = go.AddComponent<KenjiBoss>(); k.visual = vis; k.sprite = sr; k.anim = ap; k.body = box;
            return k;
        }

        static HaenaBoss MakeHaena(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Haena_HienaEjecutiva", parent, pos, layer, "Characters/Haena/haena_desk_01", "haena", "Haena", 11, 1.1f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(1f, 2.2f); box.offset = new Vector2(0, 1.1f); box.sharedMaterial = noFriction;
            var h = go.AddComponent<HaenaBoss>(); h.visual = vis; h.sprite = sr; h.anim = ap; h.body = box;
            h.folderSprite = S("Characters/Haena/haena_folder");
            return h;
        }

        static void MakeFlask(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("MatrazExplosivo", parent, pos, layer, "Characters/Matraz/matraz_run_00", "matraz", "Matraz", 10, .9f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(.8f, 1.1f); box.offset = new Vector2(0, .55f); box.sharedMaterial = noFriction;
            var f = go.AddComponent<ExplosiveFlask>(); f.anim = ap; f.sprite = sr; f.visual = vis; f.smoke = Prop("QU/gas_green_broken");
        }

        static WarningbugBoss MakeWarningbug(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Warningbug_EscarabajoBombardero", parent, pos, layer, "Characters/Warningbug/warningbug_idle_00", "warningbug", "Warningbug", 11, 1.7f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(1.4f, 2.3f); box.offset = new Vector2(0, 1.15f); box.sharedMaterial = noFriction;
            var w = go.AddComponent<WarningbugBoss>(); w.visual = vis; w.sprite = sr; w.anim = ap; w.body = box;
            w.acidSprite = Prop("QU/acid_blob"); w.bombSprite = Prop("QU/bomb"); w.smokeSprite = Prop("QU/gas_purple");
            return w;
        }

        // ---------------------------------------------------------------- Nivel 4 · Rectoría
        static Sprite[] Frames(string folder, string prefix, int from, int to) =>
            Enumerable.Range(from, to - from + 1).Select(i => S($"Characters/{folder}/{prefix}_{i:00}")).Where(x => x).ToArray();

        static void MakeTurret(Transform parent, Vector2 pos)
        {
            var go = Obj("TorretaDorada", parent, pos, IgnoreRaycast);
            const string T = "Characters/Torreta/torreta_";
            var sr = Spr(go.transform, S(T + "idle_00"), 9, Vector2.zero);
            float k = 1.55f / Mathf.Max(.1f, sr.sprite ? sr.sprite.bounds.size.y : 1f);
            sr.transform.localScale = new Vector3(k, k, 1);
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.2f, 1.5f); box.offset = new Vector2(0, .75f);
            var t = go.AddComponent<GoldTurret>();
            t.sprite = sr;
            t.idle = S(T + "idle_00"); t.charge = S(T + "charge_00"); t.chargeB = S(T + "charge_01"); t.fire = S(T + "fire_00");
            t.hurt1 = S(T + "hurt_00"); t.hurt2 = S(T + "hurt_01"); t.broken = S(T + "broken_01"); t.rubble = S(T + "rubble");
            t.coinSprite = Prop("RE/coin");
        }

        static GameObject MakeDrone(Transform parent, Vector2 pos, int layer)
        {
            var go = Obj("DronPrensa", parent, pos, layer);
            const string D = "Characters/Dron/dron_";
            var sr = Spr(go.transform, S(D + "fly_00"), 13, Vector2.zero);
            float k = 1.15f / Mathf.Max(.1f, sr.sprite ? sr.sprite.bounds.size.x : 1f);
            sr.transform.localScale = new Vector3(k, k, 1);
            var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = .5f;
            var d = go.AddComponent<PressDrone>();
            d.sprite = sr; d.flyFrames = Frames("Dron", "dron_fly", 0, 5);
            d.aimSprite = S(D + "flash"); d.fallSprite = S(D + "fall"); d.crashSprite = S(D + "crash"); d.flashSprite = S(D + "flash_big");
            return go;
        }

        static ViperaBoss MakeVipera(Transform parent, Vector2 pos, int layer)
        {
            var (go, sr, ap, vis) = Character("Vipera_LaRectora", parent, pos, layer, "Characters/Vipera/vipera_idle_00", "vipera", "Vipera", 11, 1.6f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.freezeRotation = true;
            var box = go.AddComponent<CapsuleCollider2D>(); box.size = new Vector2(1.1f, 2.1f); box.offset = new Vector2(0, 1.05f);
            var v = go.AddComponent<ViperaBoss>(); v.visual = vis; v.sprite = sr; v.anim = ap; v.body = box;
            v.sackSprite = S("Characters/Vipera/vipera_sack"); v.coinSprite = Prop("RE/coin");
            v.venomSprite = Prop("QU/acid_blob"); v.puddleSprite = Prop("QU/puddle_bubbles");
            return v;
        }

        static TowerCollapse MakeCollapse(Transform parent, Vector2 at, float ceilY)
        {
            var go = Obj("DerrumbeTorre", parent, at, IgnoreRaycast);
            var c = go.AddComponent<TowerCollapse>();
            c.floorY = at.y; c.ceilY = ceilY;
            c.rubble = new[] { Prop("RE/rubble_a"), Prop("RE/rubble_b"), Prop("RE/tower_b") }.Where(x => x).ToArray();
            float h = ceilY - at.y + 4f;
            var wall = Spr(go.transform, S("UI/white"), 29, new Vector2(-20f, h * .5f - 2f));
            if (wall.sprite) wall.transform.localScale = new Vector3(40f / wall.sprite.bounds.size.x, h / wall.sprite.bounds.size.y, 1);
            wall.color = new Color(.16f, .07f, .09f);
            c.wall = wall;
            return c;
        }

        /// <summary>Agrupa las casillas contiguas de un carácter de gas en rectángulos y crea una nube por cada uno.</summary>
        static void BuildGas(Level lv, Transform parent, char ch, GasZone.Kind kind)
        {
            var seen = new bool[lv.width, Rows];
            for (int x0 = 0; x0 < lv.width; x0++)
                for (int r0 = 0; r0 < Rows; r0++)
                {
                    if (seen[x0, r0] || lv.At(x0, r0) != ch) continue;
                    int minX = x0, maxX = x0, minR = r0, maxR = r0;
                    var stack = new Stack<(int, int)>(); stack.Push((x0, r0)); seen[x0, r0] = true;
                    while (stack.Count > 0)
                    {
                        var (x, r) = stack.Pop();
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minR = Mathf.Min(minR, r); maxR = Mathf.Max(maxR, r);
                        foreach (var (nx, nr) in new[] { (x + 1, r), (x - 1, r), (x, r + 1), (x, r - 1) })
                            if (nx >= 0 && nx < lv.width && nr >= 0 && nr < Rows && !seen[nx, nr] && lv.At(nx, nr) == ch) { seen[nx, nr] = true; stack.Push((nx, nr)); }
                    }
                    float w = maxX - minX + 1, h = maxR - minR + 1;
                    var center = new Vector2(minX + w * .5f, Bottom(maxR) + h * .5f);
                    var go = Obj(kind == GasZone.Kind.Invert ? "GasVerde_Gravedad" : "GasMorado", parent, center, IgnoreRaycast);
                    var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(w, h);
                    var gz = go.AddComponent<GasZone>(); gz.kind = kind; gz.zone = lv.Zone(minX);
                    var haze = Spr(go.transform, S("UI/white"), 16, Vector2.zero);
                    if (haze.sprite) haze.transform.localScale = new Vector3(w / haze.sprite.bounds.size.x, h / haze.sprite.bounds.size.y, 1);
                    haze.color = kind == GasZone.Kind.Invert ? new Color(.5f, 1f, .3f, .22f) : new Color(.7f, .35f, .9f, .28f);
                    gz.haze = haze;
                    var clouds = new List<SpriteRenderer>();
                    var cloudSprite = Prop(kind == GasZone.Kind.Invert ? "QU/gas_green_up" : "QU/gas_purple");
                    var rnd = new System.Random(minX * 31 + minR);
                    for (float cx = .9f; cx < w; cx += 2.4f)
                        for (float cy = .9f; cy < h; cy += 2.2f)
                        {
                            var c = Spr(go.transform, cloudSprite, 17, new Vector2(cx - w * .5f + (float)rnd.NextDouble() * .5f, cy - h * .5f));
                            FitHeight(c, 1.5f); c.color = new Color(1, 1, 1, .8f);
                            clouds.Add(c);
                        }
                    gz.clouds = clouds.ToArray();
                }
        }

        // ------------------------------------------------------------------------------ ambientación
        static void BuildDecor(Level lv, Transform parent)
        {
            var rnd = new System.Random(7);
            if (cur.floorDecor.Length > 0)
                for (int x = 3; x < lv.width - 2; x += rnd.Next(5, 9))
                {
                    // suelo libre, con techo encima
                    if (lv.Solid(x, 9) || lv.Solid(x, 8) || lv.Solid(x, 7) || !lv.Solid(x, 10)) continue;
                    int i = rnd.Next(cur.floorDecor.Length);
                    var sr = Spr(parent, Prop(cur.floorDecor[i]), -20, new Vector2(x + .5f, 2f));
                    FitHeight(sr, cur.floorDecorH[i]); sr.color = cur.decorTint;
                }
            if (cur.ceilDecor.Length > 0)
                for (int x = 2; x < lv.width - 2; x += rnd.Next(4, 8))
                {
                    if (!lv.Solid(x, 0) || lv.Solid(x, 1)) continue;
                    var sr = Spr(parent, Prop(cur.ceilDecor[rnd.Next(cur.ceilDecor.Length)]), -19, new Vector2(x + .5f, Rows - 1));
                    FitHeight(sr, 1.2f + (float)rnd.NextDouble() * .6f); sr.color = cur.decorTint;
                }
        }

        /// <summary>Decoración para niveles altos: busca todos los pisos y techos de cada columna.</summary>
        static void BuildDecorTall(Level lv, Transform parent)
        {
            var rnd = new System.Random(11);
            bool Free(int x, int r) => lv.At(x, r) == ' ';
            if (cur.floorDecor.Length > 0)
                for (int x = 3; x < lv.width - 2; x += rnd.Next(4, 8))
                    for (int r = 3; r < Rows - 1; r++)
                    {
                        if (!lv.Solid(x, r + 1) || !Free(x, r) || !Free(x, r - 1) || !Free(x, r - 2)) continue;
                        bool roof = false; for (int k = 3; k <= 12 && r - k >= 0; k++) if (lv.Solid(x, r - k)) { roof = true; break; }
                        if (!roof) continue;
                        int i = rnd.Next(cur.floorDecor.Length);
                        var sr = Spr(parent, Prop(cur.floorDecor[i]), -20, new Vector2(x + .5f, Bottom(r)));
                        FitHeight(sr, cur.floorDecorH[i]); sr.color = cur.decorTint;
                    }
            if (cur.ceilDecor.Length > 0)
                for (int x = 2; x < lv.width - 2; x += rnd.Next(5, 9))
                    for (int r = 1; r < Rows - 3; r++)
                    {
                        if (!lv.Solid(x, r - 1) || !Free(x, r) || !Free(x, r + 1) || !Free(x, r + 2) || !Free(x, r + 3) || !Free(x, r + 4)) continue;
                        var sr = Spr(parent, Prop(cur.ceilDecor[rnd.Next(cur.ceilDecor.Length)]), -19, new Vector2(x + .5f, Bottom(r - 1)));
                        FitHeight(sr, 1.3f + (float)rnd.NextDouble() * .5f); sr.color = cur.decorTint;
                    }
        }

        static void BuildParallax(Level lv, Camera cam)
        {
            var root = new GameObject("Parallax");
            var px = root.AddComponent<ParallaxBackground>();
            px.cam = cam;
            float W = lv.width;

            // capa 1 (lejana): muro del edificio
            var far = new GameObject("Capa1_Muro"); far.transform.SetParent(root.transform, false);
            far.transform.position = new Vector3(W * .5f, 6.5f, 0);
            var fs = far.AddComponent<SpriteRenderer>(); fs.sprite = Tl("tile_wall_back"); fs.sortingOrder = -100;
            fs.drawMode = SpriteDrawMode.Tiled; far.transform.localScale = new Vector3(2.5f, 2.5f, 1);
            fs.size = new Vector2((W + 80f) / 2.5f, 14f / 2.5f); fs.color = cur.farTint;

            // capa 2 (media): servidores (TICs) / ventanales a los cerros y torres de luz (DN)
            var mid = new GameObject("Capa2"); mid.transform.SetParent(root.transform, false);
            var rnd = new System.Random(3);
            for (float x = -12f; x < W * .6f + 30f; x += cur.midGap + (float)rnd.NextDouble() * cur.midGapRand)
            {
                var sr = Spr(mid.transform, Prop(cur.midLayer[rnd.Next(cur.midLayer.Length)]), -60, new Vector2(x, cur.midY));
                FitHeight(sr, Mathf.Lerp(cur.midMinH, cur.midMaxH, (float)rnd.NextDouble())); sr.color = cur.midTint;
            }

            // capa 3 (cercana): tuberías (TICs) / mobiliario de oficina (DN)
            var near = new GameObject("Capa3"); near.transform.SetParent(root.transform, false);
            for (float x = -8f; x < W * .8f + 30f; x += 3f + (float)rnd.NextDouble() * 3f)
            {
                var sr = Spr(near.transform, Prop(cur.nearLayer[rnd.Next(cur.nearLayer.Length)]), -40, new Vector2(x, cur.nearY));
                FitHeight(sr, Mathf.Lerp(cur.nearMinH, cur.nearMaxH, (float)rnd.NextDouble())); sr.color = cur.nearTint;
            }

            px.layers = new[]
            {
                new ParallaxBackground.Layer { transform = far.transform, factorX = .85f, factorY = 1f },
                new ParallaxBackground.Layer { transform = mid.transform, factorX = .55f, factorY = 1f },
                new ParallaxBackground.Layer { transform = near.transform, factorX = .3f, factorY = 1f },
            };
        }
    }
}
