namespace CMIBills.POSAuthentication.Shared
{
    public abstract class LookupDtoBase<TKey>
    {
        public TKey Id { get; set; }

        public string DisplayName { get; set; } = null!;
    }
}