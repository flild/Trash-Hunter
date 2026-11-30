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
        [SerializeField] private Renderer[] intactShell;
        [SerializeField] private Renderer[] crackedShell;
        [SerializeField] private Renderer[] repairedShell;
        [SerializeField] private Material safetyPaint;
        [SerializeField] private Material lampEnamel;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private GameObject displayed;
        private Quaternion displayRotation;
        private LampWash lampWash;
        private HomeItem washingItem;
        private Transform cameraPose;
        private Vector3 roomPosition;
        private Quaternion roomRotation;

        internal bool HasManualWash => lampWash != null;

        internal void RotateLamp(float delta) =>
            displayed.transform.Rotate(Vector3.up, -delta * 0.55f, Space.World);

        internal void EndWashingStroke() => lampWash.EndStroke();

        internal bool Wash(Camera camera, Vector2 pointer, bool freshPress) =>
            lampWash.Stroke(camera, pointer, freshPress);

        internal void RestoreFinalContact() => lampWash.RestoreFinalContact();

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
                HideModel();
                displayed = model;
                if (displayed != null)
                {
                    displayRotation = displayed.transform.localRotation;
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

        private void OnDestroy() => ClearWash();
    }
}
