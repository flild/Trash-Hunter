using System;
using TrashHunter;
using UnityEditor;
using UnityEngine;

public static class VerifyToolbox
{
    public static object Inspect()
    {
        const string prefabPath = "Assets/TrashHunter/Content/Models/Items/Toolbox/Prefabs/Toolbox.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) throw new InvalidOperationException("Toolbox prefab is missing.");
        var state = prefab.GetComponentInChildren<LootVisualState>(true);
        var broken = prefab.transform.Find("ToolboxLatchBroken");
        var repaired = prefab.transform.Find("ToolboxLatchRepaired");
        if (state == null || broken == null || repaired == null)
            throw new InvalidOperationException("Toolbox visual-state hierarchy is incomplete.");
        return new
        {
            prefab = prefabPath,
            visualState = true,
            brokenLatch = broken.gameObject.activeSelf,
            repairedLatch = repaired.gameObject.activeSelf,
            rootChildren = prefab.transform.childCount,
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TrashHunter/Resources/LootIcons/toolbox-a.png") != null
        };
    }
}