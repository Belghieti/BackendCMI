using System;
using CMIBills.Creances.Shared;
using Volo.Abp.AutoMapper;
using CMIBills.Creances.Bills;
using AutoMapper;

namespace CMIBills.Creances.ObjectMapping;

public class CreancesApplicationAutoMapperProfile : Profile
{
    public CreancesApplicationAutoMapperProfile()
    {
        /* You can configure your AutoMapper mapping configuration here.
        * Alternatively, you can split your mapping configurations
        * into multiple profile classes for a better organization. */

        CreateMap<Bill, BillDto>();
    }
}