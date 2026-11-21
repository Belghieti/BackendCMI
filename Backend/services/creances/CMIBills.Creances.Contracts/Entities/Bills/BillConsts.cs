namespace CMIBills.Creances.Bills
{
    public static class BillConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Bill." : string.Empty);
        }

        public const int ReferenceMaxLength = 255;
        public const int ExternalReferenceMaxLength = 255;
        public const int NameMaxLength = 255;
        public const int CategoryMaxLength = 100;
        public const int CurrencyMaxLength = 3;
        public const int PriorityMaxLength = 20;
        public const int StatusMaxLength = 20;
        public const int FtouratiIdMaxLength = 100;
    }
}