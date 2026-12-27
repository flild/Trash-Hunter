using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TrashHunter
{
    internal sealed class SceneCoordinator : MonoBehaviour
    {
        private static readonly ProfilerMarker PrepareDepartureMarker = new("TrashHunter.PrepareDeparture");
        private static readonly ProfilerMarker CommitDepartureMarker = new("TrashHunter.CommitDeparture");
        private const string SecondYardPath = "Assets/TrashHunter/Scenes/SecondYard.unity";
        private const string ResidentialYardPath = "Assets/TrashHunter/Scenes/ResidentialYard.unity";
        private const string StarterYardPath = "Assets/TrashHunter/Scenes/StarterYard.unity";

        private readonly Dictionary<RunLocation, string> paths = new()
        {
            [RunLocation.Search] = "Assets/TrashHunter/Scenes/ContainerSearch.unity",
            [RunLocation.Home] = "Assets/TrashHunter/Scenes/Home.unity",
            [RunLocation.Trader] = "Assets/TrashHunter/Scenes/Trader.unity",
            [RunLocation.Pawnshop] = "Assets/TrashHunter/Scenes/Pawnshop.unity",
            [RunLocation.Appraiser] = "Assets/TrashHunter/Scenes/Appraiser.unity",
            [RunLocation.RepairShop] = "Assets/TrashHunter/Scenes/RepairShop.unity"
        };

        private GameState state;
        private LootCatalog catalog;
        private SearchSceneScope active;
        private RunLocation? pending;
        private int readyFrame;
        private int retryAfterFrame;
        private bool busy;
        private UiStrings startupStrings;

        internal bool HasControl => active != null && !busy && !pending.HasValue && Time.frameCount > readyFrame;
        internal double SlotReadMs { get; private set; }
        internal (double LoadMs, double WriteMs, double ActivationMs, double ViewsMs, double TotalMs) LastTransition { get; private set; }

        internal void Initialize(GameState gameState, LootCatalog lootCatalog)
        {
            state = gameState;
            catalog = lootCatalog;
        }

        private void Start()
        {
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // The active scene is known here. Never open a player profile for the item test.
            if (scene.path == "Assets/TrashHunter/Scenes/ItemTest.unity")
            {
                if (!TryGetScope(scene, RunLocation.Search, out var test))
                    throw new InvalidOperationException("ItemTest requires a configured search scope.");
                state.StartItemTest(test.Session.TestItems, test.EntryPose);
                Activate(test);
                return;
            }
#endif
            var start = Time.realtimeSinceStartupAsDouble;
            state.LoadSlot();
            SlotReadMs = Elapsed(start);
            if (state.SlotLoaded && !state.HasRun)
                state.StartNewRun();
            if (scene.path == PathFor(state.Location, state.Yard) &&
                TryGetScope(scene, state.Location, out var scope))
                Activate(scope);
            else
                BeginMove(state.Location);
        }

        internal bool SaveAndTravel(Func<bool> write)
        {
            if (!HasControl)
                return false;

#if UNITY_EDITOR
            if (state.IsItemTest)
                return true;
#endif
            busy = true;
            var start = Time.realtimeSinceStartupAsDouble;
            if (!write())
            {
                busy = false;
                return false;
            }

            BeginMove(state.Location, start: start, writeMs: state.LastWriteMs);
            return true;
        }

        internal void Depart(bool secondYard = false) =>
            DepartTo(secondYard ? SearchYard.Workshop : SearchYard.Service);

        internal void DepartResidential() => DepartTo(SearchYard.Residential);
        internal void DepartStarter() => DepartTo(SearchYard.Starter);

        private void DepartTo(SearchYard yard)
        {
            if (!HasControl || !state.CanDepart(yard))
                return;
            if (state.Snapshot.debtCollectors &&
                state.Snapshot.debtStrikes == 1 && Debt.Overdue(state.Snapshot) > 0)
            {
                state.ConfirmDebtDefeat();
                active.RestoreSettlement();
                return;
            }
            BeginMove(RunLocation.Search, state.Expedition, yard: yard);
        }

        internal bool RetrySlot()
        {
            if (!OpenRun() || PathFor(state.Location, state.Yard) == active.gameObject.scene.path)
                return true;

            BeginMove(state.Location);
            return false;
        }

        private bool OpenRun() => state.LoadSlot() && (state.HasRun || state.StartNewRun());

        private string PathFor(RunLocation location, SearchYard yard) => location == RunLocation.Search ? yard switch
        {
            SearchYard.Workshop => SecondYardPath,
            SearchYard.Residential => ResidentialYardPath,
            SearchYard.Starter => StarterYardPath,
            _ => paths[location]
        } : paths[location];

        private void BeginMove(RunLocation location, int? departure = null, double? start = null, double writeMs = 0,
            SearchYard yard = SearchYard.Service)
        {
            busy = true;
            pending = departure.HasValue ? null : location;
            active?.ShowTransition(false, departure.HasValue);
            StartCoroutine(Move(location, departure, departure.HasValue ? yard : state.Yard,
                start ?? Time.realtimeSinceStartupAsDouble, writeMs));
        }

        private IEnumerator Move(RunLocation location, int? departure, SearchYard yard, double start, double writeMs)
        {
            var source = SceneManager.GetActiveScene();
            var path = PathFor(location, yard);
            var destination = default(Scene);
            var loadStart = Time.realtimeSinceStartupAsDouble;

            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (mode == LoadSceneMode.Additive && scene.path == path)
                    destination = scene;
            }

            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                var load = Load(path);
                if (load != null)
                    yield return load;
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
            }

            var loadMs = Elapsed(loadStart);
            if (!destination.isLoaded || !TryGetScope(destination, location, out var scope))
            {
                if (destination.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(destination);
                busy = false;
                retryAfterFrame = Time.frameCount;
                active?.ShowTransition(true, departure.HasValue);
                yield break;
            }

            if (departure.HasValue)
            {
                RunSnapshot next;
                using (PrepareDepartureMarker.Auto())
                {
                    var pile = scope.Session.PreparePile(catalog);
                    next = state.PrepareDeparture(departure.Value, pile, scope.EntryPose, yard);
                }

                bool saved;
                using (CommitDepartureMarker.Auto())
                    saved = next != null && state.Publish(next);
                if (!saved)
                {
                    yield return SceneManager.UnloadSceneAsync(destination);
                    busy = false;
                    active.RestoreSettlement();
                    yield break;
                }
                writeMs = state.LastWriteMs;
                pending = location;
            }

            var activationStart = Time.realtimeSinceStartupAsDouble;
            SceneManager.SetActiveScene(destination);
            yield return SceneManager.UnloadSceneAsync(source);
            var activationMs = Elapsed(activationStart);
            var viewsStart = Time.realtimeSinceStartupAsDouble;
            Activate(scope);
            LastTransition = (loadMs, writeMs, activationMs, Elapsed(viewsStart), Elapsed(start));
        }

        private void Activate(SearchSceneScope scope)
        {
            active = scope;
            active.Mount();
            readyFrame = Time.frameCount;
            pending = null;
            busy = false;
        }

        private static bool TryGetScope(Scene scene, RunLocation location, out SearchSceneScope scope)
        {
            scope = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<SearchSceneScope>(out var candidate))
                    continue;
                if (scope != null || !candidate.IsConfiguredFor(location))
                    return false;
                scope = candidate;
            }
            return scope != null;
        }

        private static AsyncOperation Load(string path)
        {
            if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                return null;

            try
            {
                return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private void Update()
        {
            if (busy || !pending.HasValue || Time.frameCount <= retryAfterFrame)
                return;

            var keys = Keyboard.current;
            if (keys?.enterKey.wasPressedThisFrame == true || keys?.numpadEnterKey.wasPressedThisFrame == true)
                BeginMove(pending.Value);
            else if (keys?.escapeKey.wasPressedThisFrame == true)
                Application.Quit();
        }

        private void OnGUI()
        {
            if (active != null || busy || !pending.HasValue)
                return;

            // A failed cold load may have no scene HUD to display the retry prompt.
            startupStrings ??= new UiStrings();
            var box = new Rect((Screen.width - 460) / 2f, (Screen.height - 96) / 2f, 460, 96);
            GUILayout.BeginArea(box, GUI.skin.box);
            GUILayout.Label(startupStrings.Get("transition.failed"));
            GUILayout.Label(startupStrings.Get("transition.actions"));
            GUILayout.EndArea();
        }

        private static double Elapsed(double start) => (Time.realtimeSinceStartupAsDouble - start) * 1000;
    }
}
