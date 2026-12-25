using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TrashHunter
{
    internal sealed class ItemGrime : MonoBehaviour
    {
        private readonly List<Patch> patches = new();
        private DirtLevel shown;

        internal static bool HasAuthoredPatches(string key) =>
            key is "lamp-intact" or "handheld-radio-a" or "electric-kettle-a";

        internal static bool IsOverlay(Renderer renderer) => renderer.name == Patch.OverlayName;

        internal static ItemGrime Show(GameObject model, string key, DirtLevel dirt, bool includeModelPatches = false)
        {
            if (!HasAuthoredPatches(key) && !includeModelPatches)
                return null;

            var grime = model.GetComponent<ItemGrime>();
            if (grime == null && dirt != DirtLevel.Clean)
                grime = model.AddComponent<ItemGrime>();
            if (grime != null)
            {
                // Sale display can instantiate a view that already has generated children.
                if (grime.patches.Count == 0)
                {
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!IsOverlay(renderer))
                            continue;
                        renderer.gameObject.SetActive(false);
                        Destroy(renderer.gameObject);
                    }
                    if (dirt != DirtLevel.Clean)
                    {
                        if (HasAuthoredPatches(key))
                            grime.BuildAuthored(key);
                        else
                            grime.BuildFromModel();
                        grime.shown = DirtLevel.Clean;
                    }
                }
                grime.SetDirt(dirt);
            }
            return grime != null && grime.patches.Count > 0 ? grime : null;
        }

#if UNITY_EDITOR
        private const float PreviewRinseSeconds = 1.8f;
        private readonly List<Patch> animatedPatches = new();
        private float previewRinseTime;
        private Coroutine hidePreview;
        internal float PreviewRinseProgress => previewRinseTime / PreviewRinseSeconds;
        internal bool HasPreviewDirt => shown == DirtLevel.Heavy && previewRinseTime < PreviewRinseSeconds;

        internal static void SoilPreview(SearchItem item)
        {
            var key = item.Id == "lamp-power-open" ? "lamp-intact" : item.Id;
            var grime = Show(item.gameObject, key, DirtLevel.Heavy, includeModelPatches: true);
            if (grime == null)
                return;
            if (grime.hidePreview != null)
            {
                grime.StopCoroutine(grime.hidePreview);
                grime.hidePreview = null;
            }
            grime.previewRinseTime = 0f;
            grime.ResetContacts();
        }

        internal void RinsePreview(float seconds)
        {
            if (!HasPreviewDirt)
                return;

            previewRinseTime = Mathf.Min(PreviewRinseSeconds, previewRinseTime + seconds);
            foreach (var patch in patches)
                patch.RinsePreview(PreviewRinseProgress);
            if (!HasPreviewDirt)
                hidePreview = StartCoroutine(HideDryPreview());
        }

        private System.Collections.IEnumerator HideDryPreview()
        {
            yield return new WaitForSeconds(4f);
            SetDirt(DirtLevel.Clean);
            hidePreview = null;
        }

        private void OnDisable()
        {
            if (hidePreview == null)
                return;
            StopCoroutine(hidePreview);
            hidePreview = null;
            SetDirt(DirtLevel.Clean);
        }

        private void LateUpdate()
        {
            foreach (var patch in animatedPatches)
                patch.UpdatePose();
        }
#endif

        private void BuildFromModel()
        {
            // Use large opaque exterior parts and keep the original materials intact.
            var parts = GetComponentsInChildren<Renderer>()
                .Where(part => part.enabled && !IsOverlay(part) && part.GetComponentInParent<ItemBrandMount>() == null &&
                    MeshOf(part) != null &&
                    part.sharedMaterials.Any(material => material != null && material.renderQueue < (int)RenderQueue.Transparent))
                .Select(part => (renderer: part, size: ModelSize(part)))
                .OrderByDescending(part => FaceArea(part.size))
                .Take(3).ToArray();
            if (parts.Length == 0)
                return;
            var minimumArea = FaceArea(parts[0].size) * .18f;
            foreach (var (part, size) in parts)
            {
                // Deep service openings leave too little clearance for the nozzle.
                if (FaceArea(size) < minimumArea || part.name is "CoverRecess" or "BatteryWell")
                    continue;
                var side = size.x < size.z ? Vector3.right : Vector3.forward;
                var flat = size.y < Mathf.Min(size.x, size.z) * .35f;
                Add(flat ? Vector3.up : side, new(.04f, -.06f), new(.82f, .8f));
                Add(flat ? Vector3.down : -side, new(-.07f, .04f), new(.8f, .76f));
                if (part.name == "CassetteHousing")
                    Add(Vector3.up, new(-.24f, 0), new(.38f, .72f), heavy: true);
                else if (!flat)
                    Add(Vector3.up, Vector2.zero, Vector2.one * .88f, heavy: true);

                void Add(Vector3 normal, Vector2 offset, Vector2 scale, bool heavy = false)
                {
                    var patch = new Patch(part, transform, normal, offset, scale, heavy, exterior: true);
                    patches.Add(patch);
#if UNITY_EDITOR
                    if (part is SkinnedMeshRenderer)
                        animatedPatches.Add(patch);
#endif
                }
            }

            Vector3 ModelSize(Renderer part) => new(
                Patch.Extent(part, transform.right), Patch.Extent(part, transform.up),
                Patch.Extent(part, transform.forward));

            static float FaceArea(Vector3 size) =>
                Mathf.Max(Mathf.Abs(size.x * size.y), Mathf.Abs(size.x * size.z), Mathf.Abs(size.y * size.z));
        }

        private static Mesh MeshOf(Renderer part) =>
