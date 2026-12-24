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
        Stock = 9, Journal = 10, Debt = 11, Expansion = 12
    }

    public sealed class HomeFixture : MonoBehaviour
    {
        [SerializeField] private HomeFixtureKind kind;
        [SerializeField] private Transform movingPart;
        [SerializeField] private Vector3 travel;
        [SerializeField] private float swing;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer powerIndicator;

        private Vector3 closedPosition;
        private Quaternion closedRotation;
        private bool initialized;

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
            _ => string.Empty
        };

        internal void Apply(HomeRoomState state)
        {
            var changed = state.HasFlag(Flag);
            if (movingPart != null)
            {
                if (!initialized)
                {
                    closedPosition = movingPart.localPosition;
                    closedRotation = movingPart.localRotation;
                    initialized = true;
                }
                movingPart.localPosition = closedPosition + (changed ? travel : Vector3.zero);
                movingPart.localRotation = closedRotation * Quaternion.Euler(0, changed ? swing : 0, 0);
            }
            if (kind == HomeFixtureKind.Light && lights != null)
                foreach (var light in lights)
                    light.enabled = !changed;
            if (powerIndicator != null)
                powerIndicator.enabled = !changed;
        }

        internal static bool IsMoving(HomeFixtureKind kind) => kind is HomeFixtureKind.Door or HomeFixtureKind.Drawer;
    }
}
