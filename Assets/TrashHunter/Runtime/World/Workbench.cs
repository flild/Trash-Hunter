using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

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
        private GameObject ticketModel;
        private GameObject shiftSheetModel;
        private GameObject childhoodPhotoModel;
        private GameObject tapeMeasureModel;
        private GameObject handCounterModel;
        private Quaternion displayRotation;
        private WorkbenchInspection inspection;
        private LampPowerDiagnosis powerDiagnosis;
        private LampWash lampWash;
        private WorkbenchSurfaces crackedSurfaces;
        private WorkbenchSurfaces extractionSurfaces;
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
        private Transform repairGuide;
        private Material repairGuideMaterial;
        private RadioTuning radioTuning;
        private Vector2 partGrabOffset;
        private float partDepth;

        internal bool HasManualWash => lampWash != null;
        internal bool CanTuneRadio => radioTuning != null;
        internal GameObject RepairedLamp => repairedLamp;
        internal GameObject DisplayedTicket => ticketModel;
        internal MechanicalFind DisplayedMechanical => displayed != null ? displayed.GetComponent<MechanicalFind>() : null;
        internal PowerDiagnosisStep PowerStep => powerDiagnosis.Step;

        internal bool BeginPowerDiagnosis(Camera camera)
        {
            if (displayed != intactLamp || !LampPowerDiagnosis.HasParts(displayed) || !BeginInspection(camera))
                return false;
            powerDiagnosis = new LampPowerDiagnosis(displayed);
            return true;
        }

        internal string DiagnosePower(Camera camera, Vector2 pointer, BenchDiagnosticTool tool) =>
            powerDiagnosis.Interact(camera, pointer, tool);

        internal void EndPowerDiagnosis()
        {
            powerDiagnosis?.Dispose();
            powerDiagnosis = null;
            EndInspection();
        }

        internal void TuneRadio(int direction) => radioTuning?.Tune(direction);

        internal bool BeginInspection(Camera camera)
        {
            if (displayed == null)
                return false;

            lampWash?.EndStroke();
            HideRepairPart();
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

        internal bool PointsAtExtractablePart(Camera camera, Vector2 pointer, HomeItem item)
        {
            if (displayed == null || !camera.pixelRect.Contains(pointer)) return false;
            extractionSurfaces ??= new WorkbenchSurfaces(displayed);
            Physics.SyncTransforms();
            var hit = extractionSurfaces.Hit(camera.ScreenPointToRay(pointer), camera.farClipPlane, out _);
            if (hit == null) return false;
            if (RadioInspection.AppliesTo(item.key))
            {
                var knob = RadioTuning.FindKnob(displayed);
                return knob != null && (hit == knob || hit.IsChildOf(knob));
            }
            return IsMountPiece(hit);
        }

        private static bool IsMountPiece(Transform part) => part.name == "Mount_Intact_Eye" || IsInstalledRailPiece(part);

        private static bool IsInstalledRailPiece(Transform part) => part.name is "Replacement_Rail" or
            "Rail_Fastening_Tab" or "Rail_Fastening_Tab.001" or "Rail_Rivet" or "Rail_Rivet.001";

        internal static void ShowSalvageParts(GameObject model, HomeItem item)
        {
            if (HomeAppliance.IsFoldingLamp(item.key))
                foreach (var part in model.GetComponentsInChildren<Transform>(true))
                    if (IsMountPiece(part)) part.gameObject.SetActive(!item.IsScrapped);
            if (RadioInspection.AppliesTo(item.key) && RadioTuning.FindKnob(model) is { } knob)
                knob.gameObject.SetActive(!item.IsScrapped && (item.key != "radio-b" || item.IsRepaired));
        }

        internal bool ShowRepairRail()
        {
            if (repairRail == null || displayed != crackedLamp || repairedLamp == null)
                return false;
            if (repairRail.gameObject.activeSelf)
                return true;

            var pieces = repairedLamp.GetComponentsInChildren<MeshFilter>(true)
                .Where(mesh => IsInstalledRailPiece(mesh.transform)).ToArray();
            var rail = pieces.FirstOrDefault(mesh => mesh.name == "Replacement_Rail");
            if (rail == null)
                return false;

            ShowRepairGuide(repairedLamp.transform, rail.transform.position, pieces);
            ResetRepairRail();
            repairRail.gameObject.SetActive(true);
            return true;
        }

        internal bool ShowRepairDial(string key, Camera camera)
        {
            var model = FindStockModel(key);
            if (model == null || dialMount == null || installedDial == null)
                return false;
            if (repairDial == model)
                return true;

            HideRepairPart();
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
            var dialMeshes = RadioTuning.FindKnob(displayed).GetComponentsInChildren<MeshFilter>(true);
            ShowRepairGuide(displayed.transform, dialMount.position, dialMeshes);
            return true;
        }

        internal void HideRepairPart()
        {
            if (repairDial != null)
            {
                repairDial.SetActive(false);
                repairDial.transform.localPosition = dialRestPosition;
                repairDial.transform.localScale = dialRestScale;
                repairDial = null;
            }
            if (repairRail != null && repairRail.gameObject.activeSelf)
            {
                ResetRepairRail();
                repairRail.gameObject.SetActive(false);
            }
            if (repairGuide != null)
            {
                repairGuide.gameObject.SetActive(false);
                Destroy(repairGuide.gameObject);
                repairGuide = null;
            }
        }

        private void ShowRepairGuide(Transform source, Vector3 mount, MeshFilter[] pieces)
        {
            if (repairGuideMaterial == null)
            {
                repairGuideMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                repairGuideMaterial.SetFloat("_Surface", 1);
                repairGuideMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                repairGuideMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                repairGuideMaterial.SetFloat("_ZWrite", 0);
                repairGuideMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                repairGuideMaterial.EnableKeyword("_EMISSION");
                repairGuideMaterial.renderQueue = (int)RenderQueue.Transparent;
            }
            repairGuide = new GameObject("Repair guide").transform;
            repairGuide.SetParent(displayed.transform, false);
            repairGuide.localPosition = source.InverseTransformPoint(mount);
            foreach (var piece in pieces)
            {
                var view = new GameObject(piece.name + " guide");
                view.transform.SetParent(repairGuide, false);
                var pose = source.worldToLocalMatrix * piece.transform.localToWorldMatrix;
                view.transform.SetLocalPositionAndRotation(pose.GetPosition() - repairGuide.localPosition, pose.rotation);
                view.transform.localScale = pose.lossyScale;
                view.AddComponent<MeshFilter>().sharedMesh = piece.sharedMesh;
                var renderer = view.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(repairGuideMaterial, piece.sharedMesh.subMeshCount).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            TintRepairGuide(false);
        }

        internal bool GrabRepairPart(Camera camera, Vector2 pointer)
        {
            if (repairGuide == null || !camera.pixelRect.Contains(pointer))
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
            }
            else
                repairRail.transform.position = position;

            var mount = camera.WorldToScreenPoint(repairGuide.position);
            var tolerance = camera.pixelHeight * 0.016f;
            var fits = camera.pixelRect.Contains(pointer) && camera.pixelRect.Contains(mount) && mount.z > 0f &&
                (center - (Vector2)mount).sqrMagnitude <= tolerance * tolerance;
            TintRepairGuide(fits);
            return fits;
        }

        internal void ResetRepairPart()
        {
            TintRepairGuide(false);
            if (repairDial != null)
                repairDial.transform.localPosition = dialDisplayPosition;
            else
                ResetRepairRail();
        }

        private void TintRepairGuide(bool fits)
        {
            var color = fits ? new Color(.36f, 1f, .54f, .75f) : new Color(.24f, .85f, 1f, .68f);
            repairGuideMaterial.SetColor(BaseColor, color);
            repairGuideMaterial.SetColor("_EmissionColor", color * .8f);
        }

        private void ResetRepairRail() => repairRail.transform.localPosition = railRestPosition;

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
                "lamp-power-open" => intactLamp,
                "lamp-cracked" or "lamp-a" => item.IsRepaired || item.IsScrapped ? repairedLamp : crackedLamp,
                "turntable-rp07" => turntable,
                LotteryTicket.Id => TicketModel(),
                SearchItem.ShiftSheet => PrefabModel(item.key, ref shiftSheetModel),
                SearchItem.ChildhoodPhoto => PrefabModel(item.key, ref childhoodPhotoModel),
                MechanicalFind.Tape => PrefabModel(MechanicalFind.Tape, ref tapeMeasureModel),
                MechanicalFind.Counter => PrefabModel(MechanicalFind.Counter, ref handCounterModel),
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

            var manualWash = model != null && model == intactLamp && item.IsDirty && !item.IsScrapped;
            if (lampWash != null && (!manualWash || !washingItem.Equals(item)))
                ClearWash();

            var alternate = GameState.LayoutIndex(item.expedition) == 1;
            ItemGrime grime = null;
            if (model != null)
            {
                ItemCache.ShowOpened(model, item.key, item.cache.opened);
                item.ticket.Show(model, item.key, item.expedition);
                if (model.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.Restore(item.tally);
                grime = LootVisualState.Show(model, item.key, item.Dirt, item.IsRepaired && item.key != "lamp-power-open");
                ShowSalvageParts(model, item);
                ItemBrandMount.Show(model, item.brandId, item.Dirt, brandUnreadable);
            }
            if (model != null && model == intactLamp)
            {
                ApplyFinish(intactShell, alternate ? safetyPaint : lampEnamel, DirtLevel.Clean);
                if (manualWash && grime != null && lampWash == null)
                {
                    washingItem = item;
                    lampWash = new LampWash(model, grime);
                }
            }
            else if (model != null && (model == repairedLamp || model == crackedLamp))
                ApplyFinish(item.IsRepaired || item.IsScrapped ? repairedShell : crackedShell,
                    alternate ? lampEnamel : safetyPaint, item.Dirt);
        }

        private GameObject TicketModel()
        {
            if (ticketModel != null) return ticketModel;

            ticketModel = Instantiate(LotteryTicket.Prefab(), transform, false);
            var worktop = surface.bounds;
            ticketModel.transform.SetPositionAndRotation(
                new Vector3(worktop.center.x, worktop.max.y + .008f, worktop.center.z), Quaternion.identity);
            ticketModel.GetComponent<SearchItem>().enabled = false;
            ticketModel.GetComponent<BoxCollider>().enabled = false;
            return ticketModel;
        }

        private GameObject PrefabModel(string id, ref GameObject model)
        {
            if (model == null) model = SearchItem.DisplayOn(id, transform, surface.bounds);
            return model;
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

            knob.gameObject.SetActive(!item.IsScrapped && (item.key != "radio-b" || item.IsRepaired));
            dialMount = radio.Find("InteractionPoints/TuningKnobMount");
            installedDial = knob.GetComponentInChildren<MeshRenderer>(true);
            if (knob.gameObject.activeSelf && radioTuning == null)
                radioTuning = new RadioTuning(radio.gameObject, knob);
            else if (!knob.gameObject.activeSelf && radioTuning != null)
            {
                radioTuning.Dispose();
                radioTuning = null;
            }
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
            EndPowerDiagnosis();
            HideModel();

            if (cameraPose != null)
            {
                cameraPose.SetLocalPositionAndRotation(roomPosition, roomRotation);
                cameraPose = null;
            }
        }

        private void HideModel()
        {
            HideRepairPart();
            radioTuning?.Dispose();
            radioTuning = null;
            dialMount = null;
            installedDial = null;
            ClearWash();
            crackedSurfaces?.Dispose();
            crackedSurfaces = null;
            extractionSurfaces?.Dispose();
            extractionSurfaces = null;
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
            Destroy(repairGuideMaterial);
            radioTuning?.Dispose();
            ClearWash();
            crackedSurfaces?.Dispose();
        }
    }

    internal enum PowerDiagnosisStep { Switch, Cover, FirstContact, SecondContact, Complete }
    internal enum BenchDiagnosticTool { None, Screwdriver, Tester }

    // The test uses the real switch and lower shell of the SV-04 model. The exposed
    // terminals exist only while this particular lamp is being examined.
    internal sealed class LampPowerDiagnosis : System.IDisposable
    {
        private readonly Transform rocker;
        private readonly Transform cover;
        private readonly Quaternion switchRotation;
        private readonly GameObject[] contacts;
        private readonly WorkbenchSurfaces surfaces;
        private Transform firstContact;
        internal PowerDiagnosisStep Step { get; private set; }

        private static Transform Part(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(part => part.name == name);

        internal static bool HasParts(GameObject model) =>
            Part(model, "Rocker_Switch") != null && Part(model, "Base_Lower") != null;

        internal LampPowerDiagnosis(GameObject model)
        {
            rocker = Part(model, "Rocker_Switch");
            cover = Part(model, "Base_Lower");
            switchRotation = rocker.localRotation;
            contacts = new[] { CreateContact(-.023f), CreateContact(.023f) };
            surfaces = new WorkbenchSurfaces(model);
            foreach (var contact in contacts) contact.SetActive(false);
        }

        private GameObject CreateContact(float offset)
        {
            var contact = GameObject.CreatePrimitive(PrimitiveType.Cube);
            contact.name = offset < 0f ? "Power contact A" : "Power contact B";
            contact.transform.SetParent(cover.parent, false);
            contact.transform.localPosition = cover.localPosition + new Vector3(offset, -.003f, 0f);
            contact.transform.localScale = new Vector3(.018f, .009f, .024f);
            contact.GetComponent<Collider>().enabled = false;
            var renderer = contact.GetComponent<Renderer>();
            renderer.sharedMaterial = cover.GetComponent<Renderer>().sharedMaterial;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor", new Color(.76f, .48f, .20f));
            renderer.SetPropertyBlock(paint);
            return contact;
        }

        internal string Interact(Camera camera, Vector2 pointer, BenchDiagnosticTool tool)
        {
            if (!camera.pixelRect.Contains(pointer)) return null;
            Physics.SyncTransforms();
            var hit = surfaces.Hit(camera.ScreenPointToRay(pointer), camera.farClipPlane, out _);
            switch (Step)
            {
                case PowerDiagnosisStep.Switch when hit == rocker:
                    rocker.localRotation = switchRotation * Quaternion.Euler(0f, 0f, -18f);
                    Step = PowerDiagnosisStep.Cover;
                    return "bench.powerNoResponse";
                case PowerDiagnosisStep.Cover when hit == cover:
                    if (tool != BenchDiagnosticTool.Screwdriver) return "bench.powerWrongTool";
                    cover.gameObject.SetActive(false);
                    foreach (var contact in contacts) contact.SetActive(true);
                    Step = PowerDiagnosisStep.FirstContact;
                    return null;
                case PowerDiagnosisStep.FirstContact when contacts.Any(contact => contact.transform == hit):
                    if (tool != BenchDiagnosticTool.Tester) return "bench.powerWrongTool";
                    firstContact = hit;
                    Step = PowerDiagnosisStep.SecondContact;
                    return null;
                case PowerDiagnosisStep.SecondContact when contacts.Any(contact => contact.transform == hit):
                    if (tool != BenchDiagnosticTool.Tester) return "bench.powerWrongTool";
                    if (hit == firstContact) return "bench.powerOtherContact";
                    Step = PowerDiagnosisStep.Complete;
                    return null;
                default:
                    return "bench.powerWrongTarget";
            }
        }

        public void Dispose()
        {
            surfaces.Dispose();
            rocker.localRotation = switchRotation;
            cover.gameObject.SetActive(true);
            foreach (var contact in contacts)
            {
                contact.SetActive(false);
                Object.Destroy(contact);
            }
        }
    }

    internal sealed class WorkbenchSurfaces : System.IDisposable
    {
        private readonly System.Collections.Generic.List<MeshCollider> surfaces = new();

        internal WorkbenchSurfaces(GameObject model)
        {
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.sharedMesh == null || mesh.name == ItemGrime.Patch.OverlayName ||
                    mesh.GetComponentInParent<ItemBrandMount>() != null)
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
            var surface = HitContact(ray, distance, out var hit);
            position = hit.point;
            return surface;
        }

        internal Transform HitContact(Ray ray, float distance, out RaycastHit nearest)
        {
            Transform surface = null;
            nearest = default;
            foreach (var candidate in surfaces)
            {
                if (candidate.gameObject.activeInHierarchy && candidate.Raycast(ray, out var hit, distance) &&
                    hit.distance <= distance && (surface == null || hit.distance < distance))
                {
                    surface = candidate.transform.parent;
                    nearest = hit;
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
