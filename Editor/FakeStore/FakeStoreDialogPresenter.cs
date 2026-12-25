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

        private static FakeStoreDialogRequest _pendingRequest;
        private static FakeStoreDialogWindow _window;
        private static Behaviour _ignoredSource;

        private static bool Enabled => EditorPrefs.GetBool(PreferenceKey, true);
        private static bool CanPresent => EditorApplication.isPlaying &&
                                          EditorApplication.isPlayingOrWillChangePlaymode && Enabled;

        static FakeStoreDialogPresenter()
        {
            EditorFakeStoreDialogBridge.NativeDialogCreated += CaptureNativeDialog;
            EditorApplication.hierarchyChanged += CaptureNativeDialog;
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
                CaptureNativeDialog();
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
            ReleasePendingRequest();
            if (_window != null)
            {
                _window.Close();
            }
        }

        private static void ReleasePendingRequest()
        {
            EditorApplication.delayCall -= ShowPendingWindow;
            _pendingRequest?.Restore();
            _pendingRequest = null;
        }

        private static void CaptureNativeDialog()
        {
            if (!CanPresent || FakeStoreDialogRequest.NativeWindowType == null)
            {
                return;
            }

            if (_pendingRequest != null)
            {
                if (_pendingRequest.Source != null)
                {
                    return;
                }

                ReleasePendingRequest();
            }

            if (_window != null)
            {
                if (_window.HasSource)
                {
                    return;
                }

                CloseWindow();
            }

            var source = Object.FindAnyObjectByType(FakeStoreDialogRequest.NativeWindowType) as Behaviour;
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

            // The Fake Store creates the native dialog synchronously during PurchaseProduct/FetchProducts.
            // Hide it before the Game view can repaint; show the editor utility outside the originating GUI event.
            request.Suppress();
            _pendingRequest = request;
            EditorApplication.delayCall += ShowPendingWindow;
        }

        private static void ShowPendingWindow()
        {
            FakeStoreDialogRequest request = _pendingRequest;
            _pendingRequest = null;
            if (request == null)
            {
                return;
            }

            if (!CanPresent || request.Source == null)
            {
                request.Restore();
                return;
            }

            try
            {
                _window = ScriptableObject.CreateInstance<FakeStoreDialogWindow>();
                _window.Initialize(request, WindowClosedHandler);
                _window.ShowUtility();
            }
            catch (Exception exception)
            {
                _ignoredSource = request.Source;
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
                CaptureNativeDialog();
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                CloseWindow();
                _ignoredSource = null;
            }
        }
    }
}
