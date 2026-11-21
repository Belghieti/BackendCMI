using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Enums
{
    public enum FieldType
    {
        // Basic inputs
        Text = 0,
        TextArea = 1,
        Number = 2,
        Decimal = 3,

        // Date & Time
        Date = 4,
        Time = 5,
        DateTime = 6,

        // Selection
        Select = 7,
        MultiSelect = 8,
        Radio = 9,
        Checkbox = 10,
        Switch = 11,

        // Advanced
        File = 12,
        Image = 13,
        Signature = 14,
        Lookup = 15,
        Hidden = 16,
        Password = 17,
        Color = 18,
        Rating = 19,
        Slider = 20,

        // Text enhancements
        Email = 21,
        Url = 22,
        Phone = 23,
        RichText = 24,

        // Computed / system
        Computed = 25,
        Separator = 26,
        SectionHeader = 27
    }

}
