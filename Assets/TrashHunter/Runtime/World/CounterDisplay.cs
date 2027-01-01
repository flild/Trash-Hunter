using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    public sealed class CounterDisplay : MonoBehaviour
    {
        [Serializable]
        private struct Model
        {
            public string key;
            public GameObject view;
            public Renderer[] lampShell;
        }

        [SerializeField] private Collider surface;
        [SerializeField] private Transform viewingPoint;
        [SerializeField] private Model[] models;
        [SerializeField] private Material lampEnamel;
        [SerializeField] private Material safetyPaint;

        private GameObject displayed;
        private readonly Dictionary<string, GameObject> prefabModels = new();
        private readonly List<GameObject> tableModels = new();
        private Vector3 stockPosition;
        private Quaternion stockRotation;
        private Vector3 stockScale;
        private WorkbenchInspection inspection;

        internal bool IsPointedAt(Camera camera, Vector2 pointer) =>
            surface.Raycast(camera.ScreenPointToRay(pointer), out _, camera.farClipPlane);

        internal void Frame(Camera camera) =>
            camera.transform.SetPositionAndRotation(viewingPoint.position, viewingPoint.rotation);

        internal void Show(HomeItem item, bool brandUnreadable)
        {
            Hide();
            if (!TryGetModel(item, out var model))
                return;

            displayed = model.view;
            stockPosition = displayed.transform.localPosition;
            stockRotation = displayed.transform.localRotation;
            stockScale = displayed.transform.localScale;
            displayed.SetActive(true);
            ItemCache.ShowOpened(displayed, item.key, item.cache.opened);
            if (displayed.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.Restore(item.tally);
            if (item.key == "duct-tape-a")
                displayed.transform.localScale = stockScale * 2.5f;
            ApplyFinish(model.lampShell, item);
            LootVisualState.Show(displayed, item.key, item.Dirt, item.IsRepaired && item.key != HomeAppliance.FoldingLamp);
            Workbench.ShowSalvageParts(displayed, item);
            ItemBrandMount.Show(displayed, item.brandId, item.Dirt, brandUnreadable);
        }

        internal void ShowTable(IReadOnlyList<SaleOffer> offers, LootCatalog catalog)
        {
            var fitToShelf = offers.Count > 0 && offers[0].Buyer == RunLocation.Pawnshop;
            if (offers.Count == 1 && !fitToShelf)
            {
                var item = offers[0].Item;
                Show(item, catalog[item.key].brandMarkingUnreadable);
                return;
            }

            Hide();
            if (offers.Count == 0)
                return;

            // The pawnshop tray sits above the wooden shelf and is narrower than its base.
            var top = surface.bounds;
            var center = fitToShelf ? transform.position : new Vector3(top.center.x, top.max.y, top.center.z);
            var columns = Mathf.Min(offers.Count, Mathf.CeilToInt(Mathf.Sqrt(offers.Count * 2f)));
            var rows = Mathf.CeilToInt((float)offers.Count / columns);
            var width = Mathf.Min(top.size.x, fitToShelf ? .61f : 1.3f) / columns;
            var depth = Mathf.Min(top.size.z, fitToShelf ? .30f : .52f) / rows;
            for (var index = 0; index < offers.Count; index++)
            {
                var item = offers[index].Item;
                if (!TryGetModel(item, out var model))
                    continue;

                var copy = Instantiate(model.view, transform, false);
                tableModels.Add(copy);
                copy.SetActive(true);
                ItemCache.ShowOpened(copy, item.key, item.cache.opened);
                if (copy.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.Restore(item.tally);
                LootVisualState.Show(copy, item.key, item.Dirt, item.IsRepaired && item.key != HomeAppliance.FoldingLamp);
                Workbench.ShowSalvageParts(copy, item);
                if (model.lampShell.Length > 0)
                {
                    var source = model.view.GetComponentsInChildren<Renderer>(true);
                    var target = copy.GetComponentsInChildren<Renderer>(true);
                    var shell = Array.ConvertAll(model.lampShell, part => target[Array.IndexOf(source, part)]);
                    ApplyFinish(shell, item);
                }
                ItemBrandMount.Show(copy, item.brandId, item.Dirt, catalog[item.key].brandMarkingUnreadable);

                var renderers = Array.FindAll(copy.GetComponentsInChildren<Renderer>(),
                    renderer => renderer is MeshRenderer or SkinnedMeshRenderer);
                var bounds = GetBounds(renderers);
                var scale = Mathf.Min(1f, 0.9f * width / bounds.size.x, 0.9f * depth / bounds.size.z);
                copy.transform.localScale *= scale;
                bounds = GetBounds(renderers);
                var row = index / columns;
                var column = index % columns;
                var rowItems = Mathf.Min(columns, offers.Count - row * columns);
                var point = center + new Vector3(
                    (column - (rowItems - 1) * 0.5f) * width,
                    0f,
                    ((rows - 1) * 0.5f - row) * depth);
                copy.transform.position += point - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
        }

        private bool TryGetModel(HomeItem item, out Model model)
        {
            var key = item.key == "lamp-a" ? "lamp-cracked"
                : item.key == "lamp-power-open" ? "lamp-intact" : item.key;
            if (key == "lamp-cracked" && (item.IsRepaired || item.IsScrapped))
                key = "lamp-repaired";
            foreach (var candidate in models)
            {
                if (candidate.key == key)
                {
                    model = candidate;
                    return true;
                }
            }

            if (key == SearchItem.ShiftSheet || MechanicalFind.Supports(key))
            {
                if (!prefabModels.TryGetValue(key, out var view))
                {
                    view = SearchItem.DisplayOn(key, transform, surface.bounds);
                    prefabModels.Add(key, view);
                }
                model = new Model { key = key, view = view, lampShell = Array.Empty<Renderer>() };
                return true;
            }

            model = default;
            return false;
        }

        private void ApplyFinish(Renderer[] shell, HomeItem item)
        {
            if (shell.Length == 0)
                return;
            var alternate = GameState.LayoutIndex(item.expedition) == 1;
            var enamel = item.key is "lamp-cracked" or "lamp-a" ? alternate : !alternate;
            Workbench.ApplyFinish(shell, enamel ? lampEnamel : safetyPaint,
                ItemGrime.HasAuthoredPatches(item.key) ? DirtLevel.Clean : item.Dirt);
        }

        private static Bounds GetBounds(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        internal void Inspect(Camera camera, StoryEvidence evidence, bool reverse)
        {
            if (displayed == null)
                return;

            inspection ??= new WorkbenchInspection(displayed.transform, camera);
            var rotation = reverse ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            inspection.SetRotation(ItemInspectionView.EvidenceRotation(evidence, rotation));
        }

        internal void MoveInspection(Vector2 delta, bool roll, float scroll) =>
            inspection?.Move(delta, roll, scroll);

        internal void Hide()
        {
            inspection?.Restore();
            inspection = null;
            foreach (var model in tableModels)
            {
                model.SetActive(false);
                Destroy(model);
            }
            tableModels.Clear();

            if (displayed != null)
            {
                displayed.transform.SetLocalPositionAndRotation(stockPosition, stockRotation);
                displayed.transform.localScale = stockScale;
                displayed.SetActive(false);
            }
            displayed = null;
        }
    }
}
