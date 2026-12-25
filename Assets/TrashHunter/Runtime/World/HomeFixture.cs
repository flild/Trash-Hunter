using System;
using UnityEngine;

namespace TrashHunter
{
    [Flags]
    internal enum HomeRoomState { None = 0, LightOff = 1, PowerOff = 2, DoorOpen = 4, DrawerOpen = 8 }

    // Serialized on scene fixtures and in paint marks attached to moving parts.
    internal enum HomeFixtureKind
    {
        None = 0, Light = 1, Power = 2, Door = 3, Drawer = 4, Supplies = 5, Bench = 6, Exit = 7, Bed = 8,
        Stock = 9, Journal = 10, Debt = 11, Expansion = 12, Shop = 13, WorkbenchOffer = 14, Tap = 15, HoseDock = 16
    }

    public sealed class HomeFixture : MonoBehaviour
    {
        private const float MotionDuration = .4f;

        [SerializeField] private HomeFixtureKind kind;
        [SerializeField] private Transform movingPart;
        [SerializeField] private Vector3 travel;
        [SerializeField] private float swing;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer powerIndicator;

        private Vector3 closedPosition;
        private Quaternion closedRotation;
        private bool initialized;
        private float openness;
        private float targetOpenness;

        internal HomeFixtureKind Kind => kind;
        internal Transform MovingPart => movingPart;
        internal HomeRoomState Flag => kind switch
        {
            HomeFixtureKind.Light => HomeRoomState.LightOff,
            HomeFixtureKind.Power => HomeRoomState.PowerOff,
            HomeFixtureKind.Door => HomeRoomState.DoorOpen,
            HomeFixtureKind.Drawer => HomeRoomState.DrawerOpen,
            _ => HomeRoomState.None
        };

        internal string Prompt(HomeRoomState state) => kind switch
        {
            HomeFixtureKind.Light => state.HasFlag(Flag) ? "home.lightOn" : "home.lightOff",
            HomeFixtureKind.Power => state.HasFlag(Flag) ? "home.powerOn" : "home.powerOff",
            HomeFixtureKind.Door => state.HasFlag(Flag) ? "home.closeDoor" : "home.openDoor",
            HomeFixtureKind.Drawer => state.HasFlag(Flag) ? "home.closeDrawer" : "home.openDrawer",
            HomeFixtureKind.Supplies => "home.useSupplies",
            HomeFixtureKind.Bench => "home.useBench",
            HomeFixtureKind.Exit => "home.useExit",
            HomeFixtureKind.Stock => "home.useStock",
            HomeFixtureKind.Journal => "home.useJournal",
            HomeFixtureKind.Debt => "home.useDebt",
            HomeFixtureKind.Expansion => "home.useExpansion",
            HomeFixtureKind.Shop => "home.useShop",
            HomeFixtureKind.WorkbenchOffer => "home.readWorkbenchOffer",
            _ => string.Empty
        };

        internal void Apply(HomeRoomState state)
        {
            var changed = state.HasFlag(Flag);
            if (movingPart != null)
            {
                targetOpenness = changed ? 1f : 0f;
                if (!initialized)
                {
                    closedPosition = movingPart.localPosition;
                    closedRotation = movingPart.localRotation;
                    initialized = true;
                    openness = targetOpenness;
                    ApplyMovingPose();
                }
            }
            if (kind == HomeFixtureKind.Light && lights != null)
                foreach (var light in lights)
                    light.enabled = !changed;
            if (powerIndicator != null)
                powerIndicator.enabled = !changed;
        }

        private void LateUpdate()
        {
            if (openness == targetOpenness) return;
            openness = Mathf.MoveTowards(openness, targetOpenness, Time.deltaTime / MotionDuration);
            ApplyMovingPose();
        }

        private void ApplyMovingPose()
        {
            var eased = Mathf.SmoothStep(0f, 1f, openness);
            movingPart.SetLocalPositionAndRotation(closedPosition + travel * eased,
                closedRotation * Quaternion.Euler(0, swing * eased, 0));
        }

        internal static bool IsMoving(HomeFixtureKind kind) => kind is HomeFixtureKind.Door or HomeFixtureKind.Drawer;
    }
}
