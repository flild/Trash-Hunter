using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SharePileItems
{
    public static int Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException();
        var source = SceneManager.GetSceneByName("ContainerSearch");
        if (!source.isLoaded || source.isDirty || SceneManager.GetSceneByName("SecondYard").isLoaded)
            throw new InvalidOperationException("Open saved ContainerSearch alone.");
        var target = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/SecondYard.unity", OpenSceneMode.Additive);
        try
        {
            var data = new SerializedObject(Session(target));
            var array = data.FindProperty("items");
            var keys = new HashSet<string>();
            for (int i=0; i<array.arraySize; i++)
                keys.Add(((SearchItem)array.GetArrayElementAtIndex(i).objectReferenceValue).Id);
            var parent = ((SearchItem)array.GetArrayElementAtIndex(0).objectReferenceValue).transform.parent;
            var count = 0;
            foreach (var item in source.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
            {
                if (item.Id is "home-tag" or "turntable-rp07" || !keys.Add(item.Id)) continue;
                var prefab = PrefabUtility.IsAnyPrefabInstanceRoot(item.gameObject)
                    ? PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject) : null;
                if (prefab != null && prefab.GetComponent<SearchItem>()?.Id != item.Id) prefab = null;
                var copy = prefab == null ? UnityEngine.Object.Instantiate(item.gameObject, parent)
                    : (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                copy.name = item.name;
                copy.transform.SetLocalPositionAndRotation(item.transform.localPosition, item.transform.localRotation);
                var view = copy.GetComponent<SearchItem>();
                if (view.Id != item.Id || copy.scene != target) throw new InvalidOperationException(item.Id);
                if (prefab == null)
                {
                    // These markers belonged to the original hand-authored layouts only.
                    var legacy = new SerializedObject(view);
                    legacy.FindProperty("alternatePose").objectReferenceValue = null;
                    legacy.FindProperty("thirdPose").objectReferenceValue = null;
                    legacy.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var component in copy.GetComponentsInChildren<Component>(true))
                {
                    var property = new SerializedObject(component).GetIterator();
                    while (property.Next(true))
                        if (property.propertyType == SerializedPropertyType.ObjectReference &&
                            property.objectReferenceValue is Component reference && reference.gameObject.scene == source)
                            throw new InvalidOperationException(item.Id + " cross-scene " + property.propertyPath);
                }
                array.GetArrayElementAtIndex(array.arraySize++).objectReferenceValue = view;
                count++;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            if (count != 0 && !EditorSceneManager.SaveScene(target)) throw new InvalidOperationException("Save failed");
            return count;
        }
        finally { EditorSceneManager.CloseScene(target, true); }
    }

    static SearchSession Session(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
}
