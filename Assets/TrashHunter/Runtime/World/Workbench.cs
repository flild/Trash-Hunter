using UnityEngine;

namespace TrashHunter
{
    public sealed class Workbench : MonoBehaviour
    {
        [SerializeField] private Collider surface;
        [SerializeField] private Transform viewingPoint;
        [SerializeField] private GameObject intactLamp;
        [SerializeField] private GameObject crackedLamp;
        [SerializeField] private GameObject repairedLamp;
        [SerializeField] private GameObject turntable;
        [SerializeField] private BoxCollider repairRail;
        [SerializeField] private Renderer[] intactShell;
        [SerializeField] private Renderer[] crackedShell;
        [SerializeField] private Renderer[] repairedShell;
        [SerializeField] private Material safetyPaint;
        [SerializeField] private Material lampEnamel;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private GameObject displayed;
        private Quaternion displayRotation;
        private LampWash lampWash;
        private WorkbenchSurfaces crackedSurfaces;
        private HomeItem washingItem;
        private Transform cameraPose;
        private Vector3 roomPosition;
        private Quaternion roomRotation;
        private Vector3 railRestPosition;
        private Vector2 railGrabOffset;
        private float railDepth;

        internal bool HasManualWash => lampWash != null;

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

        internal bool GrabRepairRail(Camera camera, Vector2 pointer)
        {
            if (repairRail == null || !repairRail.gameObject.activeInHierarchy || !camera.pixelRect.Contains(pointer))
                return false;

            Physics.SyncTransforms();
            if (!repairRail.Raycast(camera.ScreenPointToRay(pointer), out _, camera.farClipPlane))
                return false;

            var center = camera.WorldToScreenPoint(repairRail.transform.position);
            railGrabOffset = (Vector2)center - pointer;
            railDepth = center.z;
            return true;
        }

        internal bool MoveRepairRail(Camera camera, Vector2 pointer)
        {
            var center = pointer + railGrabOffset;
            repairRail.transform.position = camera.ScreenToWorldPoint(new Vector3(center.x, center.y, railDepth));
            return camera.pixelRect.Contains(pointer) && PointsAtDamagedMount(camera, center);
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

        internal void Show(HomeItem item)
        {
            var model = item.key switch
            {
                "lamp-intact" => intactLamp,
                "lamp-cracked" or "lamp-a" => item.IsRepaired ? repairedLamp : crackedLamp,
                "turntable-rp07" => turntable,
                _ => null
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

            var manualWash = model != null && model == intactLamp && item.IsDirty;
            if (lampWash != null && (!manualWash || !washingItem.Equals(item)))
                ClearWash();

            var alternate = GameState.LayoutIndex(item.expedition) == 1;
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
            ClearWash();
            crackedSurfaces?.Dispose();
        }
    }

    internal sealed class WorkbenchSurfaces : System.IDisposable
    {
        private readonly MeshCollider[] surfaces;

        internal WorkbenchSurfaces(GameObject model)
        {
            var meshes = model.GetComponentsInChildren<MeshFilter>();
            surfaces = new MeshCollider[meshes.Length];
            for (var i = 0; i < meshes.Length; i++)
            {
                var probe = new GameObject("Workbench surface") { layer = 2 }; // Ignore Raycast
                probe.transform.SetParent(meshes[i].transform, false);
                surfaces[i] = probe.AddComponent<MeshCollider>();
                surfaces[i].sharedMesh = meshes[i].sharedMesh;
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
