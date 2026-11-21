namespace CMIBills.Payment.Receipts
{
    public static class ReceiptConsts
    {
        private const string DefaultSorting = "{0}CreationTime desc";

        public static string GetDefaultSorting(bool withEntityName)
        {
            return string.Format(DefaultSorting, withEntityName ? "Receipt." : string.Empty);
        }

        public const int ReceiptNumberMaxLength = 100;
        public const int TemplateMaxLength = 100;
        public const int FormatMaxLength = 20;

        public static class Templates
        {
            public const string Porteur = "Porteur";
            public const string Commercant = "Commercant";
        }

        public static class Formats
        {
            public const string Text = "TEXT";
        }
    }
}
