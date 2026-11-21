$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var terminalCapacityService = window.cMIBills.merchantConfiguration.terminalCapacities.terminalCapacities;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalCapacities/CreateModal",
        scriptUrl: abp.appPath + "Pages/TerminalCapacities/createModal.js",
        modalClass: "terminalCapacityCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalCapacities/EditModal",
        scriptUrl: abp.appPath + "Pages/TerminalCapacities/editModal.js",
        modalClass: "terminalCapacityEdit"
    });
    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalCapacities/DetailModal",
        scriptUrl: abp.appPath + "Pages/TerminalCapacities/DetailModal.js",
        modalClass: "TerminalCapacityDetail"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			description: $("#DescriptionFilter").val(),
			capacityType: $("#CapacityTypeFilter").val(),
			maxValueMin: $("#MaxValueFilterMin").val(),
			maxValueMax: $("#MaxValueFilterMax").val(),
			unit: $("#UnitFilter").val(),
			measurementMethod: $("#MeasurementMethodFilter").val(),
			benchmarkValueMin: $("#BenchmarkValueFilterMin").val(),
			benchmarkValueMax: $("#BenchmarkValueFilterMax").val(),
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
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalCapacities.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalCapacities.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalCapacityService.delete(data.record.id)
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
            {
                data: "isActive",

                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "capacityType" },
			{ data: "maxValue" },
			{ data: "unit" },
			{ data: "measurementMethod" },
			{ data: "benchmarkValue" }
                  
    ];
    
    
    
    

    var dataTable = $("#TerminalCapacitiesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(terminalCapacityService.getList, getFilter),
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

    $("#NewTerminalCapacityButton").click(function (e) {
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
