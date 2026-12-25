using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.TestTools;

namespace DTech.InAppFlex.Tests.EditorMode
{
    public sealed class EditorFakeStoreDialogBridgeTests
    {
        [TestCase("fake", 2)]
        [TestCase(GooglePlay.Name, 0)]
        [TestCase(AppleAppStore.Name, 0)]
        [TestCase("CustomStore", 0)]
        public void NotifiesSynchronouslyOnlyForTheFakeStore(string storeName, int expected)
        {
            int notifications = 0;
            void Handler() => notifications++;
            EditorFakeStoreDialogBridge.NativeDialogCreated += Handler;
            try
            {
                using var fixture = new ServiceFixture(storeName);
                fixture.Service.Initialize();
                Assert.IsTrue(fixture.Service.IsInitialized);
                Assert.AreEqual(expected / 2, notifications);

                fixture.Service.Purchase("coins");
                Assert.AreEqual(expected, notifications);
                Assert.AreEqual(1, fixture.Purchases.PurchasedProducts.Count);
            }
            finally
            {
                EditorFakeStoreDialogBridge.NativeDialogCreated -= Handler;
            }
        }

        [Test]
        public void EditorPresentationFailureDoesNotInterruptPurchase()
        {
            using var fixture = new ServiceFixture("fake");
            fixture.Service.Initialize();

            void Handler() => throw new InvalidOperationException("test presentation failure");
            EditorFakeStoreDialogBridge.NativeDialogCreated += Handler;
            try
            {
                LogAssert.Expect(LogType.Warning, "[InAppFlex] Could not intercept Fake Store dialog: test presentation failure");
                fixture.Service.Purchase("coins");

                var order = StoreFixtures.CreatePendingOrder(fixture.Coins, "tx1");
                fixture.Purchases.RaisePending(order);
                Assert.AreEqual(1, fixture.Purchased.Count);
            }
            finally
            {
                EditorFakeStoreDialogBridge.NativeDialogCreated -= Handler;
            }
        }
    }
}
