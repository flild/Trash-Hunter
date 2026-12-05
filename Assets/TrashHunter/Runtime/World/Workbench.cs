using UnityEngine;

namespace TrashHunter
{
    public sealed class Workbench : MonoBehaviour
    {
        [System.Serializable]
        private struct StockModel
        {
            public string key;
            public GameObject view;
        }

        [SerializeField] private Collider surface;
        [SerializeField] private Transform viewingPoint;
        [SerializeField] private GameObject intactLamp;
        [SerializeField] private GameObject crackedLamp;
        [SerializeField] private GameObject repairedLamp;
        [SerializeField] private GameObject turntable;
        [SerializeField] private StockModel[] stockModels = System.Array.Empty<StockModel>();
        [SerializeField] private BoxCollider repairRail;
        [SerializeField] private Renderer[] intactShell;
        [SerializeField] private Renderer[] crackedShell;
        [SerializeField] private Renderer[] repairedShell;
        [SerializeField] private Material safetyPaint;
        [SerializeField] private Material lampEnamel;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private GameObject displayed;
        private Quaternion displayRotation;
        private WorkbenchInspection inspection;
        private LampWash lampWash;
        private WorkbenchSurfaces crackedSurfaces;
        private HomeItem washingItem;
        private Transform cameraPose;
        private Vector3 roomPosition;
        private Quaternion roomRotation;
        private Vector3 railRestPosition;
        private GameObject repairDial;
        private Vector3 dialRestPosition;
        private Vector3 dialRestScale;
        private Vector3 dialDisplayPosition;
        private Vector3 dialLocalCenter;
        private Transform dialMount;
        private MeshRenderer installedDial;
        private RadioTuning radioTuning;
        private Vector2 partGrabOffset;
        private float partDepth;

        internal bool HasManualWash => lampWash != null;
        internal bool CanTuneRadio => radioTuning != null;

        internal void TuneRadio(int direction) => radioTuning?.Tune(direction);

        internal bool BeginInspection(Camera camera)
        {
            if (displayed == null)
                return false;

            lampWash?.EndStroke();
            ShowRepairRail(false);
            HideRepairDial();
            inspection = new WorkbenchInspection(displayed.transform, camera);
            return true;
        }

        internal void MoveInspection(Vector2 delta, bool roll, float scroll) =>
            inspection.Move(delta, roll, scroll);

        internal void EndInspection()
        {
            inspection?.Restore();
            inspection = null;
        }

        private void Awake()
        {
            if (repairRail != null)
                railRestPosition = repairRail.transform.localPosition;
        }

        internal void RotateLamp(float delta)
        {
            if (delta == 0f)
                return;

            displayed.transform.Rotate(Vector3.up, -delta * 0.55f, Space.World);
            if (crackedSurfaces != null)
                Physics.SyncTransforms();
        }

        internal void EndWashingStroke() => lampWash.EndStroke();

        internal bool Wash(Camera camera, Vector2 pointer, bool freshPress) =>
            lampWash.Stroke(camera, pointer, freshPress);

        internal void RestoreFinalContact() => lampWash.RestoreFinalContact();

        internal bool PointsAtDamagedMount(Camera camera, Vector2 pointer)
        {
            if (displayed != crackedLamp || !camera.pixelRect.Contains(pointer))
                return false;

            if (crackedSurfaces == null)
            {
                crackedSurfaces = new WorkbenchSurfaces(crackedLamp);
                Physics.SyncTransforms();
            }

            var surface = crackedSurfaces.Hit(camera.ScreenPointToRay(pointer), camera.farClipPlane, out _);
            return surface != null &&
                surface.name is "Mount_Upper_Fragment" or "Mount_Lower_Fragment" or "Shade_Pivot.001";
        }

        internal void ShowRepairRail(bool visible)
        {
            if (repairRail == null || repairRail.gameObject.activeSelf == visible)
                return;

            ResetRepairRail();
            repairRail.gameObject.SetActive(visible);
        }

