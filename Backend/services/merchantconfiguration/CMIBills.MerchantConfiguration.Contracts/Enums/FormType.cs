using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Enums
{
    public enum FormType
    {
        /// <summary>
        /// Used as a reusable template to create instances.
        /// </summary>
        Template = 0,

        /// <summary>
        /// Represents a runtime form filled for a specific bill, user, or process.
        /// </summary>
        Instance = 1,

        /// <summary>
        /// Used as a sub-section or nested form inside another form.
        /// </summary>
        SubForm = 2,

        /// <summary>
        /// Multi-step form where user navigates step-by-step.
        /// </summary>
        Wizard = 3,

        /// <summary>
        /// A data-collection or feedback form (like surveys).
        /// </summary>
        Survey = 4,

        /// <summary>
        /// Dynamically generated form at runtime based on metadata.
        /// </summary>
        Dynamic = 5
    }

}
