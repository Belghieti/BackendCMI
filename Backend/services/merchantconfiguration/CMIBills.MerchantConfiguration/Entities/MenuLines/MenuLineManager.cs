using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class MenuLineManagerBase : DomainService
    {
        protected IMenuLineRepository _menuLineRepository;

        public MenuLineManagerBase(IMenuLineRepository menuLineRepository)
        {
            _menuLineRepository = menuLineRepository;
        }

        public virtual async Task<MenuLine> CreateAsync(
        string name, string code, string displayName, int order, bool isActive, bool isGroup, string? icon = null, string? route = null, string? permissionName = null, int? parentId = null, string? paymentModeCode = null)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.NotNullOrWhiteSpace(displayName, nameof(displayName));
            ValidatePaymentModeCode(paymentModeCode);

            var menuLine = new MenuLine(

             name, code, displayName, order, isActive, isGroup, icon, route, permissionName, parentId, NormalizePaymentModeCode(paymentModeCode)
             );

            return await _menuLineRepository.InsertAsync(menuLine);
        }

        public virtual async Task<MenuLine> UpdateAsync(
            int id,
            string name, string code, string displayName, int order, bool isActive, bool isGroup, string? icon = null, string? route = null, string? permissionName = null, int? parentId = null, [CanBeNull] string? concurrencyStamp = null, string? paymentModeCode = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.NotNullOrWhiteSpace(displayName, nameof(displayName));
            ValidatePaymentModeCode(paymentModeCode);

            var menuLine = await _menuLineRepository.GetAsync(id);

            menuLine.Name = name;
            menuLine.Code = code;
            menuLine.DisplayName = displayName;
            menuLine.Order = order;
            menuLine.IsActive = isActive;
            menuLine.IsGroup = isGroup;
            menuLine.Icon = icon;
            menuLine.Route = route;
            menuLine.PermissionName = permissionName;
            menuLine.ParentId = parentId;
            menuLine.PaymentModeCode = NormalizePaymentModeCode(paymentModeCode);

            menuLine.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _menuLineRepository.UpdateAsync(menuLine);
        }

        private static string? NormalizePaymentModeCode(string? paymentModeCode)
        {
            return string.IsNullOrWhiteSpace(paymentModeCode) ? null : paymentModeCode.Trim();
        }

        private static void ValidatePaymentModeCode(string? paymentModeCode)
        {
            if (!MenuLinePaymentModeCodes.IsValid(NormalizePaymentModeCode(paymentModeCode)))
            {
                throw new BusinessException(MerchantConfigurationDomainErrorCodes.InvalidMenuLinePaymentModeCode)
                    .WithData("PaymentModeCode", paymentModeCode)
                    .WithData("AllowedCodes", string.Join(", ", MenuLinePaymentModeCodes.All));
            }
        }

    }
}