using System;
using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    public sealed class HomeAppliance : MonoBehaviour
    {
        internal const string Kettle = "electric-kettle-a";
        internal const string Mug = "ceramic-mug-a";
        internal const string Lamp = "desk-lamp-a";
        internal const string Fan = "desk-fan-a";
        internal const string Clock = "alarm-clock-a";
        internal const string Tape = "vhs-tape-a";
        internal const string Vcr = "vcr-a";
        internal const string Television = "vintage-crt-a";
        internal const string FoldingLamp = "lamp-power-open";

        [SerializeField] private string key;
        [SerializeField] private GameObject prefab;
        private GameObject model;
        private HomeItem? current;
        private bool powered;
        private HomeItem? videoPartner;
        private DeskLamp lamp;
        private Light foldingLampLight;
        private Transform blades;
        private MeshRenderer hub;
        private GameObject liquid;
        private GameObject hourHand;
        private GameObject minuteHand;
        private float clockDirection;
        private Material surfaceMaterial;
        private Material handMaterial;
        private Vector3 sourceScale = Vector3.one;
        private Vector3 sourceCenter;
        private Vector3 sourceSize;

        internal GameObject Model => model;
        internal FridgeDoors Fridge => model.GetComponent<FridgeDoors>();
        internal string Key => key;
        internal HomeItem? Item => current;
        internal HomeItem? VideoPartner => videoPartner;
        internal bool ReadyForTape => key == Vcr && powered && videoPartner?.use == ApplianceUse.On &&
            current is { } item && Working(item);
        internal void ShowCount(HomeItem item, MechanicalFind find)
        {
            current = item;
            find.ShowCount(item.tally);
        }
        internal void Configure(string itemKey, GameObject source, Vector3 scale, Vector3 center, Vector3 size)
        {
            key = itemKey;
            prefab = source;
            sourceScale = scale;
            sourceCenter = center;
            sourceSize = size;
        }
        internal Bounds PlacementBounds
        {
            get
            {
                var box = model.GetComponent<BoxCollider>();
                return new Bounds(transform.InverseTransformPoint(box.transform.TransformPoint(box.center)),
                    Vector3.Scale(box.size, model.transform.localScale));
            }
        }
        internal bool HasLiquid => current?.HasLiquid == true;
        internal static bool IsFoldingLamp(string item) => item is FoldingLamp or "lamp-intact" or "lamp-cracked" or "lamp-a";
        internal static bool SupportsStation(string item) => item is Kettle or Mug or Lamp or Fan or Clock || IsFoldingLamp(item);
        internal static bool Supports(string item) => item == Television || SupportsStation(item);
        internal static bool Working(HomeItem item) => !item.IsScrapped && (item.key is Mug or Lamp or Television or "lamp-intact" || item.IsRepaired);
        internal static bool Valid(HomeItem item) =>
            (!item.installed || item.placed || SupportsStation(item.key)) &&
            (item.use == ApplianceUse.Idle || Working(item) && (item.key switch
            {
                Kettle => item.use is ApplianceUse.Water or ApplianceUse.Tea,
                Mug => item.use == ApplianceUse.Tea,
                Television => item.placed && item.installed && item.use == ApplianceUse.On,
                Lamp or FoldingLamp or "lamp-intact" or "lamp-cracked" or "lamp-a" or Clock => item.installed && item.use == ApplianceUse.On,
                Fan => item.installed && item.use is ApplianceUse.Low or ApplianceUse.High,
                _ => false
            }));

        internal static string StateLabel(ApplianceUse use) => use switch
        {
            ApplianceUse.Water => "appliance.water",
            ApplianceUse.Tea => "appliance.tea",
            ApplianceUse.On => "appliance.on",
            ApplianceUse.Low => "appliance.low",
            ApplianceUse.High => "appliance.high",
            _ => "appliance.off"
        };

        internal string Prompt(UiStrings strings)
        {
            if (current is not { } item) return string.Empty;
            if (key == Vcr && !Working(item)) return strings.Get("appliance.vcrBroken");
            if (!Supports(key)) return strings.ItemName(item.key, item.key);
            if (!Working(item)) return strings.Get("appliance.broken");
            return key switch
            {
                Kettle => strings.Get(item.use switch
                {
                    ApplianceUse.Idle => "appliance.fill",
                    ApplianceUse.Water => powered ? "appliance.brew" : "appliance.noPower",
                    _ => "appliance.pour"
                }),
                Mug => strings.Get(item.HasLiquid ? "appliance.drink" : "appliance.pour"),
                Lamp or Fan or Television when !powered => strings.Get("appliance.noPower"),
                Television => strings.Get(item.use == ApplianceUse.On ? "appliance.tvOff" : "appliance.tvOn"),
                _ when IsFoldingLamp(key) && !powered => strings.Get("appliance.noPower"),
                Lamp => strings.Get(item.use == ApplianceUse.On ? "deskLamp.off" : "deskLamp.on"),
                _ when IsFoldingLamp(key) => strings.Get(item.use == ApplianceUse.On ? "deskLamp.off" : "deskLamp.on"),
                Fan => strings.Get(item.use switch
                {
                    ApplianceUse.Idle => "appliance.fanStart",
                    ApplianceUse.Low => "appliance.fanFaster",
                    _ => "appliance.fanStop"
                }),
                Clock => item.use == ApplianceUse.On
                    ? string.Format(strings.Get("appliance.clockTime"), DateTime.Now.ToString("HH:mm"))
                    : strings.Get("appliance.clockStart"),
                _ => string.Empty
            };
        }

        internal string VideoHint(UiStrings strings)
        {
            if (key is not (Television or Vcr) || current is not { } item) return string.Empty;
            if (videoPartner is not { } partner)
                return strings.Get(key == Television ? "appliance.needVcr" : "appliance.needTv");

            var tv = key == Television ? item : partner;
            var vcr = key == Vcr ? item : partner;
            var name = string.Format(strings.Get("stock.item"), strings.ItemName(partner.key, partner.key), partner.expedition);
            var connection = string.Format(strings.Get("appliance.connected"), name);
            if (!Working(vcr))
                return key == Vcr ? connection : connection + " · " + strings.Get("appliance.flapBroken");
            var status = !powered ? "appliance.noPower" : tv.use != ApplianceUse.On
                ? "appliance.tvIsOff" : "appliance.videoReady";
            return connection + " · " + strings.Get(status);
        }

        internal void Apply(HomeItem? item, bool power, LootCatalog catalog, HomeItem? partner = null)
        {
            current = item;
            videoPartner = partner;
            powered = power;
            if (item == null)
            {
                if (model != null) model.SetActive(false);
                return;
            }
            if (model == null) CreateModel();
            model.SetActive(true);
            var stored = item.Value;
            ItemCache.ShowOpened(model, key, stored.cache.opened);
            stored.ticket.Show(model, stored.key, stored.expedition);
            if (model.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.Restore(stored.tally);
            LootVisualState.Show(model, stored.key, stored.Dirt, stored.IsRepaired && stored.key != FoldingLamp);
            ItemBrandMount.Show(model, stored.brandId, stored.Dirt, catalog[stored.key].brandMarkingUnreadable);
            if (lamp != null) lamp.SetLight(powered && stored.use == ApplianceUse.On);
            if (key == Television)
                model.GetComponent<VintageCRTDisplay>().ShowHome(powered && stored.use == ApplianceUse.On, partner);
            if (foldingLampLight != null) foldingLampLight.enabled = powered && stored.use == ApplianceUse.On;
            if (liquid != null) liquid.SetActive(stored.HasLiquid);
            if (hourHand != null)
            {
                bool running = stored.use == ApplianceUse.On;
                hourHand.SetActive(running);
                minuteHand.SetActive(running);
                if (running) UpdateClock();
            }
        }

        private void CreateModel()
        {
            model = Instantiate(prefab, transform, false);
            model.name = key + " view";
            if (current?.placed == true)
            {
                model.transform.localRotation = Quaternion.identity;
                foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
                    if (behaviour is not LootVisualState and not ItemBrandMount and not DeskLamp and not LavaLampEffect and not MechanicalFind and not VintageCRTDisplay)
                        behaviour.enabled = false;
            }
            model.SetActive(true);
            var body = model.GetComponent<Rigidbody>();
            if (body != null) { body.isKinematic = true; body.useGravity = false; }
            var search = model.GetComponent<SearchItem>();
            if (search != null) search.enabled = false;
            var collider = model.GetComponent<BoxCollider>();
            if (sourceSize != Vector3.zero)
            {
                model.transform.localScale = sourceScale;
                if (collider == null) collider = model.AddComponent<BoxCollider>();
                collider.center = sourceCenter;
                collider.size = sourceSize;
                foreach (var other in model.GetComponentsInChildren<Collider>(true)) other.enabled = other == collider;
                collider.isTrigger = false;
            }
            else if (collider == null)
            {
                var renderers = model.GetComponentsInChildren<MeshRenderer>();
                var world = renderers[0].bounds;
                foreach (var renderer in renderers) world.Encapsulate(renderer.bounds);
                collider = model.AddComponent<BoxCollider>();
                collider.center = model.transform.InverseTransformPoint(world.center);
                var localSize = model.transform.InverseTransformVector(world.size);
                collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            }
            model.transform.localPosition = Vector3.up * (collider.size.y * .5f - collider.center.y + .001f);
            if (current?.placed == true)
            {
                var center = Vector3.Scale(collider.center, model.transform.localScale);
                var size = Vector3.Scale(collider.size, model.transform.localScale);
                model.transform.localPosition = new Vector3(-center.x, size.y * .5f - center.y + .001f, -center.z);
            }
            lamp = model.GetComponentInChildren<DeskLamp>();
            if (IsFoldingLamp(key))
                ConfigureFoldingLamp();
            if (key == Fan)
            {
                blades = FindPart("CR_Blades").transform;
                hub = FindPart("CR_Hub");
            }
            if (key == Mug) CreateLiquid();
            if (key == Clock) CreateClockHands();
        }

        private void ConfigureFoldingLamp()
        {
            var diffuser = model.GetComponentsInChildren<Renderer>(true).First(renderer =>
                renderer.name.StartsWith("Ribbed_Diffuser", StringComparison.Ordinal));
            var lightObject = new GameObject("SV-04 warm light");
            lightObject.transform.SetParent(model.transform, false);
            lightObject.transform.position = diffuser.bounds.center;
            foldingLampLight = lightObject.AddComponent<Light>();
            foldingLampLight.type = LightType.Point;
            foldingLampLight.color = new Color(1f, .73f, .42f);
            foldingLampLight.intensity = 3f;
            foldingLampLight.range = 4f;
            foldingLampLight.shadows = LightShadows.None;
            foldingLampLight.enabled = false;
        }

        private MeshRenderer FindPart(string name) => model.GetComponentsInChildren<MeshRenderer>(true).Single(mesh => mesh.name == name);

        private Material CreateMaterial(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            return material;
        }

        private GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Collider>().enabled = false;
            Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        private void CreateLiquid()
        {
            var cup = FindPart("CupBody");
            var center = model.transform.InverseTransformPoint(cup.bounds.center);
            center.y = .076f;
            surfaceMaterial = CreateMaterial(new Color(.29f, .115f, .033f));
            liquid = Part("Tea surface", PrimitiveType.Cylinder, model.transform, center,
                new Vector3(.067f, .001f, .067f), surfaceMaterial);
        }

        private void CreateClockHands()
        {
            var dial = FindPart("AC_Dial");
            var center = model.transform.InverseTransformPoint(dial.bounds.center);
            clockDirection = center.z < 0 ? -1 : 1;
            center.z += clockDirection * .0025f;
            float reach = dial.bounds.size.y * .41f;
            handMaterial = CreateMaterial(new Color(.085f, .08f, .07f));
            hourHand = ClockHand("Hour hand", center, reach * .64f, .003f);
            center.z += clockDirection * .001f;
            minuteHand = ClockHand("Minute hand", center, reach, .002f);
        }

        private GameObject ClockHand(string name, Vector3 center, float length, float width)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(model.transform, false);
            pivot.transform.localPosition = center;
            Part(name + " pointer", PrimitiveType.Cube, pivot.transform, Vector3.up * length * .5f,
                new Vector3(width, length, .0008f), handMaterial);
            return pivot;
        }

        private void UpdateClock()
        {
            var now = DateTime.Now;
            hourHand.transform.localRotation = Quaternion.Euler(0, 0, clockDirection * (now.Hour % 12 + now.Minute / 60f) * 30f);
            minuteHand.transform.localRotation = Quaternion.Euler(0, 0, clockDirection * (now.Minute + now.Second / 60f) * 6f);
        }

        private void Update()
        {
            if (current is not { } item) return;
            if (key == Fan && powered && item.use is ApplianceUse.Low or ApplianceUse.High)
                blades.RotateAround(hub.bounds.center, model.transform.forward,
                    Time.deltaTime * (item.use == ApplianceUse.Low ? 220f : 620f));
            if (key == Clock && item.use == ApplianceUse.On) UpdateClock();
        }

        private void OnDestroy()
        {
            if (surfaceMaterial != null) Destroy(surfaceMaterial);
            if (handMaterial != null) Destroy(handMaterial);
        }
    }
}
