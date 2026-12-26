namespace DTech.InAppFlex
{
	public interface IStoreSpecificProductInfo : IProductInfo
	{
		// Return null or an empty string when the store has no override.
		string GetStoreIdOverride(string storeName);
	}
}
