using UnityEngine;

namespace TrashHunter
{
    internal sealed class RadioInspection
    {
        private readonly GameObject model;
        private readonly Renderer[] hidden;
        private readonly RadioTuning tuning;

        internal bool CanTune => tuning != null;

        internal static bool AppliesTo(string id) => id is "radio-a" or "radio-b" or "radio-c";

        internal RadioInspection(GameObject prefab, SearchItem item)
        {
            model = Object.Instantiate(prefab, item.transform, false);
            // The FBX faces +Z and has a floor origin. Center it and face the inspecting camera.
            model.transform.localPosition = new Vector3(0f, -.0475f, .0049625f);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            item.ShowBrandOn(model);
            var knob = RadioTuning.FindKnob(model);
            knob.gameObject.SetActive(item.Id != "radio-b");
            if (knob.gameObject.activeSelf)
                tuning = new RadioTuning(model, knob);
            model.GetComponent<BoxCollider>().enabled = false;

            hidden = System.Array.FindAll(item.GetComponentsInChildren<Renderer>(),
                renderer => renderer.enabled && !renderer.transform.IsChildOf(model.transform));
            foreach (var renderer in hidden)
                renderer.enabled = false;
        }

        internal void Tune(int direction) => tuning?.Tune(direction);
        internal void Step() => tuning?.Step();

        internal void Close()
        {
            tuning?.Dispose();
            model.SetActive(false);
            Object.Destroy(model);
            foreach (var renderer in hidden)
                if (renderer != null)
                    renderer.enabled = true;
        }
    }

    internal sealed class RadioTuning : System.IDisposable
    {
        private const int Station = 4;
        private readonly Transform knob;
        private readonly Quaternion rest;
        private readonly Vector3 axis;
        private readonly AudioSource audio;
        private int setting;

        internal static Transform FindKnob(GameObject model) =>
            System.Array.Find(model.GetComponentsInChildren<Transform>(true),
                part => part.name == "Tuning_Knob_REMOVABLE");

        internal RadioTuning(GameObject model, Transform knob)
        {
            this.knob = knob;
            rest = knob.localRotation;
            // The FBX faces +Z. Tune around that axis, independent of the knob's mesh axes.
            axis = knob.parent.InverseTransformDirection(model.transform.forward);
            audio = model.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.clip = CreateSignal();
        }

        internal void Step() => Tune(setting == 6 ? -12 : 1);

        internal void Tune(int direction)
        {
            if (direction == 0)
                return;
            var previous = setting;
            setting = Mathf.Clamp(setting + direction, -6, 6);
            knob.localRotation = Quaternion.AngleAxis(setting * 15f, axis) * rest;
            if (setting == Station && previous != Station)
                audio.Play();
        }

        public void Dispose()
        {
            if (knob != null)
                knob.localRotation = rest;
            if (audio != null)
            {
                audio.Stop();
                Object.Destroy(audio.clip);
                Object.Destroy(audio);
            }
        }

        private static AudioClip CreateSignal()
        {
            const int rate = 24000;
            var samples = new float[rate / 4];
            for (var i = 0; i < samples.Length; i++)
            {
                var envelope = Mathf.Clamp01(Mathf.Min(i, samples.Length - 1 - i) / 240f);
                samples[i] = .18f * envelope * Mathf.Sin(2f * Mathf.PI * 660f * i / rate);
            }
            var clip = AudioClip.Create("SV-17 station test signal", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
