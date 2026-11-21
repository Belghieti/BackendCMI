using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;

namespace CMIBills.MerchantConfiguration.Billers
{
    public class EfCoreBillerRepository : EfCoreBillerRepositoryBase, IBillerRepository
    {
        private readonly IActorRepository _actorRepository;
        private readonly IActorRelationRepository _actorRelationRepository;
        private readonly IActorRelationTypeRepository _actorRelationTypeRepository;
        private readonly IPointsOfServiceRepository _pointsOfServiceRepository;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public EfCoreBillerRepository(
            IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider,
            IActorRepository actorRepository,
            IActorRelationRepository actorRelationRepository,
            IActorRelationTypeRepository actorRelationTypeRepository,
            IPointsOfServiceRepository pointsOfServiceRepository,
            IUnitOfWorkManager unitOfWorkManager)
            : base(dbContextProvider)
        {
            _actorRelationRepository = actorRelationRepository;
            _actorRepository = actorRepository;
            _actorRelationTypeRepository = actorRelationTypeRepository;
            _pointsOfServiceRepository = pointsOfServiceRepository;
            _unitOfWorkManager = unitOfWorkManager;
        }



        public async Task<IEnumerable<Guid>> GetBillersByOperatorAsync(
            Guid operatorActorId,
            Func<ActorRelation, bool> relationFilter,
            CancellationToken cancellationToken = default)
        {
            var actorRelations = await _actorRelationRepository.GetQueryableAsync();
            var relationTypes = await _actorRelationTypeRepository.GetQueryableAsync();
            var billers = await GetQueryableAsync(); // from EfCoreBillerRepositoryBase

            // OPTIMIZED for Oracle compatibility: Avoid ternary operator in JOIN
            // Step 1: Get relation IDs with operator on either side (Oracle-compatible)
            var relationQuery =
                from relation in actorRelations
                join relationType in relationTypes
                    on relation.RelationTypeId equals relationType.Id
                where (relation.FromActorId == operatorActorId || relation.ToActorId == operatorActorId)
                      && (relationType.Code == ActorRelationTypeCodes.OPERATOR_BILLER)
                select relation;

            // Apply relation filter if provided (client-side for complex predicates)
            List<ActorRelation> filteredRelations;
            if (relationFilter != null)
            {
                filteredRelations = (await relationQuery.ToListAsync(cancellationToken))
                    .Where(relationFilter)
                    .ToList();
            }
            else
            {
                filteredRelations = await relationQuery.ToListAsync(cancellationToken);
            }

            // Step 2: Extract biller ActorIds (O(n) client-side operation)
            var billerActorIds = filteredRelations
                .Select(r => r.FromActorId == operatorActorId ? r.ToActorId : r.FromActorId)
                .Distinct()
                .ToList();

            if (!billerActorIds.Any())
            {
                return new List<Guid>();
            }

            // Step 3: Get biller IDs from ActorIds (Oracle-compatible)
            return await billers
                .Where(b => billerActorIds.Contains(b.ActorId))
                .Select(b => b.Id)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        public virtual async Task<List<Guid>> GetOperatorActorIdsByBillerAsync(
            Guid billerActorId,
            CancellationToken cancellationToken = default)
        {
            var actorRelations = await _actorRelationRepository.GetQueryableAsync();
            var relationTypes = await _actorRelationTypeRepository.GetQueryableAsync();

            // Inverse of GetBillersByOperatorAsync: OPERATOR_BILLER relations where this biller sits on either
            // side (Oracle-compatible: operator can be From or To); the OTHER side is the owning Operator actor.
            var relationQuery =
                from relation in actorRelations
                join relationType in relationTypes
                    on relation.RelationTypeId equals relationType.Id
                where (relation.FromActorId == billerActorId || relation.ToActorId == billerActorId)
                      && (relationType.Code == ActorRelationTypeCodes.OPERATOR_BILLER)
                select relation;

            var relations = await relationQuery.ToListAsync(cancellationToken);

            return relations
                .Select(r => r.FromActorId == billerActorId ? r.ToActorId : r.FromActorId)
                .Distinct()
                .ToList();
        }





        public virtual async Task<List<Biller>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null, // New parameter for multiple ActorIds
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId, actorIds);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillerConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<List<BillerWithActorDto>> GetListWithActorAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            // Get queryables
            var billersQuery = await GetQueryableAsync();
            var actorsQuery = await _actorRepository.GetQueryableAsync();

