using System;
using System.Linq.Expressions;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using Volo.Abp.Specifications;

namespace CMIBills.ThemeManagement.Specifications;

public class ThemesByCreditorSpecification : Specification<CreditorTheme>
{
    private readonly string _creditorName;

    public ThemesByCreditorSpecification(string creditorName)
    {
        _creditorName = creditorName ?? throw new ArgumentNullException(nameof(creditorName));
    }

    public override Expression<Func<CreditorTheme, bool>> ToExpression()
    {
        return theme =>
            theme.CreditorName.Contains(_creditorName, StringComparison.OrdinalIgnoreCase) ||
            theme.CreditorShortName.Contains(_creditorName, StringComparison.OrdinalIgnoreCase) ||
            theme.CreditorId.Contains(_creditorName, StringComparison.OrdinalIgnoreCase);
    }
}
