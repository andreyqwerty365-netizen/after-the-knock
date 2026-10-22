#if UNITY_EDITOR
namespace AfterTheKnock
{
    /// <summary>Compatibility entry point for the current downloaded ready canister.</summary>
    public static class FuelTransferAssetImport
    {
        [UnityEditor.MenuItem("After The Knock/Import ready fuel-transfer canister")]
        public static void Build() => ReadyMechanicPropsImport.Build();
    }
}
#endif
