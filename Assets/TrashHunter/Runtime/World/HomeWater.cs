using UnityEngine;

namespace TrashHunter
{
    internal enum HomeWaterState { Broken, Closed, Open }

    public sealed class HomeWater : MonoBehaviour
    {
        [SerializeField] private Transform valve;
        [SerializeField] private Transform coupling;
        [SerializeField] private Transform inlet;
        [SerializeField] private Transform guide;
        [SerializeField] private Transform dock;
        [SerializeField] private Transform nozzle;
        [SerializeField] private LineRenderer hose;

        private readonly Vector3[] handPath = new Vector3[24];
        private Vector3[] dockPath;
        private const float Reach = 2.5f;
        private Camera handCamera;
        private HomeHoseJet jet;
        private Vector3? aimPoint;
        private HomeAppliance rinseView;
        private HomeItem rinseItem;
        private LampWash wash;
        private bool rinseComplete;
        private float retryWashAfter;

        internal bool HoldingHose => handCamera != null;
        internal bool CanTurnItem => HoldingHose && rinseView != null;

        internal void CheckReach()
        {
            if (HoldingHose && (handCamera.transform.position - dock.position).sqrMagnitude > Reach * Reach)
                Return();
        }

        internal void Apply(HomeWaterState state)
        {
            valve.localRotation = Quaternion.Euler(0, state == HomeWaterState.Open ? 90 : 0, 0);
            coupling.localPosition = inlet.localPosition + Vector3.up * (state == HomeWaterState.Broken ? 0 : .018f);
            if (state != HomeWaterState.Open)
                StopJet();
        }

        internal void Take(Camera camera)
        {
            dockPath ??= ReadDockPath();
            handCamera = camera;
            hose.positionCount = handPath.Length;
            UpdateHeldPose();
        }

        internal void Return()
        {
            StopJet();
            if (!HoldingHose) return;
            handCamera = null;
            nozzle.SetPositionAndRotation(dock.position, dock.rotation);
            hose.positionCount = dockPath.Length;
            hose.SetPositions(dockPath);
        }

        internal void StageRinse(HomeItem item, HomePlacement placement, LootCatalog catalog)
        {
            if (rinseView != null && rinseItem.Equals(item))
                return;
            ClearRinse();
            rinseItem = item;
            rinseView = placement.CreateRinseView(item, catalog);
            rinseView.transform.rotation = transform.parent.rotation;
            var model = rinseView.Model;
            Workbench.ShowSalvageParts(model, item);
            var grime = LootVisualState.ShowForRinse(model, item.key, item.Dirt, item.IsRepaired);
            SettleInBasin();
            if (grime != null)
                wash = new LampWash(model, grime);
        }

        internal void CheckRinseItem(GameState state)
        {
            if (rinseView != null && (!state.TryGetHomeItem(rinseItem, out var item) || item.installed || item.IsScrapped ||
                item.IsRepaired != rinseItem.IsRepaired ||
                item.Dirt != (rinseComplete ? DirtLevel.Clean : rinseItem.Dirt)))
                ClearRinse();
        }

        internal void TurnItem(Vector2 delta)
        {
            if (!CanTurnItem || delta == Vector2.zero)
                return;
            var target = rinseView.transform;
            // Keep the pivot on the basin and raise the lowest point clear of its floor.
            var bounds = rinseView.PlacementBounds;
            var pivot = target.TransformPoint(bounds.center);
            var view = handCamera.transform;
            target.RotateAround(pivot, Vector3.up, -delta.x * .48f);
            target.RotateAround(pivot, view.right, delta.y * .48f);
            SettleInBasin();
        }

        private void SettleInBasin()
        {
            var target = rinseView.transform;
            var bounds = rinseView.PlacementBounds;
            var center = target.TransformPoint(bounds.center);
            var floor = transform.parent.TransformPoint(0, .775f, 0);
            var renderers = rinseView.Model.GetComponentsInChildren<Renderer>();
            var bottom = float.PositiveInfinity;
            foreach (var renderer in renderers)
                if (!ItemGrime.IsOverlay(renderer))
                    bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            target.position += new Vector3(floor.x - center.x, floor.y - bottom, floor.z - center.z);
        }