#if UNITY_EDITOR
            part is SkinnedMeshRenderer skinned ? skinned.sharedMesh :
#endif
            part.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;

        private void BuildAuthored(string key)
        {
            var surfaces = GetComponentsInChildren<MeshRenderer>(true);
            switch (key)
            {
                case "lamp-intact":
                    Add("Base_Lower", Vector3.back, new(-.17f, 0), new(.32f, .4f));
                    Add("Shade_Enamel", Vector3.back, new(-.27f, .14f), new(.33f, .35f));
                    Add("Shade_Enamel", Vector3.up, new(.01f, .02f), new(.59f, .67f), heavy: true);
                    Add("Base_Lower", Vector3.forward, new(.22f, 0), new(.35f, .4f), heavy: true);
                    break;
                case "handheld-radio-a":
                    Add("RadioCase", Vector3.back, new(-.21f, -.15f), new(.54f, .50f));
                    Add("RadioCase", Vector3.up, new(.18f, .13f), new(.57f, .57f));
                    Add("RadioCase", Vector3.forward, new(.12f, -.12f), new(.65f, .65f), heavy: true);
                    break;
                case "electric-kettle-a":
                    Add("KettleHousing", Vector3.back, new(-.04f, -.16f), new(.57f, .54f));
                    Add("KettleHousing", Vector3.right, new(.04f, .11f), new(.5f, .48f));
                    Add("KettleLid", Vector3.up, new(-.05f, .02f), new(.56f, .60f), heavy: true);
                    break;
            }

            void Add(string name, Vector3 normal, Vector2 offset, Vector2 size, bool heavy = false)
            {
                var part = Array.Find(surfaces, surface => surface.name == name);
                if (part != null)
                    patches.Add(new Patch(part, transform, normal, offset, size, heavy, exterior: key == "handheld-radio-a"));
            }
        }

        private void SetDirt(DirtLevel dirt)
        {
            if (shown == dirt)
                return;
            shown = dirt;
            ResetContacts();
        }

        internal Patch[] BeginContacts(WorkbenchSurfaces surfaces)
        {
            var active = patches.FindAll(patch => patch.Surface.gameObject.activeInHierarchy && patch.IsVisible(shown)).ToArray();
            foreach (var patch in active)
                patch.ProjectContacts(surfaces);
            return active;
        }

        internal void ResetContacts()
        {
            foreach (var patch in patches)
                patch.Reset(shown);
        }

        private void OnDestroy()
        {
            foreach (var patch in patches)
                patch.ReleaseMask();
        }

        internal sealed class Patch
        {
            internal const string OverlayName = "Grime overlay";
            private const int Columns = 7;
            private const int Rows = 5;
            private const string Pattern =
                "  ###  " +
                " #### #" +
                "#######" +
                " ######" +
                "  ## # ";
            private const float BrushRadius = .022f;
            private const float MinimumFacing = .22f;
            private static readonly int Mask = Shader.PropertyToID("_GrimeMask");
            private static readonly int Density = Shader.PropertyToID("_GrimeDensity");
            private static readonly int PlaneU = Shader.PropertyToID("_GrimeU");
            private static readonly int PlaneV = Shader.PropertyToID("_GrimeV");
            private static readonly int PlaneNormal = Shader.PropertyToID("_GrimeNormal");
            private static readonly ulong InitialCells = PatternCells();
            private static Material coating;
            private static Texture2D dryMask;

            private readonly Renderer overlay;
#if UNITY_EDITOR
            private readonly SkinnedMeshRenderer sourceSkin;
            private readonly SkinnedMeshRenderer overlaySkin;
#endif
            private readonly MaterialPropertyBlock properties = new();
            private readonly bool heavy;
            private readonly bool exterior;
            private readonly Vector3 stepU;
            private readonly Vector3 stepV;
            private readonly Vector3 center;
            private readonly Vector3 normal;
            private readonly Vector3[] centers = new Vector3[Pattern.Length];
            private ulong cells;
            private Texture2D contactMask;
            private bool uploadPending;

            internal Transform Surface { get; }
            internal bool IsClean => cells == 0;

            internal Patch(Renderer part, Transform model, Vector3 face, Vector2 offset, Vector2 size, bool heavy,
                bool exterior = false)
            {
                this.heavy = heavy;
                this.exterior = exterior;
                Surface = part.transform;
                var mark = new GameObject(OverlayName);
                mark.transform.SetParent(Surface, false);
                mark.layer = part.gameObject.layer;
                var mesh = MeshOf(part);
#if UNITY_EDITOR
                if (part is SkinnedMeshRenderer skin)
                {
                    sourceSkin = skin;
                    overlaySkin = mark.AddComponent<SkinnedMeshRenderer>();
                    overlaySkin.sharedMesh = mesh;
                    overlaySkin.bones = skin.bones;
                    overlaySkin.rootBone = skin.rootBone;
                    overlaySkin.localBounds = skin.localBounds;
                    overlaySkin.quality = skin.quality;
                    overlay = overlaySkin;
                    UpdatePose();
                }
                else
#endif
                {
                    mark.AddComponent<MeshFilter>().sharedMesh = mesh;
                    overlay = mark.AddComponent<MeshRenderer>();
                }
                overlay.shadowCastingMode = ShadowCastingMode.Off;
                var materials = new Material[mesh.subMeshCount];
                Array.Fill(materials, Coating());
                overlay.sharedMaterials = materials;

                var direction = model.TransformDirection(face);
                var u = Mathf.Abs(face.x) > .5f ? model.forward : model.right;
                var v = Vector3.Cross(direction, u);
                var centerWS = Surface.TransformPoint(part.localBounds.center);
                var width = Extent(part, u);
                var height = Extent(part, v);
                centerWS += u * (offset.x * width) + v * (offset.y * height);
                width = Mathf.Max(.001f, width * size.x);
                height = Mathf.Max(.001f, height * size.y);

                var matrix = Surface.localToWorldMatrix.transpose;
                normal = matrix.MultiplyVector(direction).normalized;
                center = Surface.InverseTransformPoint(centerWS);
                stepU = Surface.InverseTransformVector(u * (width / Columns));
                stepV = Surface.InverseTransformVector(v * (height / Rows));
                properties.SetVector(PlaneU, Plane(matrix.MultiplyVector(u / width)));
                properties.SetVector(PlaneV, Plane(matrix.MultiplyVector(v / height)));
                properties.SetVector(PlaneNormal, normal);

                Vector4 Plane(Vector3 gradient) => new(gradient.x, gradient.y, gradient.z, .5f - Vector3.Dot(center, gradient));
            }

            internal static float Extent(Renderer part, Vector3 axis)
            {
                var half = part.localBounds.extents;
                var gradient = part.transform.localToWorldMatrix.transpose.MultiplyVector(axis);
                return 2 * Vector3.Dot(half, new Vector3(Mathf.Abs(gradient.x), Mathf.Abs(gradient.y), Mathf.Abs(gradient.z)));
            }

            internal bool IsVisible(DirtLevel dirt) => dirt != DirtLevel.Clean && (!heavy || dirt == DirtLevel.Heavy);

            internal void Reset(DirtLevel dirt)
            {
                ReleaseMask();
                cells = InitialCells;
                overlay.gameObject.SetActive(IsVisible(dirt));
                properties.SetFloat(Density, dirt == DirtLevel.Heavy ? .92f : .69f);
                ApplyMask(dryMask);
            }

            internal void ProjectContacts(WorkbenchSurfaces surfaces)
            {
                var origin = center - (Columns * stepU + Rows * stepV) * .5f;
                var direction = WorldNormal;
                for (var i = 0; i < Pattern.Length; i++)
                {
                    var bit = 1UL << i;
                    if ((cells & bit) == 0)
                        continue;
                    var cell = origin + stepU * (i % Columns + .5f) + stepV * (i / Columns + .5f);
                    var ray = new Ray(Surface.TransformPoint(cell) + direction, -direction);
                    var projected = exterior
                        ? surfaces.HitContact(ray, 2f, out var hit) == Surface
                        : surfaces.Project(Surface, ray, out hit);
                    if (projected && Vector3.Dot(direction, hit.normal) > MinimumFacing)
                        centers[i] = Surface.InverseTransformPoint(hit.point);
                    else
                        ChangeCell(i, dirty: false, wetSince: 0);
                }
                Flush();
            }

            internal ulong Wipe(Vector3 worldPosition, Vector3 hitNormal) => WipeVisible(worldPosition, hitNormal, null);

            internal ulong WipeVisible(Vector3 worldPosition, Vector3 hitNormal, Func<Vector3, bool> visible)
            {
                if (Vector3.Dot(WorldNormal, hitNormal) <= MinimumFacing)
                    return 0;
                var removed = 0UL;
                for (var i = 0; i < centers.Length; i++)
                {
                    var bit = 1UL << i;
                    if ((cells & bit) == 0)
                        continue;
                    var point = Surface.TransformPoint(centers[i]);
                    if ((point - worldPosition).sqrMagnitude > BrushRadius * BrushRadius ||
                        visible != null && !visible(point))
                        continue;
                    removed |= bit;
                    ChangeCell(i, dirty: false, wetSince: Mathf.Max(.001f, Time.time));
                }
                return removed;
            }

            internal void Restore(ulong previous)
            {
                for (var i = 0; i < Pattern.Length; i++)
                    if ((previous & (1UL << i)) != 0)
                        ChangeCell(i, dirty: true, wetSince: 0);
                Flush();
            }

            internal void Flush()
            {
                if (!uploadPending)
                    return;
                contactMask.Apply(false, false);
                uploadPending = false;
            }

#if UNITY_EDITOR
            internal void UpdatePose()
            {
                if (!overlaySkin.gameObject.activeInHierarchy)
                    return;
                for (var index = 0; index < sourceSkin.sharedMesh.blendShapeCount; index++)
                    overlaySkin.SetBlendShapeWeight(index, sourceSkin.GetBlendShapeWeight(index));
            }

            internal void RinsePreview(float progress)
            {
                var cleared = Mathf.CeilToInt(progress * Pattern.Length);
                for (var index = 0; index < cleared; index++)
                {
                    if ((cells & (1UL << index)) != 0)
                        ChangeCell(index, dirty: false, wetSince: Mathf.Max(.001f, Time.time));
                }
                Flush();
            }
#endif

            private void ChangeCell(int index, bool dirty, float wetSince)
            {
                if (contactMask == null)
                {
                    contactMask = MakeMask("Item grime contacts");
                    ApplyMask(contactMask);
                }
                var bit = 1UL << index;
                cells = dirty ? cells | bit : cells & ~bit;
                contactMask.SetPixel(index % Columns, index / Columns, new Color(dirty ? 1 : 0, wetSince, wetSince > 0 ? 1 : 0));
                uploadPending = true;
            }

            private void ApplyMask(Texture2D mask)
            {
                properties.SetTexture(Mask, mask);
                overlay.SetPropertyBlock(properties);
            }

            internal void ReleaseMask()
            {
                if (contactMask == null)
                    return;
                Object.Destroy(contactMask);
                contactMask = null;
                uploadPending = false;
            }

            private static Material Coating()
            {
                if (coating != null)
                    return coating;
                dryMask = MakeMask("Unwashed grime");
                dryMask.Apply(false, true);
                coating = new Material(Shader.Find("TrashHunter/ItemGrime")) { name = "Item grime" };
                return coating;
            }

            private static Texture2D MakeMask(string name)
            {
                var texture = new Texture2D(Columns, Rows, TextureFormat.RGBAFloat, false, true)
                {
                    name = name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                for (var i = 0; i < Pattern.Length; i++)
                    texture.SetPixel(i % Columns, i / Columns, new Color(Pattern[i] == '#' ? 1 : 0, 0, 0));
                return texture;
            }

            private static ulong PatternCells()
            {
                var mask = 0UL;
                for (var index = 0; index < Pattern.Length; index++)
                    if (Pattern[index] == '#')
                        mask |= 1UL << index;
                return mask;
            }

            private Vector3 WorldNormal => Surface.worldToLocalMatrix.transpose.MultiplyVector(normal).normalized;
        }
    }
}
