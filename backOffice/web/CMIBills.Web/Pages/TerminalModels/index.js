$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var terminalModelService = window.cMIBills.merchantConfiguration.terminalModels.terminalModels;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalModels/CreateModal",
        scriptUrl: abp.appPath + "Pages/TerminalModels/createModal.js",
        modalClass: "terminalModelCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalModels/EditModal",
        scriptUrl: abp.appPath + "Pages/TerminalModels/editModal.js",
        modalClass: "terminalModelEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            terminalBrandId: $("#TerminalBrandIdFilter").val(),
			modelName: $("#ModelNameFilter").val(),
			modelNumber: $("#ModelNumberFilter").val(),
			releaseDateMin: $("#ReleaseDateFilterMin").val(),
			releaseDateMax: $("#ReleaseDateFilterMax").val(),
			endOfLifeDateMin: $("#EndOfLifeDateFilterMin").val(),
			endOfLifeDateMax: $("#EndOfLifeDateFilterMax").val(),
			dimensions: $("#DimensionsFilter").val(),
			weightMin: $("#WeightFilterMin").val(),
			weightMax: $("#WeightFilterMax").val(),
			displaySize: $("#DisplaySizeFilter").val(),
			displayType: $("#DisplayTypeFilter").val(),
			keypadType: $("#KeypadTypeFilter").val(),
			connectivityOptions: $("#ConnectivityOptionsFilter").val(),
			powerConsumptionMin: $("#PowerConsumptionFilterMin").val(),
			powerConsumptionMax: $("#PowerConsumptionFilterMax").val(),
			operatingTemperature: $("#OperatingTemperatureFilter").val(),
			storageTemperature: $("#StorageTemperatureFilter").val(),
			humidity: $("#HumidityFilter").val(),
			certifications: $("#CertificationsFilter").val(),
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
                                text: l("Edit"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalModels.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalModels.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalModelService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();;
                                        });
                                }
                            },
                            {
                                text: l("Détail"),
                                visible: true,
                                action: function (data) {
                                    var detailModal = new abp.ModalManager({
                                        viewUrl: abp.appPath + "TerminalModels/DetailModal",
                                        scriptUrl: abp.appPath + "Pages/TerminalModels/detailModal.js",
                                        modalClass: "TerminalModelsDetail"
                                    });
                                    detailModal.open({ id: data.record.id });
                                }
                            }
                        ]
                },
                width: "1rem"
            },
			{ data: "modelName" },
            { data: "modelNumber" },
            {
                title: l("TerminalBrand"),
                data: "terminalBrandId",
                render: function (data) {
                    return window.terminalBrandDictionary[data] ?? data;
                }
            },
            {
                data: "releaseDate",
                
                render: function (releaseDate) {
                    if (!releaseDate) {
                        return "";
                    }
                    
					var date = Date.parse(releaseDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "endOfLifeDate",
                
                render: function (endOfLifeDate) {
                    if (!endOfLifeDate) {
                        return "";
                    }
                    
					var date = Date.parse(endOfLifeDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isActive",

                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "dimensions" },
			{ data: "weight" },
			{ data: "displaySize" },
			{ data: "displayType" },
			{ data: "keypadType" },
			{ data: "connectivityOptions" },
			{ data: "powerConsumption" },
			{ data: "operatingTemperature" },
			{ data: "storageTemperature" },
			{ data: "humidity" },
			{ data: "certifications" }
                  
    ];
    
    
    
    

    var dataTable = $("#TerminalModelsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(terminalModelService.getList, getFilter),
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

    $("#NewTerminalModelButton").click(function (e) {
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
