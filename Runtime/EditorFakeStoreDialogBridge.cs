#if UNITY_EDITOR
using System;
using UnityEngine;

namespace DTech.InAppFlex
{
    internal static class EditorFakeStoreDialogBridge
    {
        internal static event Action NativeDialogCreated;

        internal static void Notify(string storeName)
        {
            if (storeName != "fake")
            {
                return;
            }

            try
            {
                NativeDialogCreated?.Invoke();
            }
            catch (Exception exception)
            {
                // Presentation failures must not interrupt the store transaction.
                Debug.LogWarning($"[InAppFlex] Could not intercept Fake Store dialog: {exception.Message}");
            }
        }
    }
}
#endif
