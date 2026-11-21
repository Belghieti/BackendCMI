using System;
using System.Linq.Expressions;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using Volo.Abp.Specifications;

namespace CMIBills.ThemeManagement.Specifications;

public class ActiveThemesSpecification : Specification<CreditorTheme>
{
    public override Expression<Func<CreditorTheme, bool>> ToExpression()
    {
        return theme => theme.IsActive && !theme.IsDeleted;
    }
}