            // Apply filters to billers
            var filteredBillers = ApplyFilter(
                billersQuery,
                filterText,
                actorId,
                businessType,
                vatNumber,
                bankAccountNumber,
                bankName,
                iban,
                swift,
                creditLimitMin,
                creditLimitMax,
                paymentTermsMin,
                paymentTermsMax,
                contractStartDateMin,
                contractStartDateMax,
                contractEndDateMin,
                contractEndDateMax,
                commissionRateMin,
                commissionRateMax,
                riskLevel,
                kycStatus,
                fatouratiId,
                parentActorId,
                actorIds
            );

            // Manual JOIN between Biller and Actor
            var query = from biller in filteredBillers
                        join actor in actorsQuery on biller.ActorId equals actor.Id
                        select new BillerWithActorDto
                        {
                            // Biller properties
                            Id = biller.Id,
                            ActorId = biller.ActorId,
                            BusinessType = biller.BusinessType,
                            VatNumber = biller.VatNumber,
                            BankAccountNumber = biller.BankAccountNumber,
                            BankName = biller.BankName,
                            Iban = biller.Iban,
                            Swift = biller.Swift,
                            CreditLimit = biller.CreditLimit,
                            PaymentTerms = biller.PaymentTerms,
                            ContractStartDate = biller.ContractStartDate,
                            ContractEndDate = biller.ContractEndDate,
                            CommissionRate = biller.CommissionRate,
                            RiskLevel = biller.RiskLevel,
                            KycStatus = biller.KycStatus,
                            FatouratiId = biller.FatouratiId,
                            BillerType = biller.BillerType,
                            LogoPath = biller.LogoPath,
                            ParentActorId = biller.ParentActorId ?? Guid.Empty,
                            ConcurrencyStamp = biller.ConcurrencyStamp,
                            CreationTime = biller.CreationTime,
                            CreatorId = biller.CreatorId,
                            LastModificationTime = biller.LastModificationTime,
                            LastModifierId = biller.LastModifierId,
                            IsDeleted = biller.IsDeleted,
                            DeleterId = biller.DeleterId,
                            DeletionTime = biller.DeletionTime,
                            // Actor DTO
                            Actor = new ActorDto
                            {
                                Id = actor.Id,
                                Name = actor.Name,
                                Code = actor.Code,
                                Description = actor.Description,
                                IsActive = actor.IsActive,
                                ActorTypeId = actor.ActorTypeId,
                                ConcurrencyStamp = actor.ConcurrencyStamp,
                                CreationTime = actor.CreationTime,
                                CreatorId = actor.CreatorId,
                                LastModificationTime = actor.LastModificationTime,
                                LastModifierId = actor.LastModifierId,
                                IsDeleted = actor.IsDeleted,
                                DeleterId = actor.DeleterId,
                                DeletionTime = actor.DeletionTime
                            }
                        };

            // Apply sorting
            if (!string.IsNullOrWhiteSpace(sorting))
            {
                query = query.OrderBy(sorting);
            }
            else
            {
                // Default sorting by biller properties
                query = query.OrderBy(b => b.Id);
            }

            // Apply pagination and return
            return await query
                .Skip(skipCount)
                .Take(maxResultCount)
                .ToListAsync(cancellationToken);
        }

