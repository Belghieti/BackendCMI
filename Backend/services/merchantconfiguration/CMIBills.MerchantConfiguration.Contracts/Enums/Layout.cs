using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Enums
{
    public enum Layout
    {
        /// <summary>
        /// Fields displayed one under another (default).
        /// </summary>
        Vertical = 0,

        /// <summary>
        /// Fields displayed side by side in horizontal layout.
        /// </summary>
        Horizontal = 1,

        /// <summary>
        /// Fields arranged in a grid structure.
        /// </summary>
        Grid = 2,

        /// <summary>
        /// Multi-step or tabbed navigation layout.
        /// </summary>
        Wizard = 3,

        /// <summary>
        /// Fields grouped into tabs.
        /// </summary>
        Tabs = 4,

        /// <summary>
        /// Multi-column section-based form.
        /// </summary>
        MultiColumn = 5
    }

}
