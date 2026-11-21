namespace CMIBills.MerchantConfiguration.MenuLines
{
    public partial interface IMenuLinesAppService
    {
        //Write your custom code here...

        Task<List<MenuLineDto>> GetForCurrentUserAsync();
    }
}