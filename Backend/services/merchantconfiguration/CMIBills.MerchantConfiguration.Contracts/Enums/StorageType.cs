using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Enums
{
    public enum StorageType
    {
        /// <summary>
        /// Plain text value.
        /// </summary>
        String = 0,

        /// <summary>
        /// Whole number type.
        /// </summary>
        Int = 1,

        /// <summary>
        /// Decimal or float number type.
        /// </summary>
        Decimal = 2,

        /// <summary>
        /// Date-only value.
        /// </summary>
        Date = 3,

        /// <summary>
        /// Full date and time value.
        /// </summary>
        DateTime = 4,

        /// <summary>
        /// Boolean (true/false) value.
        /// </summary>
        Bool = 5,

        /// <summary>
        /// JSON or serialized object/array.
        /// </summary>
        Json = 6,

        /// <summary>
        /// Binary data (for files or signatures).
        /// </summary>
        Binary = 7
    }

}
