using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Purchasing;

namespace DTech.InAppFlex.Tests.EditorMode
{
    public sealed class ProductCollectionTests
    {
        private ProductCollection _collection;

        [SetUp]
        public void SetUp()
        {
            _collection = ScriptableObject.CreateInstance<ProductCollection>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_collection);
        }

        [Test]
        public void IsEmptyByDefault()
        {
            Assert.AreEqual(0, _collection.Count);
        }

        [Test]
        public void ExposesSerializedProductsInOrder()
        {
            SerializedObject serializedCollection = new SerializedObject(_collection);
            SerializedProperty products = serializedCollection.FindProperty("_products");
            products.arraySize = 2;
            SetProduct(products.GetArrayElementAtIndex(0), "coins", ProductType.Consumable, "com.game.coins");
            SetProduct(products.GetArrayElementAtIndex(1), "vip", ProductType.Subscription, "com.game.vip");
            serializedCollection.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(2, _collection.Count);
            Assert.AreEqual("coins", _collection[0].Id);
            Assert.AreEqual(ProductType.Consumable, _collection[0].Type);
            Assert.AreEqual("com.game.coins", _collection[0].StoreId);
            Assert.AreEqual("vip", _collection[1].Id);
            Assert.AreEqual(ProductType.Subscription, _collection[1].Type);
            Assert.AreEqual("com.game.vip", _collection[1].StoreId);
        }

        [Test]
        public void ExposesFallbackPriceAndCurrency()
        {
            StoreFixtures.AddProduct(_collection, "noads", ProductType.NonConsumable, "com.game.noads", 4.99f, "EUR");

            Assert.AreEqual(4.99m, _collection[0].DefaultPrice);
            Assert.AreEqual("EUR", _collection[0].DefaultCurrency);
        }

        [Test]
        public void LegacySerializedProductKeepsItsDefaultStoreId()
        {
            string path = $"Assets/InAppFlexLegacyProduct-{System.Guid.NewGuid():N}.asset";
            string scriptGuid = AssetDatabase.AssetPathToGUID(
                AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(_collection)));
            string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\n" +
                          "MonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_Enabled: 1\n" +
                          $"  m_Script: {{fileID: 11500000, guid: {scriptGuid}, type: 3}}\n" +
                          "  m_Name: LegacyProduct\n  _products:\n" +
                          "  - <Id>k__BackingField: coins\n    <Type>k__BackingField: 0\n" +
                          "    <StoreId>k__BackingField: legacy.coins\n" +
                          "    <DefaultPrice>k__BackingField: 1.99\n    <DefaultCurrency>k__BackingField: USD\n";
            try
            {
                System.IO.File.WriteAllText(path, yaml);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ProductCollection legacy = AssetDatabase.LoadAssetAtPath<ProductCollection>(path);

                Assert.IsNotNull(legacy);
                Assert.AreEqual(1, legacy.Count);
                Assert.AreEqual("coins", legacy[0].Id);
                Assert.AreEqual("legacy.coins", legacy[0].StoreId);
                Assert.AreEqual("legacy.coins", legacy[0].ResolveStoreId(GooglePlay.Name));
                Assert.AreEqual("legacy.coins", legacy[0].ResolveStoreId("CustomStore"));
                Assert.AreEqual(1.99f, legacy[0].DefaultPrice);
                Assert.AreEqual("USD", legacy[0].DefaultCurrency);
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [TestCase(GooglePlay.Name, "android.coins")]
        [TestCase(AppleAppStore.Name, "ios.coins")]
        [TestCase("CustomStore", "custom.coins")]
        [TestCase("customstore", "legacy.coins")]
        [TestCase("UnknownStore", "legacy.coins")]
        [TestCase("BlankOverride", "legacy.coins")]
        public void ResolvesStoreSpecificIdWithoutChangingLegacyProperty(string store, string expected)
        {
            StoreFixtures.AddProduct(_collection, "coins", ProductType.Consumable, "legacy.coins");
            StoreFixtures.AddStoreId(_collection, 0, GooglePlay.Name, "android.coins");
            StoreFixtures.AddStoreId(_collection, 0, AppleAppStore.Name, "ios.coins");
            StoreFixtures.AddStoreId(_collection, 0, "CustomStore", "custom.coins");
            StoreFixtures.AddStoreId(_collection, 0, "BlankOverride", " ");

            Assert.AreEqual(expected, _collection[0].ResolveStoreId(store));
            Assert.AreEqual("legacy.coins", _collection[0].StoreId);
        }

        private static void SetProduct(SerializedProperty product, string id, ProductType type, string storeId)
        {
            product.FindPropertyRelative("<Id>k__BackingField").stringValue = id;
            product.FindPropertyRelative("<Type>k__BackingField").intValue = (int)type;
            product.FindPropertyRelative("<StoreId>k__BackingField").stringValue = storeId;
        }
    }
}