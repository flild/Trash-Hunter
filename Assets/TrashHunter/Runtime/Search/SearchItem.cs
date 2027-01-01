using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace TrashHunter
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class SearchItem : MonoBehaviour
    {
        internal const string ShiftSheet = "shift-sheet";
        internal const string ChildhoodPhoto = "childhood-photo";
        internal static bool HasDisplayPrefab(string id) =>
            id is ShiftSheet or ChildhoodPhoto || MechanicalFind.Supports(id);

        internal static GameObject DisplayPrefab(string id) => id switch
        {
            ShiftSheet => Resources.Load<GameObject>("ShiftSheet/" + ShiftSheet),
            ChildhoodPhoto => Resources.Load<GameObject>("ChildhoodPhoto/" + ChildhoodPhoto),
            _ => MechanicalFind.Prefab(id)
        };

        internal static GameObject DisplayOn(string id, Transform parent, Bounds worktop)
        {
            var model = Instantiate(DisplayPrefab(id), parent, false);
            var box = model.GetComponent<BoxCollider>();
            model.transform.SetPositionAndRotation(new Vector3(worktop.center.x,
                worktop.max.y + box.size.y * .5f - box.center.y, worktop.center.z), Quaternion.identity);
            model.GetComponent<SearchItem>().enabled = false;
            box.enabled = false;
            return model;
        }

        private const float MaximumPullForce = 450f;
        private const float MaximumThrowImpulse = 9f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color AimTint = new(1f, 0.84f, 0.46f);

        [SerializeField] private string itemId;
        [SerializeField] private string bagLabel;
        [SerializeField] private GameObject packageClosure;
        [SerializeField] private GameObject packageInterior;
        [SerializeField] private Transform alternatePose;
        [SerializeField] private Transform thirdPose;
        [SerializeField] private Renderer[] lampShell;
        [SerializeField] private Material secondLayoutFinish;
        [SerializeField] private Collider physicsShape;

        // Serialized inputs used by the historical Editor authoring scripts.
        // The runtime binds the shared definitions from LootCatalog.
        [SerializeField] private string displayName;
        [SerializeField] private Vector2Int bagSize;
        [FormerlySerializedAs("salePrice")]
        [SerializeField, Min(0)] private int baseValue;
        [SerializeField, Min(0)] private int conditionDiscount;
        [SerializeField, Min(0)] private int tier;
        [SerializeField] private SearchItem[] packageContents;
        [SerializeField] private string saleCondition;
        [SerializeField] private bool legacyLayoutOnly;

        private LootCatalog.Entry entry;
        private SearchItem[] boundContents;
        private Rigidbody body;
        private BoxCollider layoutBounds;
        private Collider shape;
        private WorldItem firstPose;
        private DirtLevel dirt;
        private string brandId;
        private bool showingInspection;
        private Vector3 inspectionPosition;
        private Quaternion inspectionRotation;
        private Renderer[] highlightRenderers;
        private Vector3? uncrushedScale;
        private SearchFeedback feedback;
        private Material supplyMaterial;
        internal FoodRisk SupplyRisk { get; private set; }

        public string Id => itemId;
        public string DisplayName => Definition.Name;
        public string BagLabel => bagLabel;
        public Vector3 HalfSize => layoutBounds.size * 0.5f;
        public bool IsHeld { get; private set; }
        internal bool HeldInWorld { get; private set; }
        internal Collider Shape => shape;
        internal Vector3 BodyPosition => body.position;
        internal Quaternion BodyRotation => body.rotation;
        internal float MinimumHoldDistance => 0.85f + new Vector2(HalfSize.x, HalfSize.z).magnitude;
        internal LootDefinition Definition => entry?.Definition ??
            new LootDefinition(displayName, tier, baseValue, conditionDiscount, saleCondition, bagSize);
        internal bool IsPackage => InitialContents is { Length: > 0 };
        internal bool IsCarton => Id == "parcel-a";
        internal bool IsCrushed { get; private set; }
        internal SearchItem[] InitialContents => boundContents ?? packageContents;
        internal bool OptionalLayout => entry?.optionalLayout == true;
        internal LootCatalog.Entry Entry => entry;
        internal bool LegacyLayoutOnly => entry?.legacyLayoutOnly ?? legacyLayoutOnly;

        internal void ShowBrandOn(GameObject view) => ItemBrandMount.Show(view, brandId, dirt, entry.brandMarkingUnreadable);

        internal void SetFeedback(SearchFeedback effects) => feedback = effects;

        internal static SearchItem CreatePowerFault(SearchItem source)
        {
            var item = Instantiate(source, source.transform.parent, false);
            item.gameObject.SetActive(false);
            item.name = "Folding lamp, open power contact";
            item.itemId = "lamp-power-open";
            item.bagLabel = source.bagLabel;
            item.CacheLayout();
            return item;
        }

        internal static SearchItem CreateSupply(string id, SearchItem tin, Transform parent)
        {
            var view = new GameObject(id);
            view.SetActive(false);
            view.transform.SetParent(parent, false);
            var item = view.AddComponent<SearchItem>();
            item.itemId = id;
            item.bagLabel = id;
            item.lampShell = Array.Empty<Renderer>();
            var body = view.GetComponent<Rigidbody>();
            body.mass = .35f;
            body.isKinematic = true;
            var bounds = view.GetComponent<BoxCollider>();
            var source = tin.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            var material = item.supplyMaterial = new Material(source);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
            if (material.HasProperty(BaseColor)) material.SetColor(BaseColor, SupplyColor(id));
            if (material.HasProperty("_Metallic") && id != Survival.CannedFood) material.SetFloat("_Metallic", 0);
            if (id == Survival.Water)
            {
                bounds.size = new Vector3(.085f, .22f, .085f);
                Part(PrimitiveType.Cylinder, new Vector3(0, -.025f, 0), new Vector3(.08f, .08f, .08f));
                Part(PrimitiveType.Cylinder, new Vector3(0, .071f, 0), new Vector3(.045f, .018f, .045f));
                Part(PrimitiveType.Cylinder, new Vector3(0, .099f, 0), new Vector3(.052f, .01f, .052f));
            }
            else if (id == Survival.Crackers)
            {
                bounds.size = new Vector3(.13f, .055f, .09f);
                Part(PrimitiveType.Cube, Vector3.zero, bounds.size);
            }
            else
            {
                bounds.size = new Vector3(.09f, .09f, .09f);
                Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.09f, .045f, .09f));
            }
            item.CacheLayout();
            return item;

            void Part(PrimitiveType primitive, Vector3 position, Vector3 scale)
            {
                var part = GameObject.CreatePrimitive(primitive);
                part.transform.SetParent(view.transform, false);
                part.transform.localPosition = position;
                part.transform.localScale = scale;
                var collider = part.GetComponent<Collider>();
                collider.enabled = false;
                if (Application.isPlaying)
                    Destroy(collider);
                else
                    DestroyImmediate(collider);
                part.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        private static Color SupplyColor(string id) => id switch
        {
            Survival.Water => new Color(.22f, .52f, .73f),
            Survival.Crackers => new Color(.76f, .58f, .32f),
            _ => new Color(.56f, .60f, .48f)
        };


        private void OnDestroy()
        {
            if (supplyMaterial != null) Destroy(supplyMaterial);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (feedback == null || collision.contactCount == 0)
                return;
            var contact = collision.GetContact(0);
            var speed = Mathf.Abs(Vector3.Dot(contact.normal, collision.relativeVelocity));
            if (speed >= 0.7f)
                feedback.Impact(this, contact.point, contact.normal, speed);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (feedback == null || !HeldInWorld || collision.contactCount == 0)
                return;
            var contact = collision.GetContact(0);
            var slide = Vector3.ProjectOnPlane(body.GetPointVelocity(contact.point), contact.normal).sqrMagnitude;
            if (slide > 0.49f)
                feedback.Dust(contact.point, contact.normal, 0.25f);
        }

        internal void Bind(LootCatalog.Entry definition, IReadOnlyDictionary<string, SearchItem> views)
        {
            entry = definition;
            boundContents = entry.contents.Length == 0 ? Array.Empty<SearchItem>() : new SearchItem[entry.contents.Length];
            for (var i = 0; i < boundContents.Length; i++)
                boundContents[i] = views[entry.contents[i]];
        }

        internal void SetAimHighlight(bool highlighted, MaterialPropertyBlock properties)
        {
            highlightRenderers ??= Array.FindAll(GetComponentsInChildren<Renderer>(true),
                renderer => renderer is (MeshRenderer or SkinnedMeshRenderer) &&
                    !ItemGrime.IsOverlay(renderer) &&
                    renderer.GetComponentInParent<ItemBrandMount>(true) == null);
            foreach (var renderer in highlightRenderers)
            {
                if (!renderer.enabled)
                    continue;

                var dusty = dirt != DirtLevel.Clean && !ItemGrime.HasAuthoredPatches(Id) && Array.IndexOf(lampShell, renderer) >= 0;
                if (!highlighted && !dusty)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                var material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty(BaseColor))
                    continue;
                var paint = material.GetColor(BaseColor);
                if (dusty)
                    paint = DirtAppearance.Tint(paint, dirt);
                properties.SetColor(BaseColor, highlighted ? Color.Lerp(paint, AimTint, 0.55f) : paint);
                renderer.SetPropertyBlock(properties);
            }
        }

        public BagPlacement Placement(int column, int row, int quarterTurns) =>
            Definition.Placement(column, row, quarterTurns);

        internal void CacheLayout() =>
            firstPose = new WorldItem { key = Id, position = transform.position, rotation = transform.rotation };

        internal WorldItem LayoutPose(int layout) => layout switch
        {
            1 => PoseAt(alternatePose),
            2 => PoseAt(thirdPose),
            _ => firstPose
        };

        private WorldItem PoseAt(Transform marker) =>
            new() { key = Id, position = marker.position, rotation = marker.rotation };

        public void Restore(GameState state)
        {
            body = GetComponent<Rigidbody>();
            layoutBounds = GetComponent<BoxCollider>();
            shape = physicsShape != null ? physicsShape : layoutBounds;
            if (!state.TryGetWorldItem(Id, out var item) || item.consumed)
            {
                Store();
                return;
            }

            if (TryGetComponent<DeskLamp>(out var lamp))
                lamp.SetLight(item.lampOn);
            SupplyRisk = item.foodRisk;
            if (supplyMaterial != null && supplyMaterial.HasProperty(BaseColor))
            {
                var color = SupplyColor(Id);
                supplyMaterial.SetColor(BaseColor, item.foodRisk == FoodRisk.Spoiled ? Color.Lerp(color, new Color(.19f, .16f, .1f), .55f) : color);
            }
            if (TryGetComponent<RetroMobileAntenna>(out var antenna))
                antenna.SetFolded(item.antennaFolded, immediately: true);
            ItemCache.ShowOpened(gameObject, Id, item.cache.opened);
            item.ticket.Show(gameObject, Id, state.Expedition);
            if (TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.Restore(item.tally);
            brandId = item.brandId;
            dirt = item.dirt;
            LootVisualState.Show(gameObject, Id, dirt, false);
            ShowBrandOn(gameObject);
            if (!string.IsNullOrEmpty(item.package))
            {
                Store();
                return;
            }

            if (IsPackage)
            {
                ShowPackageOpened(state.IsPackageOpen(Id));
                SetCrushed(item.crushed);
            }

            if (secondLayoutFinish != null && GameState.LayoutIndex(state.Expedition) == 1)
                foreach (var renderer in lampShell)
                    renderer.sharedMaterial = secondLayoutFinish;
            if (lampShell.Length > 0)
                SetAimHighlight(false, new MaterialPropertyBlock());

            transform.SetPositionAndRotation(item.position, item.rotation);
            body.position = item.position;
            body.rotation = item.rotation;
            if (state.Bag.TryGetPlacement(Id, out _))
                Store();
            else if (state.HeldItemId == Id)
                TakeInHand(state.HeldInWorld);
            else
                Place(item.position, item.rotation);
        }

        internal void ShowPackageOpened(bool opened)
        {
            packageClosure.SetActive(!opened);
            packageInterior.SetActive(opened);
        }

        internal void SetCrushed(bool crushed)
        {
            if (IsCrushed == crushed)
                return;

            uncrushedScale ??= transform.localScale;
            var scale = uncrushedScale.Value;
            if (crushed)
                scale.y *= 0.17f;
            transform.localScale = scale;
            IsCrushed = crushed;
            if (!body.isKinematic)
                body.WakeUp();
        }

        public void Record(GameState state)
        {
            if (gameObject.activeSelf && (!IsHeld || HeldInWorld))
                state.RecordPose(Id, showingInspection ? inspectionPosition : body.position,
                    showingInspection ? inspectionRotation : body.rotation);
        }

        internal void TakeInHand(bool inWorld)
        {
            IsHeld = true;
            HeldInWorld = inWorld;
            showingInspection = false;
            if (!inWorld)
                RemoveFromPhysics();
            gameObject.SetActive(true);
        }

        internal void MaterializeHand(Vector3 position, Quaternion rotation)
        {
            SetWorldPose(position, rotation);
            HeldInWorld = true;
        }

        internal void PullTo(Vector3 target, Vector3? localGrip, float speedMultiplier)
        {
            var speed = Mathf.Clamp(5f / Mathf.Sqrt(body.mass), 0.75f, 5f) * speedMultiplier;
            var grip = localGrip.HasValue ? transform.TransformPoint(localGrip.Value) : body.worldCenterOfMass;
            var desiredVelocity = Vector3.ClampMagnitude((target - grip) * 7f, speed);
            var lift = Vector3.ClampMagnitude(-body.mass * Physics.gravity, MaximumPullForce);
            var gripForce = body.mass * (desiredVelocity - body.GetPointVelocity(grip)) * 12f;
            body.AddForce(lift, ForceMode.Force);
            body.AddForceAtPosition(Vector3.ClampMagnitude(gripForce, MaximumPullForce - lift.magnitude),
                grip, ForceMode.Force);
        }

        internal Quaternion InspectionStartRotation()
        {
            var marking = GetComponentInChildren<Canvas>();
            if (marking == null || marking.renderMode != RenderMode.WorldSpace)
                return Quaternion.Euler(entry?.inspectionEuler ?? Vector3.zero);

            var localFace = Quaternion.Inverse(transform.rotation) * marking.transform.rotation;
            return Quaternion.Euler(8f, 12f, 0f) * Quaternion.Inverse(localFace);
        }

        internal void BeginInspection()
        {
            if (!HeldInWorld)
                return;
            inspectionPosition = body.position;
            inspectionRotation = body.rotation;
            showingInspection = true;
            RemoveFromPhysics();
        }

        internal void EndInspection()
        {
            if (!showingInspection)
                return;
            showingInspection = false;
            SetWorldPose(inspectionPosition, inspectionRotation);
        }

        public void Store()
        {
            IsHeld = false;
            HeldInWorld = false;
            showingInspection = false;
            RemoveFromPhysics();
            gameObject.SetActive(false);
        }

        internal void FreezeWorld(bool frozen)
        {
            if (gameObject.activeSelf && shape.enabled)
                body.isKinematic = frozen;
        }

        private void RemoveFromPhysics()
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
            shape.enabled = false;
        }

        public void Present(Vector3 position, Quaternion rotation) => transform.SetPositionAndRotation(position, rotation);

        public void Place(Vector3 position, Quaternion rotation)
        {
            Release();
            SetWorldPose(position, rotation);
        }

        internal void Spill(Vector3 position, Vector3 direction)
        {
            Place(position, Quaternion.identity);
            body.linearVelocity = direction * 0.85f + Vector3.up * 0.3f;
            body.angularVelocity = Vector3.Cross(Vector3.up, direction) * 3f;
        }

        internal void Throw(Vector3 direction, float strength = 1f)
        {
            Release();
            body.linearVelocity = Vector3.zero;
            body.AddForce(direction * (strength * Mathf.Min(MaximumThrowImpulse, body.mass * 8f)), ForceMode.Impulse);
        }

        internal void Release()
        {
            IsHeld = false;
            HeldInWorld = false;
            showingInspection = false;
        }

        private void SetWorldPose(Vector3 position, Quaternion rotation)
        {
            gameObject.SetActive(true);
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            shape.enabled = true;
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
        }
    }
}
