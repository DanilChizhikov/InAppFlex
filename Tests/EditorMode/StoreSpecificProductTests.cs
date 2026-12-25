using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace DTech.InAppFlex.Tests.EditorMode
{
    public sealed class StoreSpecificProductTests
    {
        private ProductCollection _collection;
        private FakeStoreService _store;
        private FakeProductService _products;
        private FakePurchaseService _purchases;
        private InAppPurchaseService _service;

        [SetUp]
        public void SetUp()
        {
            _collection = ScriptableObject.CreateInstance<ProductCollection>();
            _store = new FakeStoreService();
            _products = new FakeProductService();
            _purchases = new FakePurchaseService();
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
            Object.DestroyImmediate(_collection);
        }

        [TestCase(GooglePlay.Name, "android.coins")]
        [TestCase(AppleAppStore.Name, "ios.coins")]
        [TestCase("CustomStore", "custom.coins")]
        [TestCase("OtherStore", "legacy.coins")]
        public void ActiveStoreIdIsUsedForFetchPriceAndPurchase(string storeName, string storeId)
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "legacy.coins");
            StoreFixtures.AddStoreId(_collection, 0, GooglePlay.Name, "android.coins");
            StoreFixtures.AddStoreId(_collection, 0, AppleAppStore.Name, "ios.coins");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "custom.coins");
            Product product = StoreFixtures.CreateProduct(storeId, ProductType.Consumable, 2.99m, "USD");
            _products.AddProduct(product);
            CreateService(storeName);
            IPurchaseResponse response = null;
            _service.OnPurchased += result => response = result;

            _service.Initialize();
            Assert.IsTrue(_service.IsInitialized);
            CollectionAssert.AreEqual(new[] { storeId }, _products.LastRequested.Select(item => item.id));
            Assert.AreEqual(2.99m, _service.GetPrice("coins"));
            Assert.AreEqual("USD", _service.GetStringCurrency("coins"));

            _service.Purchase("coins", true);
            Assert.AreSame(product, _purchases.PurchasedProducts.Single());
            PendingOrder order = StoreFixtures.CreatePendingOrder(product, "tx1");
            _purchases.RaisePending(order);
            Assert.AreEqual("coins", response.ProductId);
            Assert.IsFalse(response.IsRestored);
            Assert.IsTrue(response.IsAutoConfirm);
            Assert.AreSame(order, _purchases.ConfirmedOrders.Single());
        }

        [Test]
        public void RestoreAndSubscriptionLookupUseTheSelectedId()
        {
            const string storeId = "custom.vip";
            StoreFixtures.AddProduct(_collection, "vip", ProductType.Subscription, "legacy.vip");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", storeId);
            Product product = StoreFixtures.CreateProduct(storeId, ProductType.Subscription, 5m, "USD");
            _products.AddProduct(product);
            _purchases.FetchedOrders = StoreFixtures.CreateOrders(StoreFixtures.CreatePendingOrder(product, "restored"));
            CreateService("CustomStore");
            IPurchaseResponse response = null;
            _service.OnPurchased += result => response = result;

            _service.Initialize();
            Assert.IsTrue(_service.IsInitialized);
            Assert.AreEqual("vip", response.ProductId);
            Assert.IsTrue(response.IsRestored);
            var purchased = new FakePurchasedProductInfo(storeId, StoreFixtures.CreateSubscriptionInfo(storeId));
            _purchases.RaiseConfirmed(StoreFixtures.CreateConfirmedOrder(product, "confirmed", purchased));
            Assert.IsTrue(_service.TryGetSubscriptionInfo("vip", out SubscriptionInfo info));
            Assert.IsNotNull(info);
        }

        [Test]
        public void MissingFallbackDoesNotUseAnotherStoresId()
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "");
            StoreFixtures.AddStoreId(_collection, 0, GooglePlay.Name, "android.coins");
            StoreFixtures.AddProduct(_collection, "vip", ProductType.Subscription, "all.vip");
            _products.AddProduct(StoreFixtures.CreateProduct("all.vip", ProductType.Subscription, 1m, "USD"));
            CreateService(AppleAppStore.Name);
            LogAssert.Expect(LogType.Warning, new Regex("Product: coins has no store id and is skipped"));

            _service.Initialize();

            Assert.IsTrue(_service.IsInitialized);
            CollectionAssert.AreEqual(new[] { "all.vip" }, _products.LastRequested.Select(item => item.id));
            _service.Purchase("coins");
            Assert.IsEmpty(_purchases.PurchasedProducts);
        }

        [Test]
        public void StoreOverrideCanBeUsedWithoutFallback()
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "custom.coins");
            _products.AddProduct(StoreFixtures.CreateProduct("custom.coins", ProductType.Consumable, 1m, "USD"));
            CreateService("CustomStore");

            _service.Initialize();

            Assert.IsTrue(_service.IsInitialized);
            CollectionAssert.AreEqual(new[] { "custom.coins" }, _products.LastRequested.Select(item => item.id));
        }

        [Test]
        public void ConflictingOverridesFailInitializationBeforeConnection()
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "legacy.coins");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "one");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "two");
            CreateService("CustomStore");
            LogAssert.Expect(ServiceFixture.StoreFailureLogType, new Regex("conflicting IDs for store"));

            _service.Initialize();

            Assert.IsFalse(_service.IsInitialized);
            Assert.AreEqual(0, _store.ConnectCalls);
        }

        [Test]
        public void DuplicateResolvedIdsFailInitializationBeforeConnection()
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "legacy.coins");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "same");
            StoreFixtures.AddProduct(_collection, "vip", ProductType.Subscription, "same");
            CreateService("CustomStore");
            LogAssert.Expect(ServiceFixture.StoreFailureLogType, new Regex("Duplicate product store ID 'same'"));

            _service.Initialize();

            Assert.IsFalse(_service.IsInitialized);
            Assert.AreEqual(0, _store.ConnectCalls);
        }

        [Test]
        public void LegacyCustomCollectionDoesNotNeedToImplementNewInterface()
        {
            var legacy = new LegacyProductInfo();
            var collection = new CustomCollection(legacy);
            _products.AddProduct(StoreFixtures.CreateProduct(legacy.StoreId, legacy.Type, 2m, "USD"));
            _service = new InAppPurchaseService(collection, Array.Empty<IRestoreAdapter>(), _store, _products,
                _purchases, "CustomStore");
            _service.Initialize();

            Assert.IsTrue(_service.IsInitialized);
            Assert.AreEqual("old.product", _products.LastRequested.Single().id);
        }

        [Test]
        public void CustomCollectionCanProvideItsOwnStoreIdResolver()
        {
            var collection = new CustomCollection(new CustomProductInfo());
            _products.AddProduct(StoreFixtures.CreateProduct("custom.product", ProductType.Consumable, 2m, "USD"));
            _service = new InAppPurchaseService(collection, Array.Empty<IRestoreAdapter>(), _store, _products,
                _purchases, "CustomStore");
            _service.Initialize();

            Assert.IsTrue(_service.IsInitialized);
            Assert.AreEqual("custom.product", _products.LastRequested.Single().id);
        }

        private void CreateService(string storeName)
        {
            _service = new InAppPurchaseService(_collection, Array.Empty<IRestoreAdapter>(), _store, _products, _purchases,
                storeName);
        }

        private sealed class CustomCollection : IProductCollection
        {
            private readonly IProductInfo _product;

            public int Count => 1;
            public IProductInfo this[int index] => _product;

            public CustomCollection(IProductInfo product)
            {
                _product = product;
            }
        }

        private class LegacyProductInfo : IProductInfo
        {
            public string Id => "product";
            public ProductType Type => ProductType.Consumable;
            public string StoreId => "old.product";
            public float DefaultPrice => 0;
            public string DefaultCurrency => "";
        }

        private sealed class CustomProductInfo : LegacyProductInfo, IStoreSpecificProductInfo
        {
            public string GetStoreIdOverride(string storeName) => storeName == "CustomStore" ? "custom.product" : null;
        }
    }
}
