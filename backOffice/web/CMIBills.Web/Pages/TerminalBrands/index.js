$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var terminalBrandService = window.cMIBills.merchantConfiguration.terminalBrands.terminalBrands;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalBrands/CreateModal",
        scriptUrl: abp.appPath + "Pages/TerminalBrands/createModal.js",
        modalClass: "terminalBrandCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalBrands/EditModal",
        scriptUrl: abp.appPath + "Pages/TerminalBrands/editModal.js",
        modalClass: "terminalBrandEdit"
    });
    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalBrands/DetailModal",
        scriptUrl: abp.appPath + "Pages/TerminalBrands/detailModal.js",
        modalClass: "TerminalBrandDetail"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			manufacturer: $("#ManufacturerFilter").val(),
			country: $("#CountryFilter").val(),
			website: $("#WebsiteFilter").val(),
			supportEmail: $("#SupportEmailFilter").val(),
			supportPhone: $("#SupportPhoneFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			certificationLevel: $("#CertificationLevelFilter").val(),
			warrantyPeriodMin: $("#WarrantyPeriodFilterMin").val(),
			warrantyPeriodMax: $("#WarrantyPeriodFilterMax").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalBrands.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalBrands.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalBrandService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();;
                                        });
                                }
                            }
                        ]
                },
                width: "1rem"
            },
			{ data: "name" },
			{ data: "manufacturer" },
			{ data: "country" },
			{ data: "website" },
			{ data: "supportEmail" },
			{ data: "supportPhone" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "certificationLevel" },
			{ data: "warrantyPeriod" }        
    ];
    
    
    
    

    var dataTable = $("#TerminalBrandsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(terminalBrandService.getList, getFilter),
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

    $("#NewTerminalBrandButton").click(function (e) {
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
