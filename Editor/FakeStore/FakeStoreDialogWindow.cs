using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DTech.InAppFlex.Editor
{
    internal sealed class FakeStoreDialogWindow : EditorWindow
    {
        private const string StylesGuid = "57d01dc07ada4e5c8878d825120cea85";
        private const string EnvironmentSuffix = "\n\n[Environment: FakeStore]";
        private const string PurchasePrefix = "Do you want to Purchase ";

        private FakeStoreDialogRequest _request;
        private Action<FakeStoreDialogWindow, Behaviour> _closed;
        private DropdownField _result;
        private bool _resolved;

        internal bool HasSource => _request?.Source != null;

        internal void Initialize(FakeStoreDialogRequest request, Action<FakeStoreDialogWindow, Behaviour> closed)
        {
            _request = request;
            _closed = closed;
            titleContent = new GUIContent("InAppFlex · Fake Store");
            float height = request.Options == null ? 248 : 304;
            minSize = new Vector2(380, height);
            maxSize = new Vector2(640, height + 180);
            Rect main = EditorGUIUtility.GetMainWindowPosition();
            position = new Rect(main.center.x - 220, main.center.y - height / 2, 440, height);
        }

        public void CreateGUI()
        {
            if (_request == null)
            {
                Close();
                return;
            }

            try
            {
                BuildContent();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[InAppFlex] Failed to build Fake Store UI: {exception.Message}");
                Close();
            }
        }

        private void BuildContent()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
            root.AddToClassList("fake-store");
            root.EnableInClassList("fake-store--light", !EditorGUIUtility.isProSkin);

            string path = AssetDatabase.GUIDToAssetPath(StylesGuid);
            var stylesheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
            if (stylesheet == null)
            {
                throw new InvalidOperationException("Fake Store stylesheet is missing.");
            }

            if (!root.styleSheets.Contains(stylesheet))
            {
                root.styleSheets.Add(stylesheet);
            }

            string query = _request.Query.Replace(EnvironmentSuffix, string.Empty).Trim();
            bool purchase = query.StartsWith(PurchasePrefix, StringComparison.Ordinal) &&
                            query.EndsWith("?", StringComparison.Ordinal);
            string detail = purchase ? query.Substring(PurchasePrefix.Length, query.Length - PurchasePrefix.Length - 1)
                                     : query;

            var content = new ScrollView(ScrollViewMode.Vertical);
            content.AddToClassList("fake-store__content");
            root.Add(content);
            content.Add(NewLabel("●  TEST MODE", "fake-store__badge"));
            content.Add(NewLabel(purchase ? "Confirm test purchase" : "Test store request", "fake-store__title"));
            content.Add(NewLabel("Simulated transaction. No real payment is made.", "fake-store__subtitle"));

            var card = new VisualElement();
            card.AddToClassList("fake-store__card");
            card.Add(NewLabel(purchase ? "PRODUCT SKU" : "REQUEST", "fake-store__eyebrow"));
            card.Add(NewLabel(detail, "fake-store__detail"));
            content.Add(card);

            if (_request.Options != null)
            {
                _result = new DropdownField("Simulated result", _request.Options, _request.SelectedOption);
                _result.AddToClassList("fake-store__result");
                content.Add(_result);
            }

            var actions = new VisualElement();
            actions.AddToClassList("fake-store__actions");
            if (_request.CanCancel)
            {
                var cancel = new Button(() => Resolve(false))
                {
                    text = _request.CancelText ?? "Cancel",
                    name = "fake-store-cancel"
                };
                cancel.AddToClassList("fake-store__secondary");
                actions.Add(cancel);
            }

            string confirmText = _request.Options != null ? "Apply result" :
                purchase ? "Approve purchase" : _request.ApproveText;
            var confirm = new Button(() => Resolve(true)) { text = confirmText, name = "fake-store-approve" };
            confirm.AddToClassList("fake-store__primary");
            actions.Add(confirm);
            root.Add(actions);
        }

        internal void Resolve(bool approve)
        {
            if (_resolved || !HasSource || (!approve && !_request.CanCancel))
            {
                return;
            }

            _resolved = true;
            rootVisualElement.SetEnabled(false);
            try
            {
                _request.Respond(approve, _result?.index ?? _request.SelectedOption);
            }
            catch (Exception exception)
            {
                _resolved = false;
                Debug.LogWarning($"[InAppFlex] Fake Store response failed: {exception.Message}");
            }

            Close();
        }

        private static Label NewLabel(string text, string className)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(className);
            return label;
        }

        private void OnDestroy()
        {
            if (!_resolved)
            {
                _request?.Restore();
            }

            _closed?.Invoke(this, _request?.Source);
            _request = null;
            _closed = null;
        }
    }
}
