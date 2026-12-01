using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Start Screen > Build Start Screen: makes the start screen prefab from the title PSB and puts it in the story
// scene above the Intro, which waits for it. it shows the PSB's flattened image, since the PSD importer's layers lose
// the blend modes, clipping masks and layer effects the art is made with. run it again after repainting the PSB
internal static class StartScreenSetup
{
    private const string k_Prefab = "Assets/Prefabs/SpeechBubblePrefab/StartScreen.prefab";
    private const string k_OldScene = "Assets/Scenes/StartScreen.unity"; // from when it had a scene of its own
    private const string k_Art = "Assets/Art/StartScreen/Jest till midnight.psb";
    private const string k_Flat = "Assets/Art/StartScreen/Jest till midnight (flattened).png";
    private const string k_Font = "Assets/Fonts/CrimsonText SDF - Bold.asset";

    [MenuItem("Tools/Start Screen/Build Start Screen")]
    private static void Build()
    {
        if (File.Exists(k_Prefab) && !EditorUtility.DisplayDialog("Start Screen", $"Replace {k_Prefab}?", "Replace", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || !WriteFlattened()) return;
        var scene = EditorSceneManager.OpenScene(StoryGraphBuilder.ScenePath);

        var root = new GameObject("Start Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 202; // over the intro (201) and the screen fade (200)
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Stretch(Add<Image>(root, "Backdrop")).color = Color.black;
        var art = Stretch(Add<Image>(root, "Art"));
        art.sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(k_Flat); // the project has its own Sprite
        var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = art.sprite.rect.width / art.sprite.rect.height;
        // all of it, with black bars off 16:9: filling would crop the mask and the title, which sit near the edges
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        var prompt = Add<TextMeshProUGUI>(art.gameObject, "Press Any Key");
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(0.32f, 0.3f); // under the title
        prompt.rectTransform.sizeDelta = new Vector2(800f, 120f);
        prompt.text = "Press any key";
        prompt.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_Font);
        prompt.fontSize = 60f;
        prompt.color = new Color(1f, 0.92f, 0.78f);
        prompt.alignment = TextAlignmentOptions.Center;

        var fields = new SerializedObject(root.AddComponent<StartScreen>());
        fields.FindProperty("group").objectReferenceValue = root.GetComponent<CanvasGroup>();
        fields.FindProperty("prompt").objectReferenceValue = prompt;
        fields.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, k_Prefab);
        Object.DestroyImmediate(root);

        // one instance, right above the intro it holds back
        if (Object.FindAnyObjectByType<StartScreen>(FindObjectsInactive.Include) == null)
        {
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var intro = Object.FindAnyObjectByType<Intro>(FindObjectsInactive.Include);
            if (intro != null) placed.transform.SetSiblingIndex(intro.transform.GetSiblingIndex());
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry => entry.path != k_OldScene).ToArray();
        if (File.Exists(k_OldScene)) AssetDatabase.MoveAssetToTrash(k_OldScene);
        Debug.Log($"[StartScreen] Built {k_Prefab} and placed it in {scene.name}.");
    }

    private static T Add<T>(GameObject parent, string name) where T : Graphic
    {
        var graphic = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
        graphic.transform.SetParent(parent.transform, false);
        graphic.raycastTarget = false;
        return graphic;
    }

    private static T Stretch<T>(T graphic) where T : Graphic
    {
        graphic.rectTransform.anchorMin = Vector2.zero;
        graphic.rectTransform.anchorMax = Vector2.one;
        graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
        return graphic;
    }

    // writes photoshop's own flattened copy of the image, saved in the file when "maximize compatibility" is on
    private static bool WriteFlattened()
    {
        using var reader = new BinaryReader(File.OpenRead(k_Art));
        long Read(int bytes) { long value = 0; for (int i = 0; i < bytes; i++) value = value << 8 | reader.ReadByte(); return value; }
        reader.ReadBytes(4);
        bool big = Read(2) == 2; // a psb's lengths are wider than a psd's
        reader.ReadBytes(6);
        int channels = (int)Read(2), height = (int)Read(4), width = (int)Read(4), depth = (int)Read(2), mode = (int)Read(2);
        reader.BaseStream.Seek(Read(4), SeekOrigin.Current); // color mode data
        reader.BaseStream.Seek(Read(4), SeekOrigin.Current); // image resources
        reader.BaseStream.Seek(Read(big ? 8 : 4), SeekOrigin.Current); // layers
        bool rle = Read(2) == 1;
        if (depth != 8 || mode != 3 || channels < 3)
        {
            Debug.LogError($"[StartScreen] {k_Art} needs to be 8-bit RGB, it's {depth}-bit in color mode {mode}.");
            return false;
        }

        if (rle) reader.ReadBytes(channels * height * (big ? 4 : 2)); // row lengths
        var planes = new byte[3][];
        for (int c = 0; c < planes.Length; c++)
        {
            var plane = planes[c] = rle ? new byte[width * height] : reader.ReadBytes(width * height);
            for (int i = 0; rle && i < plane.Length;)
            {
                int run = (sbyte)reader.ReadByte();
                if (run >= 0) for (int k = 0; k <= run; k++) plane[i++] = reader.ReadByte();
                else if (run > -128) { byte value = reader.ReadByte(); for (int k = 0; k <= -run; k++) plane[i++] = value; }
            }
        }

        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            int from = (height - 1 - i / width) * width + i % width; // psd rows go top down, a texture's bottom up
            pixels[i] = new Color32(planes[0][from], planes[1][from], planes[2][from], 255);
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        File.WriteAllBytes(k_Flat, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(k_Flat);
        var importer = (TextureImporter)AssetImporter.GetAtPath(k_Flat);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed; // compression bands the gradients
        importer.SaveAndReimport();
        return true;
    }
}
