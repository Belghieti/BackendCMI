$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var operatorService = window.cMIBills.merchantConfiguration.operators.operators;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Operators/CreateModal",
        scriptUrl: abp.appPath + "Pages/Operators/createModal.js",
        modalClass: "operatorCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Operators/EditModal",
        scriptUrl: abp.appPath + "Pages/Operators/editModal.js",
        modalClass: "operatorEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            actorId: $("#ActorIdFilter").val(),
			contactEmail: $("#ContactEmailFilter").val(),
			contactPhone: $("#ContactPhoneFilter").val(),
			operatorTypeId: $("#OperatorTypeIdFilter").val(),
			governmentLicense: $("#GovernmentLicenseFilter").val(),
			regulatoryBody: $("#RegulatoryBodyFilter").val(),
			operatingLicense: $("#OperatingLicenseFilter").val(),
			licenseExpiryDateMin: $("#LicenseExpiryDateFilterMin").val(),
			licenseExpiryDateMax: $("#LicenseExpiryDateFilterMax").val(),
			companySize: $("#CompanySizeFilter").val(),
			industry: $("#IndustryFilter").val(),
			website: $("#WebsiteFilter").val(),
			employeeCountMin: $("#EmployeeCountFilterMin").val(),
			employeeCountMax: $("#EmployeeCountFilterMax").val(),
			parentCompanyId: $("#ParentCompanyIdFilter").val()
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
                                text: l("Edit"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Operators.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Operators.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    operatorService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();;
                                        });
                                }
                            },
                            {
                                text: l("Detail"),
                                visible: true, // ou selon une permission sp�cifique
                                action: function (data) {
                                    var detailModal = new abp.ModalManager({
                                        viewUrl: abp.appPath + "Operators/DetailModal",
                                        scriptUrl: abp.appPath + "Pages/Operators/detailModal.js",
                                        modalClass: "operatorDetail"
                                    });
                                    detailModal.open({ id: data.record.id });
                                }
                            }
                        ]
                },
                width: "1rem"
            }, {
                title: l("OperatorType"),
                data: "operatorTypeId",
                render: function (data) {
                    return window.operatorTypeDictionary[data] ?? data;
                }
            },
            {
                title: l("ParentCompanyId"),
                data: "parentCompanyId",
                render: function (data) {
                    return window.actorDictionary[data] ?? data;
                }
            },
            { data: "contactEmail" },
            { data: "contactPhone" },            
			{ data: "governmentLicense" },
			{ data: "regulatoryBody" },
			{ data: "operatingLicense" },
            {
                data: "licenseExpiryDate",
                
                render: function (licenseExpiryDate) {
                    if (!licenseExpiryDate) {
                        return "";
                    }
                    
					var date = Date.parse(licenseExpiryDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
			{ data: "companySize" },
			{ data: "industry" },
			{ data: "website" },
			{ data: "employeeCount" }
			       
    ];
    
    
    
    

    var dataTable = $("#OperatorsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(operatorService.getListWithActor, getFilter),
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

    $("#NewOperatorButton").click(function (e) {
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