        internal bool ShowRepairDial(string key, Camera camera)
        {
            var model = FindStockModel(key);
            if (model == null || dialMount == null || installedDial == null)
                return false;
            if (repairDial == model)
                return true;

            HideRepairDial();
            repairDial = model;
            dialRestPosition = model.transform.localPosition;
            dialRestScale = model.transform.localScale;
            var radioBounds = VisibleBounds(displayed);
            model.SetActive(true);
            var dialBounds = VisibleBounds(model);
            var surfaceHeight = dialBounds.min.y;
            var installedSize = installedDial.bounds.size.magnitude;
            if (installedSize > 0f)
            {
                model.transform.localScale *= installedSize / dialBounds.size.magnitude;
                dialBounds = VisibleBounds(model);
            }
            var right = camera.transform.right;
            // Leave a gap between the radio and the loose part at the table's resting height.
            var side = radioBounds.center + right * (Vector3.Dot(radioBounds.extents + dialBounds.extents,
                new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z))) + 0.045f);
            side.y = surfaceHeight + dialBounds.extents.y;
            model.transform.position += side - dialBounds.center;
            dialDisplayPosition = model.transform.localPosition;
            dialLocalCenter = model.transform.InverseTransformPoint(side);
            return true;
        }

        internal void HideRepairDial()
        {
            if (repairDial == null)
                return;
            repairDial.SetActive(false);
            repairDial.transform.localPosition = dialRestPosition;
            repairDial.transform.localScale = dialRestScale;
            repairDial = null;
        }

        internal bool GrabRepairPart(Camera camera, Vector2 pointer)
        {
            if (!camera.pixelRect.Contains(pointer))
                return false;

            Vector3 center;
            if (repairDial != null)
            {
                var bounds = VisibleBounds(repairDial);
                center = camera.WorldToScreenPoint(bounds.center);
                if (!bounds.IntersectRay(camera.ScreenPointToRay(pointer)))
                    return false;
            }
            else
            {
                if (repairRail == null || !repairRail.gameObject.activeInHierarchy)
                    return false;
                Physics.SyncTransforms();
                if (!repairRail.Raycast(camera.ScreenPointToRay(pointer), out _, camera.farClipPlane))
                    return false;
                center = camera.WorldToScreenPoint(repairRail.transform.position);
            }

            partGrabOffset = (Vector2)center - pointer;
            partDepth = center.z;
            return true;
        }

        internal bool MoveRepairPart(Camera camera, Vector2 pointer)
        {
            var center = pointer + partGrabOffset;
            var position = camera.ScreenToWorldPoint(new Vector3(center.x, center.y, partDepth));
            if (repairDial != null)
            {
                var part = repairDial.transform;
                part.position += position - part.TransformPoint(dialLocalCenter);
                var mount = camera.WorldToScreenPoint(dialMount.position);
                var tolerance = camera.pixelHeight * 0.016f;
                return camera.pixelRect.Contains(pointer) && mount.z > 0f &&
                    (center - (Vector2)mount).sqrMagnitude <= tolerance * tolerance;
            }

            repairRail.transform.position = position;
            return camera.pixelRect.Contains(pointer) && PointsAtDamagedMount(camera, center);
        }

        internal void ResetRepairPart()
        {
            if (repairDial != null)
                repairDial.transform.localPosition = dialDisplayPosition;
            else
                ResetRepairRail();
        }

        internal void ResetRepairRail() => repairRail.transform.localPosition = railRestPosition;

        internal bool IsPointedAt(Camera camera, Vector2 position) =>
            surface.Raycast(camera.ScreenPointToRay(position), out _, camera.farClipPlane);

        internal void FrameStock(Camera camera)
        {
            var position = transform.TransformPoint(new Vector3(0f, 0.86f, -3.75f));
            var target = transform.TransformPoint(new Vector3(0f, -0.9f, 0f));
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        }

        internal void Focus(Camera camera)
        {
            cameraPose = camera.transform;
            roomPosition = cameraPose.localPosition;
            roomRotation = cameraPose.localRotation;
            cameraPose.SetPositionAndRotation(viewingPoint.position, viewingPoint.rotation);
        }

        internal void Show(HomeItem item, bool brandUnreadable)
        {
            var model = item.key switch
            {
                "lamp-intact" => intactLamp,
                "lamp-cracked" or "lamp-a" => item.IsRepaired ? repairedLamp : crackedLamp,
                "turntable-rp07" => turntable,
                _ => FindStockModel(item.key)
            };
            if (displayed != model)
            {
                var mountRotation = displayed != null && displayed == crackedLamp && model == repairedLamp
                    ? crackedLamp.transform.rotation : (Quaternion?)null;
                HideModel();
                displayed = model;
                if (displayed != null)
                {
                    displayRotation = displayed.transform.localRotation;
                    if (mountRotation.HasValue)
                        displayed.transform.rotation = mountRotation.Value;
                    displayed.SetActive(true);
                }
            }

            if (model != null && RadioInspection.AppliesTo(item.key))
                ShowRadio(model, item);

            var manualWash = model != null && model == intactLamp && item.IsDirty;
            if (lampWash != null && (!manualWash || !washingItem.Equals(item)))
                ClearWash();

            var alternate = GameState.LayoutIndex(item.expedition) == 1;
            if (model != null)
            {
                LootVisualState.Show(model, item.Dirt, item.IsRepaired);
                ItemBrandMount.Show(model, item.brandId, item.Dirt, brandUnreadable);
            }
            if (model != null && model == intactLamp)
            {
                ApplyFinish(intactShell, alternate ? safetyPaint : lampEnamel, DirtLevel.Clean);
                if (manualWash && lampWash == null)
                {
                    washingItem = item;
                    lampWash = new LampWash(model, intactShell, item.Dirt);
                }
            }
            else if (model != null && (model == repairedLamp || model == crackedLamp))
                ApplyFinish(item.IsRepaired ? repairedShell : crackedShell,
                    alternate ? lampEnamel : safetyPaint, item.Dirt);
        }

        private GameObject FindStockModel(string key) =>
            System.Array.Find(stockModels, model => model.key == key).view;

        private void ShowRadio(GameObject model, HomeItem item)
        {
            var radio = model.transform.Find("RadioSV17");
            if (radio == null)
                return;
            var knob = RadioTuning.FindKnob(radio.gameObject);
            if (knob == null)
                return;

            knob.gameObject.SetActive(item.key != "radio-b" || item.IsRepaired);
            dialMount = radio.Find("InteractionPoints/TuningKnobMount");
            installedDial = knob.GetComponentInChildren<MeshRenderer>(true);
            if (knob.gameObject.activeSelf && radioTuning == null)
                radioTuning = new RadioTuning(radio.gameObject, knob);
        }

        private static Bounds VisibleBounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        internal static void ApplyFinish(Renderer[] renderers, Material finish, DirtLevel dirt)
        {
            var properties = new MaterialPropertyBlock();
            if (dirt != DirtLevel.Clean)
                properties.SetColor(BaseColor, DirtAppearance.Tint(finish.GetColor(BaseColor), dirt));
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = finish;
                renderer.SetPropertyBlock(properties);
            }
        }

        internal void Close()
        {
            EndInspection();
            ShowRepairRail(false);
            HideModel();

            if (cameraPose != null)
            {
                cameraPose.SetLocalPositionAndRotation(roomPosition, roomRotation);
                cameraPose = null;
            }
        }

        private void HideModel()
        {
            HideRepairDial();
            radioTuning?.Dispose();
            radioTuning = null;
            dialMount = null;
            installedDial = null;
            ClearWash();
            crackedSurfaces?.Dispose();
            crackedSurfaces = null;
            if (displayed == null)
                return;

            displayed.SetActive(false);
            displayed.transform.localRotation = displayRotation;
            displayed = null;
        }

        private void ClearWash()
        {
            lampWash?.Dispose();
            lampWash = null;
        }

        private void OnDestroy()
        {
            radioTuning?.Dispose();
            ClearWash();
            crackedSurfaces?.Dispose();
        }
    }

    internal sealed class WorkbenchSurfaces : System.IDisposable
    {
        private readonly System.Collections.Generic.List<MeshCollider> surfaces = new();

        internal WorkbenchSurfaces(GameObject model)
        {
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.GetComponentInParent<ItemBrandMount>() != null)
                    continue;
                var probe = new GameObject("Workbench surface") { layer = 2 }; // Ignore Raycast
                probe.transform.SetParent(mesh.transform, false);
                var surface = probe.AddComponent<MeshCollider>();
                surface.sharedMesh = mesh.sharedMesh;
                surfaces.Add(surface);
            }
        }

        internal Transform Hit(Ray ray, float distance, out Vector3 position)
        {
            Transform surface = null;
            position = Vector3.zero;
            foreach (var candidate in surfaces)
            {
                if (candidate.Raycast(ray, out var hit, distance) && (surface == null || hit.distance < distance))
                {
                    surface = candidate.transform.parent;
                    position = hit.point;
                    distance = hit.distance;
                }
            }

            return surface;
        }

        internal bool Project(Transform surface, Ray ray, out RaycastHit hit)
        {
            foreach (var candidate in surfaces)
                if (candidate.transform.parent == surface)
                    return candidate.Raycast(ray, out hit, 2f);
            hit = default;
            return false;
        }

        public void Dispose()
        {
            foreach (var surface in surfaces)
            {
                surface.gameObject.SetActive(false);
                Object.Destroy(surface.gameObject);
            }
        }
    }
}
