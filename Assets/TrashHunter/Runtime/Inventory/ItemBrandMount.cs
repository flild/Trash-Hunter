using System;
using UnityEngine;

namespace TrashHunter
{
    public sealed class ItemBrandMount : MonoBehaviour
    {
        [SerializeField] private Transform library;
        [SerializeField] private bool usePlate;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        internal static void Show(GameObject view, string brandId, DirtLevel dirt, bool unreadable)
        {
            if (view.TryGetComponent<ItemBrandMount>(out var mount))
                mount.Apply(brandId, dirt, unreadable);
            else
                view.GetComponentInChildren<ItemBrandMount>(true)?.Apply(brandId, dirt, unreadable);
        }

        private void Apply(string brandId, DirtLevel dirt, bool unreadable)
        {
            var name = string.IsNullOrEmpty(brandId) ? null : $"Brand_{brandId}";
            var current = name == null ? null : transform.Find(name);
            if (current == null && name != null && library.Find(name) is { } source)
            {
                current = Instantiate(source, transform, false);
                current.name = name;
            }

            foreach (Transform mark in transform)
                mark.gameObject.SetActive(mark == current);
            if (current == null)
                return;

            var properties = new MaterialPropertyBlock();
            foreach (var part in current.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ink = part.name.EndsWith("_Ink", StringComparison.Ordinal);
                part.gameObject.SetActive(ink ? !unreadable : usePlate);
                properties.SetColor(BaseColor, DirtAppearance.Tint(part.sharedMaterial.GetColor(BaseColor), dirt));
                part.SetPropertyBlock(properties);
            }
        }
    }
}