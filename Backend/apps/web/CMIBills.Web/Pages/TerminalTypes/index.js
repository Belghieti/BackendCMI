$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var terminalTypeService = window.cMIBills.merchantConfiguration.terminalTypes.terminalTypes;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalTypes/CreateModal",
        scriptUrl: abp.appPath + "Pages/TerminalTypes/createModal.js",
        modalClass: "terminalTypeCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalTypes/EditModal",
        scriptUrl: abp.appPath + "Pages/TerminalTypes/editModal.js",
        modalClass: "terminalTypeEdit"
    });
    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalTypes/DetailModal",
        scriptUrl: abp.appPath + "Pages/TerminalTypes/detailModal.js",
        modalClass: "TerminalTypeDetail"
    });


	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			description: $("#DescriptionFilter").val(),
			category: $("#CategoryFilter").val(),
			supportedOperations: $("#SupportedOperationsFilter").val(),
			securityFeatures: $("#SecurityFeaturesFilter").val(),
			connectivityRequirements: $("#ConnectivityRequirementsFilter").val(),
			powerRequirements: $("#PowerRequirementsFilter").val(),
			environmentalRequirements: $("#EnvironmentalRequirementsFilter").val(),
			complianceStandards: $("#ComplianceStandardsFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalTypes.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalTypes.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalTypeService.delete(data.record.id)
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
			{ data: "description" },
			{ data: "category" },
			{ data: "supportedOperations" },
			{ data: "securityFeatures" },
			{ data: "connectivityRequirements" },
			{ data: "powerRequirements" },
			{ data: "environmentalRequirements" },
			{ data: "complianceStandards" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#TerminalTypesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(terminalTypeService.getList, getFilter),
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

    $("#NewTerminalTypeButton").click(function (e) {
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
