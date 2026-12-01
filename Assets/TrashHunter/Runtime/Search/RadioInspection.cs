using UnityEngine;

namespace TrashHunter
{
    internal sealed class RadioInspection
    {
        private const int Station = 4;
        private readonly GameObject model;
        private readonly Transform knob;
        private readonly Quaternion rest;
        private readonly Renderer[] hidden;
        private readonly AudioSource audio;
        private int setting;

        internal bool CanTune => knob.gameObject.activeSelf;

        internal static bool AppliesTo(string id) => id is "radio-a" or "radio-b" or "radio-c";

        internal RadioInspection(GameObject prefab, SearchItem item)
        {
            model = Object.Instantiate(prefab, item.transform, false);
            // The FBX faces +Z and has a floor origin. Center it and face the inspecting camera.
            model.transform.localPosition = new Vector3(0f, -.0475f, .0049625f);
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var parts = model.GetComponentsInChildren<Transform>(true);
            knob = System.Array.Find(parts, part => part.name == "Tuning_Knob_REMOVABLE");
            rest = knob.localRotation;
            knob.gameObject.SetActive(item.Id != "radio-b");
            model.GetComponent<BoxCollider>().enabled = false;

            hidden = System.Array.FindAll(item.GetComponentsInChildren<Renderer>(),
                renderer => renderer.enabled && !renderer.transform.IsChildOf(model.transform));
            foreach (var renderer in hidden)
                renderer.enabled = false;

            if (CanTune)
            {
                audio = model.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.clip = CreateSignal();
            }
        }

        internal void Tune(int direction)
        {
            if (!CanTune || direction == 0)
                return;
            var previous = setting;
            setting = Mathf.Clamp(setting + direction, -6, 6);
            // Rotate about the prefab's tuning axis, independent of the FBX mesh's local axes.
            knob.localRotation = Quaternion.AngleAxis(setting * 15f, knob.parent.InverseTransformDirection(model.transform.forward)) * rest;
            if (setting == Station && previous != Station)
                audio.Play();
        }

        internal void Close()
        {
            if (audio != null)
            {
                audio.Stop();
                Object.Destroy(audio.clip);
            }
            model.SetActive(false);
            Object.Destroy(model);
            foreach (var renderer in hidden)
                if (renderer != null)
                    renderer.enabled = true;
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