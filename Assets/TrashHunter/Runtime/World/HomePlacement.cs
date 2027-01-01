using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrashHunter
{
    public sealed class HomePlacement : MonoBehaviour
    {
        [Serializable]
        private struct Source
        {
            public string key;
            public GameObject prefab;
            public Vector3 scale;
            public Vector3 center;
            public Vector3 size;
        }

        [SerializeField] private Source[] sources = Array.Empty<Source>();
        [SerializeField] private Collider[] surfaces = Array.Empty<Collider>();
        [SerializeField] private GameObject[] sections = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] barriers = Array.Empty<GameObject>();
        [SerializeField] private Light[] sectionLights = Array.Empty<Light>();
        [SerializeField] private BoxCollider workbenchFootprint;
        private readonly Dictionary<HomeItem, HomeAppliance> views = new();
        private HomeAppliance preview;
        private GameObject repairedLamp;
        private HomeItem selected;
        private int quarterTurns;
        private Material ghostMaterial;
        private bool canPlace;
        internal Transform Window { get; private set; }

        private static string SourceKey(string key) => key == "lamp-power-open" ? "lamp-intact" : key;

        internal void SetRepairedLamp(GameObject model) => repairedLamp = model;

        private static bool HingeLamp(HomeItem item) => item.key is "lamp-a" or "lamp-cracked";

        internal bool Supports(string key) => ItemCache.IsFind(key) || key is LotteryTicket.Id or SearchItem.ShiftSheet || MechanicalFind.Supports(key) || Array.Exists(sources,
            source => source.key == SourceKey(key));

        internal void ApplyExpansion(GameState state)
        {
            // All three end walls have the same size and local axes.
            if (Window == null && barriers.Length != 0)
                Window = barriers[0].transform.Find("High frosted window");
            int level = state.Snapshot.homeExpansion;
            if (Window != null)
            {
                var wall = level == 0 ? barriers[0].transform : sections[level - 1].transform.Find("End Wall");
                if (Window.parent != wall) Window.SetParent(wall, false);
            }
            for (int i = 0; i < sections.Length; i++)
            {
                bool open = level > i;
                sections[i].SetActive(open);
                barriers[i].SetActive(!open);
                sectionLights[i].enabled = open && !state.Snapshot.homeRoom.HasFlag(HomeRoomState.LightOff);
            }
            Physics.SyncTransforms();
        }

        internal void Apply(GameState state, LootCatalog catalog)
        {
            ApplyExpansion(state);
            var remaining = new HashSet<HomeItem>(views.Keys);
            var pairs = state.HomeVideoPairs();
            bool power = !state.Snapshot.homeRoom.HasFlag(HomeRoomState.PowerOff);
            foreach (var item in state.Home.Concat(state.HomeCacheFinds))
            {
                if (!item.placed || !Supports(item.key)) continue;
                remaining.Remove(item);
                if (views.TryGetValue(item, out var view) && HingeLamp(item) && view.Item?.IsRepaired != item.IsRepaired)
                {
                    view.gameObject.SetActive(false);
                    Destroy(view.gameObject);
                    views.Remove(item);
                    view = null;
                }
                if (view == null)
                {
                    view = Create(item, catalog, power);
                    views.Add(item, view);
                }
                view.transform.SetPositionAndRotation(item.homePosition, Rotation(item.homeQuarterTurns));
                view.Apply(item, power, catalog, pairs.TryGetValue(item, out var partner) ? partner : null);
                view.gameObject.SetActive(preview == null || !item.Equals(selected));
            }
            foreach (var item in remaining)
            {
                views[item].gameObject.SetActive(false);
                Destroy(views[item].gameObject);
                views.Remove(item);
            }
            Physics.SyncTransforms();
        }

        internal VintageCRTDisplay ScreenFor(HomeAppliance deck) =>
            deck.VideoPartner is { } tv && views.TryGetValue(tv, out var screen)
                ? screen.Model.GetComponent<VintageCRTDisplay>() : null;

        internal void PauseTapes()
        {
            foreach (var view in views.Values)
                if (view.Key == HomeAppliance.Television)
                    view.Model.GetComponent<VintageCRTDisplay>().PauseTape();
        }

        internal bool TryFindCacheDrop(string key, Transform view, out Vector3 floorPoint)
        {
            if (ItemCache.IsFind(key))
            {
                var halfSize = ItemCache.FindPrefab(key).GetComponent<BoxCollider>().size * .5f;
                return ItemCache.TryFindDrop(view, halfSize, collider => Array.IndexOf(surfaces, collider) >= 0,
                    out floorPoint);
            }
            var index = Array.FindIndex(sources, source => source.key == SourceKey(key));
            if (index >= 0)
            {
                var source = sources[index];
                var halfSize = Vector3.Scale(source.size, source.scale) * .5f;
                return ItemCache.TryFindDrop(view, halfSize, collider => Array.IndexOf(surfaces, collider) >= 0,
                    out floorPoint);
            }

            floorPoint = default;
            return false;
        }

        internal void Begin(HomeItem item, LootCatalog catalog)
        {
            selected = item;
            quarterTurns = item.placed ? item.homeQuarterTurns : 0;
            if (views.TryGetValue(item, out var old)) old.gameObject.SetActive(false);
            item.placed = item.installed = true;
            preview = Create(item, catalog, false);
            foreach (var collider in preview.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var light in preview.GetComponentsInChildren<Light>(true)) light.enabled = false;
            if (preview.GetComponentInChildren<LavaLampEffect>(true) is { } wax) wax.enabled = false;
            preview.enabled = false;
            ghostMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ghostMaterial.SetFloat("_Surface", 1);
            ghostMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            ghostMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            ghostMaterial.SetFloat("_ZWrite", 0);
            ghostMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ghostMaterial.renderQueue = (int)RenderQueue.Transparent;
            foreach (var renderer in preview.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = ghostMaterial;
                renderer.sharedMaterials = materials;
            }
            preview.gameObject.SetActive(false);
            Physics.SyncTransforms();
        }

        internal bool Aim(Camera camera, bool turn)
        {
            if (turn) quarterTurns = (quarterTurns + 1) % 4;
            canPlace = false;
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 3.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .95f ||
                Array.IndexOf(surfaces, hit.collider) < 0)
            {
                preview.gameObject.SetActive(false);
                return false;
            }
            preview.gameObject.SetActive(true);
            var rotation = Rotation(quarterTurns);
            preview.transform.SetPositionAndRotation(hit.point, rotation);
            var local = preview.PlacementBounds;
            var center = preview.transform.TransformPoint(local.center);
            var half = local.extents;
            var area = hit.collider.bounds;
            var footprint = quarterTurns % 2 == 0 ? half : new Vector3(half.z, half.y, half.x);
            if (center.x - footprint.x >= area.min.x && center.x + footprint.x <= area.max.x &&
                center.z - footprint.z >= area.min.z && center.z + footprint.z <= area.max.z)
            {
                const float clearance = .002f;
                var inset = Vector3.Max(half - Vector3.one * clearance, Vector3.one * .001f);
                canPlace = Array.TrueForAll(Physics.OverlapBox(center, inset, rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide),
                    collider => collider == hit.collider || (collider.isTrigger && collider != workbenchFootprint));
            }
            ghostMaterial.SetColor("_BaseColor", canPlace ? new Color(.3f, .85f, .5f, .45f) : new Color(.95f, .22f, .2f, .5f));
            return canPlace;
        }

        internal bool Commit(GameState state) => canPlace && state.PlaceHomeItem(selected, preview.transform.position, quarterTurns);

        internal void End()
        {
            canPlace = false;
            if (preview != null)
            {
                preview.gameObject.SetActive(false);
                Destroy(preview.gameObject);
                preview = null;
            }
            if (ghostMaterial != null) Destroy(ghostMaterial);
            if (views.TryGetValue(selected, out var old)) old.gameObject.SetActive(true);
        }

        internal HomeAppliance CreateRinseView(HomeItem item, LootCatalog catalog)
        {
            // Use the same centered, upright model as free placement.
            item.placed = true;
            item.use = ApplianceUse.Idle;
            var view = Create(item, catalog, false);
            foreach (var collider in view.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            view.enabled = false;
            return view;
        }

        private HomeAppliance Create(HomeItem item, LootCatalog catalog, bool power)
        {
            var source = Array.Find(sources, entry => entry.key == SourceKey(item.key));
            var target = new GameObject(item.key + " home " + item.expedition);
            target.transform.SetParent(transform, false);
            var view = target.AddComponent<HomeAppliance>();
            if (ItemCache.IsFind(item.key) || item.key is LotteryTicket.Id or SearchItem.ShiftSheet || MechanicalFind.Supports(item.key))
            {
                var prefab = item.key == LotteryTicket.Id ? LotteryTicket.Prefab() :
                    item.key == SearchItem.ShiftSheet || MechanicalFind.Supports(item.key)
                        ? SearchItem.DisplayPrefab(item.key) : ItemCache.FindPrefab(item.key);
                var box = prefab.GetComponent<BoxCollider>();
                view.Configure(item.key, prefab, Vector3.one, box.center, box.size);
            }
            else if (HingeLamp(item) && item.IsRepaired && repairedLamp != null)
            {
                var original = source.prefab.GetComponent<BoxCollider>();
                view.Configure(item.key, repairedLamp, source.prefab.transform.localScale, original.center, original.size);
            }
            else
                view.Configure(item.key, source.prefab, source.scale, source.center, source.size);
            view.Apply(item, power, catalog);
            return view;
        }

        private static Quaternion Rotation(int quarterTurns) => Quaternion.Euler(0, quarterTurns * 90f, 0);
    }
}
