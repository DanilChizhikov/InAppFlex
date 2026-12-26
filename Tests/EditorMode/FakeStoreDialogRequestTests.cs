using System;
using System.Collections.Generic;
using System.Reflection;
using DTech.InAppFlex.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace DTech.InAppFlex.Tests.EditorMode
{
    public sealed class FakeStoreDialogRequestTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _host;
        private Behaviour _native;
        private int _approvals;
        private int _cancellations;
        private int _selected;

        [SetUp]
        public void SetUp()
        {
            Assert.IsNotNull(FakeStoreDialogRequest.NativeWindowType);
            _host = new GameObject("Fake Store dialog test");
            _native = (Behaviour)_host.AddComponent(FakeStoreDialogRequest.NativeWindowType);
            _approvals = 0;
            _cancellations = 0;
            _selected = -1;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void StandardRequestKeepsNativeApprovalAndCancellationCallbacks()
        {
            Configure(() => _approvals++, () => _cancellations++, null);
            Assert.IsTrue(FakeStoreDialogRequest.TryCreate(_native, out FakeStoreDialogRequest request));
            Assert.IsTrue(request.CanCancel);
            Assert.IsNull(request.Options);
            Assert.AreEqual("Buy", request.ApproveText);
            request.Suppress();
            Assert.IsFalse(_native.enabled);

            request.Respond(true, 0);
            Assert.AreEqual(1, _approvals);
            Assert.AreEqual(0, _cancellations);
            request.Respond(false, 0);
            Assert.AreEqual(1, _cancellations);
        }

        [Test]
        public void DeveloperRequestKeepsNativeResultOptionsAndSelectedIndex()
        {
            var options = new List<string> { "Success", "UserCancelled", "PaymentDeclined" };
            Invoke("ConfigureDropdownOptions", options);
            Configure(() => _approvals++, null, index => _selected = index);
            Assert.IsTrue(FakeStoreDialogRequest.TryCreate(_native, out FakeStoreDialogRequest request));
            Assert.IsFalse(request.CanCancel);
            CollectionAssert.AreEqual(options, request.Options);
            Assert.AreEqual(0, request.SelectedOption);

            request.Respond(true, 2);
            Assert.AreEqual(2, _selected);
            Assert.AreEqual(1, _approvals);
        }

        [Test]
        public void RestoringNativeDialogDoesNotRespondToPurchase()
        {
            Configure(() => _approvals++, () => _cancellations++, null);
            Assert.IsTrue(FakeStoreDialogRequest.TryCreate(_native, out FakeStoreDialogRequest request));
            request.Suppress();
            request.Restore();

            Assert.IsTrue(_native.enabled);
            Assert.AreEqual(0, _approvals);
            Assert.AreEqual(0, _cancellations);
        }

        [Test]
        public void UnconfiguredNativeDialogIsNotSuppressed()
        {
            Assert.IsFalse(FakeStoreDialogRequest.TryCreate(_native, out _));
            Assert.IsTrue(_native.enabled);
        }

        [Test]
        public void UnrelatedBehaviourIsNeverIntercepted()
        {
            var other = _host.AddComponent<Camera>();
            Assert.IsFalse(FakeStoreDialogRequest.TryCreate(other, out _));
            Assert.IsTrue(other.enabled);
        }

        [Test]
        public void PurchaseDialogLabelsTheNativeCatalogIdentifierAsProductId()
        {
            Configure(() => _approvals++, () => _cancellations++, null);
            Invoke("ConfigureMainDialogText", "Do you want to Purchase catalog.coins?\n\n[Environment: FakeStore]",
                "Buy", "Cancel");
            Assert.IsTrue(FakeStoreDialogRequest.TryCreate(_native, out FakeStoreDialogRequest request));
            var window = ScriptableObject.CreateInstance<FakeStoreDialogWindow>();
            try
            {
                window.Initialize(request, null);
                window.CreateGUI();

                Assert.AreEqual("PRODUCT ID",
                    window.rootVisualElement.Q<Label>(className: "fake-store__eyebrow").text);
                Assert.AreEqual("catalog.coins",
                    window.rootVisualElement.Q<Label>(className: "fake-store__detail").text);
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        private void Configure(Action approve, Action cancel, Action<int> select)
        {
            Invoke("ConfigureMainDialogText", "Do you want to Purchase demo.coins?\n\n[Environment: FakeStore]", "Buy", "Cancel");
            Invoke("AssignCallbacks", approve, cancel, select);
        }

        private void Invoke(string method, params object[] arguments)
        {
            _native.GetType().GetMethod(method, Members).Invoke(_native, arguments);
        }
    }
}
