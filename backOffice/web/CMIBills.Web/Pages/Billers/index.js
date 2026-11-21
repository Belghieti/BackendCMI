$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var billerService = window.cMIBills.merchantConfiguration.billers.billers;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Billers/CreateModal",
        scriptUrl: abp.appPath + "Pages/Billers/createModal.js",
        modalClass: "billerCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Billers/EditModal",
        scriptUrl: abp.appPath + "Pages/Billers/editModal.js",
        modalClass: "billerEdit"
    });

    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Billers/DetailModal",
        scriptUrl: abp.appPath + "Pages/Billers/DetailModal.js",
        modalClass: "billerDetail"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            actorId: $("#ActorIdFilter").val(),
			businessType: $("#BusinessTypeFilter").val(),
			vatNumber: $("#VatNumberFilter").val(),
			bankAccountNumber: $("#BankAccountNumberFilter").val(),
			bankName: $("#BankNameFilter").val(),
			iban: $("#IbanFilter").val(),
			swift: $("#SwiftFilter").val(),
			creditLimitMin: $("#CreditLimitFilterMin").val(),
			creditLimitMax: $("#CreditLimitFilterMax").val(),
			paymentTermsMin: $("#PaymentTermsFilterMin").val(),
			paymentTermsMax: $("#PaymentTermsFilterMax").val(),
			contractStartDateMin: $("#ContractStartDateFilterMin").val(),
			contractStartDateMax: $("#ContractStartDateFilterMax").val(),
			contractEndDateMin: $("#ContractEndDateFilterMin").val(),
			contractEndDateMax: $("#ContractEndDateFilterMax").val(),
			commissionRateMin: $("#CommissionRateFilterMin").val(),
			commissionRateMax: $("#CommissionRateFilterMax").val(),
			riskLevel: $("#RiskLevelFilter").val(),
			kycStatus: $("#KycStatusFilter").val(),
			fatouratiId: $("#FatouratiIdFilter").val(),
			parentActorId: $("#ParentActorIdFilter").val()
        };
    };
    
    //<suite-custom-code-block-1>
    //</suite-custom-code-block-1>
    
    var dataTableColumns = [
            {
                rowAction: {
                    items:
                        [
                            {
                                text: l("Detail"),
                                visible: true,
                                action: function (data) {
                                    detailModal.open({
                                        id: data.record.id
                                    });
                                }
                            },
                            {
                                text: l("Edit"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Billers.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Billers.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    billerService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();;
                                        });
                                }
                            }
                        ]
                },
                width: "1rem"
            }, {
                title: l("Actor"),
                data: "actorId",
                render: function (data) {
                    return window.actorDictionary[data] ?? data;
                }
            },
			{ data: "businessType" },
			{ data: "vatNumber" },
			{ data: "bankAccountNumber" },
			{ data: "bankName" },
			{ data: "iban" },
			{ data: "swift" },
			{ data: "creditLimit" },
			{ data: "paymentTerms" },
            {
                data: "contractStartDate",
                
                render: function (contractStartDate) {
                    if (!contractStartDate) {
                        return "";
                    }
                    
					var date = Date.parse(contractStartDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "contractEndDate",
                
                render: function (contractEndDate) {
                    if (!contractEndDate) {
                        return "";
                    }
                    
					var date = Date.parse(contractEndDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
			{ data: "commissionRate" },
			{ data: "riskLevel" },
			{ data: "kycStatus" },
			{ data: "fatouratiId" },
			{ data: "parentActorId" }        
    ];
    
    
    
    

    var dataTable = $("#BillersTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(billerService.getList, getFilter),
        columnDefs: dataTableColumns
    }));
    
    
    
    //<suite-custom-code-block-2>
    //</suite-custom-code-block-2>

    createModal.onResult(function () {
        dataTable.ajax.reloadEx();;
        
        
    });

    editModal.onResult(function () {
        dataTable.ajax.reloadEx();;
        
                
    });

    $("#NewBillerButton").click(function (e) {
        e.preventDefault();
        createModal.open();
    });

	$("#SearchForm").submit(function (e) {
        e.preventDefault();
        dataTable.ajax.reloadEx();;
        
        
    });

    $('#AdvancedFilterSectionToggler').on('click', function (e) {
        $('#AdvancedFilterSection').toggle();
        var iconCss = $("#AdvancedFilterSection").is(":visible") ? "fa ms-1 fa-angle-up" : "fa ms-1 fa-angle-down";
        $(this).find("i").attr("class", iconCss);
    });

    $('#AdvancedFilterSection').on('keypress', function (e) {
        if (e.which === 13) {
            dataTable.ajax.reloadEx();
            
            
        }
    });

    $('#AdvancedFilterSection select').change(function() {
        dataTable.ajax.reloadEx();
        
        
    });
    
    //<suite-custom-code-block-3>
    //</suite-custom-code-block-3>
    
    
    
    
    
    
    
    
});
