using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Refunds
{
    /// <summary>
    /// Additional key/value data carried by the CMI notification element.
    /// Shared by the refund notify and the reconciliation flows through
    /// <see cref="CMIBills.Payment.Services.Dtos.Notifications.NotificationElementDto"/>.
    /// </summary>
    /// <remarks>
    /// Kept in this namespace on purpose: it already existed here and is referenced as such.
    /// Not to be confused with
    /// <see cref="CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator.ExtraDataDto"/>,
    /// which is a different type with a different wire shape (Key/Value).
    /// </remarks>
    public class ExtraDataDto
    {
        public string NomChamp { get; set; }
        public string ValeurChamp { get; set; }
    }
}
