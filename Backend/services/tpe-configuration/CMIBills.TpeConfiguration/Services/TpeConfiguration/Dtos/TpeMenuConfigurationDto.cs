using System.Collections.Generic;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour un menu individuel
    /// </summary>
    public class MenuDto
    {
        /// <summary>
        /// Indique si le menu doit être affiché
        /// </summary>
        public bool Show { get; set; }

        /// <summary>
        /// Label du menu à afficher
        /// </summary>
        public string Label { get; set; }
    }
}
