using System;
using UnityEngine;
using UnityEngine.Purchasing;

namespace DTech.InAppFlex
{
	[Serializable]
	internal sealed class ProductInfo : IStoreSpecificProductInfo
	{
		[field: SerializeField] public string Id { get; private set; }
		[field: SerializeField] public ProductType Type { get; private set; }
		[field: SerializeField, Tooltip("Default product ID used when the active store has no override.")]
		public string StoreId { get; private set; }
		[SerializeField, Tooltip("Optional IDs keyed by the exact Unity IAP store name, e.g. GooglePlay, AppleAppStore, fake or a custom store.")]
		private StoreIdOverride[] _storeIds = Array.Empty<StoreIdOverride>();

		[field: SerializeField, Min(0f)] public float DefaultPrice { get; private set; }
		[field: SerializeField] public string DefaultCurrency { get; private set; }

		public string GetStoreIdOverride(string storeName)
		{
			string storeId = null;
			if (_storeIds == null)
			{
				return null;
			}

			foreach (StoreIdOverride entry in _storeIds)
			{
				if (!string.Equals(entry.StoreName, storeName, StringComparison.Ordinal) ||
				    string.IsNullOrWhiteSpace(entry.StoreId))
				{
					continue;
				}

				if (storeId != null && !string.Equals(storeId, entry.StoreId, StringComparison.Ordinal))
				{
					throw new InvalidOperationException($"Product '{Id}' has conflicting IDs for store '{storeName}'.");
				}

				storeId = entry.StoreId;
			}

			return storeId;
		}

		[Serializable]
		private struct StoreIdOverride
		{
			[field: SerializeField] public string StoreName { get; private set; }
			[field: SerializeField] public string StoreId { get; private set; }
		}
	}
}