namespace DTech.InAppFlex
{
	public static class ProductInfoExtensions
	{
		public static string ResolveStoreId(this IProductInfo productInfo, string storeName)
		{
			if (productInfo is IStoreSpecificProductInfo storeSpecific && !string.IsNullOrEmpty(storeName))
			{
				string storeId = storeSpecific.GetStoreIdOverride(storeName);
				if (!string.IsNullOrWhiteSpace(storeId))
				{
					return storeId;
				}
			}

			return productInfo?.StoreId;
		}
	}
}
