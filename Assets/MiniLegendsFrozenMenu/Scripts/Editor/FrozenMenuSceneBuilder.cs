#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public static class FrozenMenuSceneBuilder
{
    private const string Root = "Assets/MiniLegendsFrozenMenu";
    private const string DatabasePath = Root + "/Resources/FrozenMenuDatabase.asset";
    private const string RenderTexturePath = Root + "/Resources/FrozenMenuVideoRT.renderTexture";
    private const string ScenePath = "Assets/Scenes/ModeMenu_Frozen.unity";

    [MenuItem("Tools/Mini Legends/Create Frozen Video Menu Scene")]
    private static void CreateScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(Root + "/Resources");
        AssetDatabase.Refresh();

        string imagePath = Root + "/Art/VideoFrameFallback.png";
        TextureImporter importer = AssetImporter.GetAtPath(imagePath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        Sprite fallback = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);

        FrozenMenuData data = AssetDatabase.LoadAssetAtPath<FrozenMenuData>(DatabasePath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<FrozenMenuData>();
            foreach (string guid in AssetDatabase.FindAssets("t:ChampionData"))
            {
                ChampionData champion = AssetDatabase.LoadAssetAtPath<ChampionData>(AssetDatabase.GUIDToAssetPath(guid));
                if (champion != null && data.champions.Count < 3)
                {
                    FrozenMenuData.ChampionEntry entry = new FrozenMenuData.ChampionEntry { champion = champion };
                    FillKnownChampionDescriptions(entry);
                    data.champions.Add(entry);
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
            {
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !data.items.Contains(item)) data.items.Add(item);
            }
            AssetDatabase.CreateAsset(data, DatabasePath);
        }

        RenderTexture videoRT = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
        if (videoRT == null)
        {
            videoRT = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            videoRT.name = "FrozenMenuVideoRT";
            AssetDatabase.CreateAsset(videoRT, RenderTexturePath);
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject master = new GameObject("FrozenMenuManager");
        FrozenMenuUI ui = master.AddComponent<FrozenMenuUI>();
        ui.championSelectScene = "SelectionSceneAuto";
        ui.database = data;
        ui.videoTarget = videoRT;
        ui.fallbackBackground = fallback;
        ui.BuildUI();
        GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = master;
        Debug.Log("Created " + ScenePath + ". Assign VideoClip on FrozenMenuManager and check database.");
        EditorUtility.DisplayDialog("Mini Legends", "Created Frozen Menu:\n" + ScenePath + "\n\nData: " + DatabasePath + "\n\nAssign your MP4 as a VideoClip in the Inspector. Add scenes to Build Profiles.", "OK");
    }

    private static void FillKnownChampionDescriptions(FrozenMenuData.ChampionEntry entry)
    {
        GameObject prefab = entry.champion.playerPrefab;
        entry.overview = "Chọn Đánh thường, E hoặc Q để xem hoạt ảnh và thông tin.";
        entry.basicAttack = "Tấn công thường vào mục tiêu trong tầm đánh.";
        entry.skillE = "Kỹ năng E. Nội dung có thể chỉnh trong Database.";
        entry.skillQ = "Kỹ năng Q. Nội dung có thể chỉnh trong Database.";
        if (prefab == null) return;
        if (prefab.GetComponent("FootSoldier") != null)
        {
            entry.overview = "Xạ thủ sử dụng đạn để chiến đấu từ khoảng cách an toàn.";
            entry.basicAttack = "Bắn một viên đạn vào mục tiêu, tốc độ phụ thuộc AttackSpeed.";
            entry.skillE = "Rapid Fire: bắn liên tiếp nhiều viên đạn theo hướng chỉ định.";
            entry.skillQ = "Big Bullet: bắn đạn lớn, có thể tự đuổi mục tiêu gần nhất.";
            entry.qMultiplier = 3f;
        }
        else if (prefab.GetComponent("GoblinScout") != null)
        {
            entry.overview = "Đấu sĩ cơ động, có khả năng nhảy tiếp cận mục tiêu.";
            entry.basicAttack = "Đánh mục tiêu trong tầm đánh bằng đòn thường.";
            entry.skillE = "Kỹ năng định hướng E (mã nguồn hiện tại mới có animation, chưa có sát thương).";
            entry.skillQ = "Nhảy đến điểm chỉ định, kiểm tra vị trí đáp để tránh công trình.";
        }
        else if (prefab.GetComponent("BladeAssasin") != null)
        {
            entry.overview = "Sát thủ cận chiến với kỹ năng lướt và gây sát thương diện rộng.";
            entry.basicAttack = "Đánh các kẻ địch trong vùng cận chiến.";
            entry.skillE = "Lướt theo hướng chọn và gây sát thương trên đường lướt.";
            entry.skillQ = "Tạo vùng gây sát thương nhiều lần trong thời gian thi triển.";
        }
        Stat stat = prefab.GetComponent<Stat>();
        if (stat != null && stat.Data != null)
        {
            entry.qCooldown = stat.Data.cooldownQ;
            entry.eCooldown = stat.Data.cooldownE;
        }
    }

    [MenuItem("Tools/Mini Legends/Import Champion Preview Frames")]
    private static void ImportFrames()
    {
        FrozenMenuData data = AssetDatabase.LoadAssetAtPath<FrozenMenuData>(DatabasePath);
        if (data == null) { Debug.LogWarning("Create Frozen Video Menu Scene first."); return; }
        int count = 0;
        foreach (FrozenMenuData.ChampionEntry entry in data.champions)
        {
            if (entry == null || entry.champion == null || entry.champion.playerPrefab == null) continue;
            Animator anim = entry.champion.playerPrefab.GetComponentInChildren<Animator>(true);
            if (anim == null || anim.runtimeAnimatorController == null) continue;
            foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
            {
                if (clip == null) continue;
                List<Sprite> frames = new List<Sprite>();
                foreach (EditorCurveBinding curve in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    if (curve.propertyName != "m_Sprite") continue;
                    foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, curve))
                    {
                        Sprite spr = key.value as Sprite;
                        if (spr != null) frames.Add(spr);
                    }
                    if (frames.Count > 0) break;
                }
                if (frames.Count == 0) continue;
                string n = clip.name.ToLowerInvariant();
                if (n.Contains("idle") && (entry.idleFrames == null || entry.idleFrames.Length == 0)) entry.idleFrames = frames.ToArray();
                else if ((n.Contains("attacke") || n.Contains("attack_e")) && (entry.eFrames == null || entry.eFrames.Length == 0)) entry.eFrames = frames.ToArray();
                else if ((n.Contains("attackq") || n.Contains("attack_q")) && (entry.qFrames == null || entry.qFrames.Length == 0)) entry.qFrames = frames.ToArray();
                else if (n.Contains("attack") && (entry.attackFrames == null || entry.attackFrames.Length == 0)) entry.attackFrames = frames.ToArray();
                count += frames.Count;
            }
        }
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("Imported animation preview sprite frames (total inspected): " + count + ". Check FrozenMenuDatabase asset for missing directions/clips.");
    }
}
#endif
