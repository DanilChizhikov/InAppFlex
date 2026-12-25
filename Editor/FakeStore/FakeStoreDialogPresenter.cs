using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DTech.InAppFlex.Editor
{
    [InitializeOnLoad]
    internal static class FakeStoreDialogPresenter
    {
        private const string MenuPath = "Tools/DTech/InAppFlex/Modern Fake Store Dialog";
        private const string PreferenceKey = "DTech.InAppFlex.ModernFakeStoreDialog";

        private static FakeStoreDialogWindow _window;
        private static Behaviour _ignoredSource;

        private static bool Enabled => EditorPrefs.GetBool(PreferenceKey, true);

        static FakeStoreDialogPresenter()
        {
            EditorApplication.hierarchyChanged += HierarchyChangedHandler;
            EditorApplication.playModeStateChanged += PlayModeStateChangedHandler;
            AssemblyReloadEvents.beforeAssemblyReload += CloseWindow;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PreferenceKey, !Enabled);
            if (Enabled)
            {
                _ignoredSource = null;
                HierarchyChangedHandler();
            }
            else
            {
                CloseWindow();
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void CloseWindow()
        {
            if (_window != null)
            {
                _window.Close();
            }
        }

        private static void HierarchyChangedHandler()
        {
            if (!EditorApplication.isPlaying || !EditorApplication.isPlayingOrWillChangePlaymode ||
                !Enabled || FakeStoreDialogRequest.NativeWindowType == null)
            {
                return;
            }

            if (_window != null)
            {
                if (_window.HasSource)
                {
                    return;
                }

                CloseWindow();
            }

            // Hierarchy changes, rather than per-frame searches, drive detection in Editor play mode.
            var source = Object.FindFirstObjectByType(FakeStoreDialogRequest.NativeWindowType) as Behaviour;
            if (source == null || source == _ignoredSource || !source.enabled)
            {
                return;
            }

            if (!FakeStoreDialogRequest.TryCreate(source, out FakeStoreDialogRequest request))
            {
                _ignoredSource = source;
                Debug.LogWarning("[InAppFlex] The installed Unity IAP Fake Store UI is not supported. Using its original dialog.");
                return;
            }

            try
            {
                _window = ScriptableObject.CreateInstance<FakeStoreDialogWindow>();
                _window.Initialize(request, WindowClosedHandler);
                request.Suppress();
                _window.ShowUtility();
            }
            catch (Exception exception)
            {
                _ignoredSource = source;
                CloseWindow();
                request.Restore();
                Debug.LogWarning($"[InAppFlex] Could not display the modern Fake Store dialog: {exception.Message}");
            }
        }

        private static void WindowClosedHandler(FakeStoreDialogWindow window, Behaviour source)
        {
            if (_window == window)
            {
                _window = null;
                _ignoredSource = source;
            }
        }

        private static void PlayModeStateChangedHandler(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _ignoredSource = null;
                HierarchyChangedHandler();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                CloseWindow();
                _ignoredSource = null;
            }
        }
    }
}