        // Enhanced ApplyFilter method with ActorIds list support
        protected virtual IQueryable<Biller> ApplyFilter(
            IQueryable<Biller> query,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null) // New parameter for multiple ActorIds
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.BusinessType!.Contains(filterText!) || e.VatNumber!.Contains(filterText!) || e.BankAccountNumber!.Contains(filterText!) || e.BankName!.Contains(filterText!) || e.Iban!.Contains(filterText!) || e.Swift!.Contains(filterText!) || e.RiskLevel!.Contains(filterText!) || e.KycStatus!.Contains(filterText!) || e.FatouratiId!.Contains(filterText!))
                    .WhereIf(actorId.HasValue, e => e.ActorId == actorId)
                    .WhereIf(actorIds != null && actorIds.Any(), e => actorIds!.Contains(e.ActorId)) // New filter for ActorIds list
                    .WhereIf(!string.IsNullOrWhiteSpace(businessType), e => e.BusinessType.Contains(businessType))
                    .WhereIf(!string.IsNullOrWhiteSpace(vatNumber), e => e.VatNumber.Contains(vatNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(bankAccountNumber), e => e.BankAccountNumber.Contains(bankAccountNumber))
                    .WhereIf(!string.IsNullOrWhiteSpace(bankName), e => e.BankName.Contains(bankName))
                    .WhereIf(!string.IsNullOrWhiteSpace(iban), e => e.Iban.Contains(iban))
                    .WhereIf(!string.IsNullOrWhiteSpace(swift), e => e.Swift.Contains(swift))
                    .WhereIf(creditLimitMin.HasValue, e => e.CreditLimit >= creditLimitMin!.Value)
                    .WhereIf(creditLimitMax.HasValue, e => e.CreditLimit <= creditLimitMax!.Value)
                    .WhereIf(paymentTermsMin.HasValue, e => e.PaymentTerms >= paymentTermsMin!.Value)
                    .WhereIf(paymentTermsMax.HasValue, e => e.PaymentTerms <= paymentTermsMax!.Value)
                    .WhereIf(contractStartDateMin.HasValue, e => e.ContractStartDate >= contractStartDateMin!.Value)
                    .WhereIf(contractStartDateMax.HasValue, e => e.ContractStartDate <= contractStartDateMax!.Value)
                    .WhereIf(contractEndDateMin.HasValue, e => e.ContractEndDate >= contractEndDateMin!.Value)
                    .WhereIf(contractEndDateMax.HasValue, e => e.ContractEndDate <= contractEndDateMax!.Value)
                    .WhereIf(commissionRateMin.HasValue, e => e.CommissionRate >= commissionRateMin!.Value)
                    .WhereIf(commissionRateMax.HasValue, e => e.CommissionRate <= commissionRateMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(riskLevel), e => e.RiskLevel.Contains(riskLevel))
                    .WhereIf(!string.IsNullOrWhiteSpace(kycStatus), e => e.KycStatus.Contains(kycStatus))
                    .WhereIf(!string.IsNullOrWhiteSpace(fatouratiId), e => e.FatouratiId.Contains(fatouratiId))
                    .WhereIf(parentActorId.HasValue, e => e.ParentActorId == parentActorId);
        }

        // Enhanced GetCountAsync method with ActorIds list support
        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            List<Guid>? actorIds = null, // New parameter for multiple ActorIds
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId, actorIds);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        // W3 list-scoping overloads. Reuse the generated ApplyFilter for the user-supplied filters, then narrow to
        // the caller's accessible set: (Biller.Id ∈ billerIds) OR (Biller.ActorId ∈ actorScope), pushed down as SQL
        // so paging/sorting stay in the database. billerIds are the caller's operator-derived biller entity ids;
        // actorScope covers direct biller-actor anchors (rare). Empty billerIds simply contributes no matches.
        public virtual async Task<List<Biller>> GetListAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId, null);
            query = query.Where(e => billerIds.Contains(e.Id) || actorScope.Contains(e.ActorId));
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillerConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<long> GetCountAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            string? filterText = null,
            Guid? actorId = null,
            string? businessType = null,
            string? vatNumber = null,
            string? bankAccountNumber = null,
            string? bankName = null,
            string? iban = null,
            string? swift = null,
            decimal? creditLimitMin = null,
            decimal? creditLimitMax = null,
            int? paymentTermsMin = null,
            int? paymentTermsMax = null,
            DateTime? contractStartDateMin = null,
            DateTime? contractStartDateMax = null,
            DateTime? contractEndDateMin = null,
            DateTime? contractEndDateMax = null,
            decimal? commissionRateMin = null,
            decimal? commissionRateMax = null,
            string? riskLevel = null,
            string? kycStatus = null,
            string? fatouratiId = null,
            Guid? parentActorId = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift, creditLimitMin, creditLimitMax, paymentTermsMin, paymentTermsMax, contractStartDateMin, contractStartDateMax, contractEndDateMin, contractEndDateMax, commissionRateMin, commissionRateMax, riskLevel, kycStatus, fatouratiId, parentActorId, null);
            query = query.Where(e => billerIds.Contains(e.Id) || actorScope.Contains(e.ActorId));
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<Guid>> GetAccessibleBillerActorIdsAsync(
            IReadOnlyCollection<Guid> actorScope,
            IReadOnlyCollection<Guid> billerIds,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();
            return await query
                .Where(e => billerIds.Contains(e.Id) || actorScope.Contains(e.ActorId))
                .Select(e => e.ActorId)
                .Distinct()
                .ToListAsync(GetCancellationToken(cancellationToken));
        }

        public virtual async Task<Biller?> GetByActorIdAsync(
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Include(b => b.Actor) // include Actor if needed
                .FirstOrDefaultAsync(b => b.ActorId == actorId, cancellationToken);
        }


        public async Task<List<BillerWithActorDto>> GetBillersByIdsWithActorAsync(
        List<Guid> billerIds,
        CancellationToken cancellationToken = default)
        {
            if (billerIds == null || !billerIds.Any())
            {
                return new List<BillerWithActorDto>();
            }

            var billersQuery = await GetQueryableAsync();
            var actorsQuery = await _actorRepository.GetQueryableAsync();

            // Join Billers with Actors and project to DTO
            var query = from biller in billersQuery
                        join actor in actorsQuery on biller.ActorId equals actor.Id
                        where billerIds.Contains(biller.Id)
                        select new BillerWithActorDto
                        {
                            // Biller properties
                            Id = biller.Id,
                            ActorId = biller.ActorId,
                            BusinessType = biller.BusinessType,
                            VatNumber = biller.VatNumber,
                            BankAccountNumber = biller.BankAccountNumber,
                            BankName = biller.BankName,
                            Iban = biller.Iban,
                            Swift = biller.Swift,
                            CreditLimit = biller.CreditLimit,
                            PaymentTerms = biller.PaymentTerms,
                            ContractStartDate = biller.ContractStartDate,
                            ContractEndDate = biller.ContractEndDate,
                            CommissionRate = biller.CommissionRate,
                            RiskLevel = biller.RiskLevel,
                            KycStatus = biller.KycStatus,
                            FatouratiId = biller.FatouratiId,
                            BillerType = biller.BillerType,
                            LogoPath = biller.LogoPath,
                            ParentActorId = biller.ParentActorId ?? Guid.Empty,
                            ConcurrencyStamp = biller.ConcurrencyStamp,
                            CreationTime = biller.CreationTime,
                            CreatorId = biller.CreatorId,
                            LastModificationTime = biller.LastModificationTime,
                            LastModifierId = biller.LastModifierId,
                            IsDeleted = biller.IsDeleted,
                            DeleterId = biller.DeleterId,
                            DeletionTime = biller.DeletionTime,
                            // Actor DTO
                            Actor = new ActorDto
                            {
                                Id = actor.Id,
                                Name = actor.Name,
                                Code = actor.Code,
                                Description = actor.Description,
                                IsActive = actor.IsActive,
                                ActorTypeId = actor.ActorTypeId,
                                ConcurrencyStamp = actor.ConcurrencyStamp,
                                CreationTime = actor.CreationTime,
                                CreatorId = actor.CreatorId,
                                LastModificationTime = actor.LastModificationTime,
                                LastModifierId = actor.LastModifierId,
                                IsDeleted = actor.IsDeleted,
                                DeleterId = actor.DeleterId,
                                DeletionTime = actor.DeletionTime
                            }
                        };

            return await query.ToListAsync(cancellationToken);
        }

        public async Task<BillerWithActorDto> GetWithActorAsync(
            Guid billerId,
            CancellationToken cancellationToken = default)
        {
            var billersQuery = await GetQueryableAsync();
            var actorsQuery = await _actorRepository.GetQueryableAsync();

            var result = await (from biller in billersQuery
                                join actor in actorsQuery on biller.ActorId equals actor.Id
                                where biller.Id == billerId
                                select new BillerWithActorDto
                                {
                                    // Biller properties
                                    Id = biller.Id,
                                    ActorId = biller.ActorId,
                                    BusinessType = biller.BusinessType,
                                    VatNumber = biller.VatNumber,
                                    BankAccountNumber = biller.BankAccountNumber,
                                    BankName = biller.BankName,
                                    Iban = biller.Iban,
                                    Swift = biller.Swift,
                                    CreditLimit = biller.CreditLimit,
                                    PaymentTerms = biller.PaymentTerms,
                                    ContractStartDate = biller.ContractStartDate,
                                    ContractEndDate = biller.ContractEndDate,
                                    CommissionRate = biller.CommissionRate,
                                    RiskLevel = biller.RiskLevel,
                                    KycStatus = biller.KycStatus,
                                    FatouratiId = biller.FatouratiId,
                                    BillerType = biller.BillerType,
                                    LogoPath = biller.LogoPath,
                                    ParentActorId = biller.ParentActorId ?? Guid.Empty,
                                    ConcurrencyStamp = biller.ConcurrencyStamp,
                                    CreationTime = biller.CreationTime,
                                    CreatorId = biller.CreatorId,
                                    LastModificationTime = biller.LastModificationTime,
                                    LastModifierId = biller.LastModifierId,
                                    IsDeleted = biller.IsDeleted,
                                    DeleterId = biller.DeleterId,
                                    DeletionTime = biller.DeletionTime,
                                    // Actor DTO
                                    Actor = new ActorDto
                                    {
                                        Id = actor.Id,
                                        Name = actor.Name,
                                        Code = actor.Code,
                                        Description = actor.Description,
                                        IsActive = actor.IsActive,
                                        ActorTypeId = actor.ActorTypeId,
                                        ConcurrencyStamp = actor.ConcurrencyStamp,
                                        CreationTime = actor.CreationTime,
                                        CreatorId = actor.CreatorId,
                                        LastModificationTime = actor.LastModificationTime,
                                        LastModifierId = actor.LastModifierId,
                                        IsDeleted = actor.IsDeleted,
                                        DeleterId = actor.DeleterId,
                                        DeletionTime = actor.DeletionTime
                                    }
                                })
                                .FirstOrDefaultAsync(cancellationToken);

            if (result == null)
                throw new EntityNotFoundException(typeof(Biller), billerId);

            return result;
        }


        public async Task<Guid> GetBillerIdByActorCodeAsync(
            string actorCode,
            CancellationToken cancellationToken = default)
        {
            var billersQuery = await GetQueryableAsync();
            var actorsQuery = await _actorRepository.GetQueryableAsync();

            var query =
                from biller in billersQuery
                join actor in actorsQuery on biller.ActorId equals actor.Id
                where actor.Code == actorCode
                select biller.Id;

            return await query.FirstOrDefaultAsync(cancellationToken);
        }

        

        public async Task<Dictionary<string, Guid>> GetBillerIdsByActorCodesAsync(
            List<string> actorCodes,
            CancellationToken cancellationToken = default)
        {
            if (actorCodes == null || actorCodes.Count == 0)
                return new Dictionary<string, Guid>();

            var billersQuery = await GetQueryableAsync();
            var actorsQuery = await _actorRepository.GetQueryableAsync();

            var query =
                from biller in billersQuery
                join actor in actorsQuery on biller.ActorId equals actor.Id
                where actorCodes.Contains(actor.Code)
                select new { actor.Code, biller.Id };

            return await query
                .Distinct()
                .ToDictionaryAsync(x => x.Code, x => x.Id, cancellationToken);
        }





    }
}
