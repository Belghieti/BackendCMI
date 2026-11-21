using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Consts
{
    public static class SystemKeys
    {
        // Client information
        public const string ClientName = "client.name";
        public const string ClientPhone = "client.phone";
        public const string ClientEmail = "client.email";

        // Article/Item information
        public const string ArticleId = "article.id";
        public const string ArticleName = "article.name";
        public const string ArticleDescription = "article.description";
        public const string ArticleAmount = "article.amount";
        public const string ArticleDueDate = "article.dueDate";

        // General information
        public const string GeneralCountryCode = "general.countryCode";
        public const string GeneralCurrency = "general.currency";

        
        public static readonly List<string> All = new List<string>
        {
            ClientName,
            ClientPhone,
            ClientEmail,
            ArticleId,
            ArticleName,
            ArticleDescription,
            ArticleAmount,
            ArticleDueDate,
            GeneralCountryCode,
            GeneralCurrency
        };
    }
}