        internal bool Spray(GameState state, LootCatalog catalog)
        {
            if (!HoldingHose || state.Snapshot.homeWater != HomeWaterState.Open)
            {
                StopJet();
                return false;
            }

            var view = handCamera.transform;
            Physics.SyncTransforms();
            var viewRay = new Ray(view.position, view.forward);
            var visibleSurface = Contact(viewRay, Reach, out var visible);
            aimPoint = visible.collider != null ? visible.point : viewRay.GetPoint(Reach);
            UpdateHeldPose();
            var outlet = nozzle.TransformPoint(0, 0, .084f);
            var offset = outlet - view.position;
            Contact(new Ray(view.position, offset.normalized), offset.magnitude, out var blockedOutlet);
            if (blockedOutlet.collider != null)
            {
                StopJet();
                return false;
            }

            // The camera supplies the aim point. The nozzle ray supplies the actual contact.
            var jetDirection = (aimPoint.Value - outlet).normalized;
            var streamRay = new Ray(outlet, jetDirection);
            var surface = Contact(streamRay, Reach, out var contact);
            var found = contact.collider != null;
            jet ??= new HomeHoseJet(transform);
            jet.Spray(outlet, found ? contact.point : streamRay.GetPoint(Reach), found ? contact.normal : null);
            if (visibleSurface == null || surface == null || rinseComplete || Time.time < retryWashAfter ||
                wash == null || !wash.Rinse(surface, contact, view.position, outlet))
                return false;

            rinseComplete = state.TreatHomeItem(rinseItem, HomeWork.Dirty);
            if (rinseComplete)
                ItemBrandMount.Show(rinseView.Model, rinseItem.brandId, DirtLevel.Clean, catalog[rinseItem.key].brandMarkingUnreadable);
            else
            {
                wash.RestoreFinalContact();
                retryWashAfter = Time.time + .6f;
            }
            return true;
        }

        private Transform Contact(Ray ray, float reach, out RaycastHit hit)
        {
            if (wash != null)
                return wash.HitVisible(ray, reach, out hit);
            Physics.Raycast(ray, out hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return null;
        }

        internal void StopJet()
        {
            aimPoint = null;
            jet?.Stop();
        }

        internal void ClearRinse()
        {
            if (rinseView == null)
                return;
            wash?.Dispose();
            wash = null;
            rinseView.gameObject.SetActive(false);
            Destroy(rinseView.gameObject);
            rinseView = null;
            rinseComplete = false;
            retryWashAfter = 0;
        }

        private void OnDisable() => Return();
        private void OnDestroy() => jet?.Dispose();

        private Vector3[] ReadDockPath()
        {
            var path = new Vector3[hose.positionCount];
            hose.GetPositions(path);
            return path;
        }

        private void LateUpdate()
        {
            if (HoldingHose) UpdateHeldPose();
        }

        private void UpdateHeldPose()
        {
            var view = handCamera.transform;
            var depth = aimPoint is { } aim ? Mathf.Clamp(Vector3.Dot(aim - view.position, view.forward) - .18f, .14f, .52f) : .52f;
            var grip = view.TransformPoint(.23f, -.19f, depth);
            var rotation = aimPoint.HasValue
                ? Quaternion.LookRotation(aimPoint.Value - grip, view.up)
                : view.rotation * Quaternion.Euler(8, -9, 0);
            nozzle.SetPositionAndRotation(grip, rotation);
            var end = nozzle.TransformPoint(0, 0, -.076f);
            var start = guide.position;
            var middle = (start + end) / 2 - Vector3.up * .86f;
            handPath[0] = inlet.position;
            for (int i = 1; i < handPath.Length; i++)
            {
                var t = (i - 1) / (float)(handPath.Length - 2);
                handPath[i] = Vector3.Lerp(Vector3.Lerp(start, middle, t), Vector3.Lerp(middle, end, t), t);
            }
            hose.SetPositions(handPath);
        }
    }
}
