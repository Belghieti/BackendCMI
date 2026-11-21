$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var terminalOperatingSystemService = window.cMIBills.merchantConfiguration.terminalOperatingSystems.terminalOperatingSystems;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalOperatingSystems/CreateModal",
        scriptUrl: abp.appPath + "Pages/TerminalOperatingSystems/createModal.js",
        modalClass: "terminalOperatingSystemCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalOperatingSystems/EditModal",
        scriptUrl: abp.appPath + "Pages/TerminalOperatingSystems/editModal.js",
        modalClass: "terminalOperatingSystemEdit"
    });

    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "TerminalOperatingSystems/DetailModal",
        scriptUrl: abp.appPath + "Pages/TerminalOperatingSystems/detailModal.js",
        modalClass: "TerminalOpSysDetails"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			version: $("#VersionFilter").val(),
			vendor: $("#VendorFilter").val(),
			releaseDateMin: $("#ReleaseDateFilterMin").val(),
			releaseDateMax: $("#ReleaseDateFilterMax").val(),
			supportEndDateMin: $("#SupportEndDateFilterMin").val(),
			supportEndDateMax: $("#SupportEndDateFilterMax").val(),
			architecture: $("#ArchitectureFilter").val(),
			minimumRamMin: $("#MinimumRamFilterMin").val(),
			minimumRamMax: $("#MinimumRamFilterMax").val(),
			minimumStorageMin: $("#MinimumStorageFilterMin").val(),
			minimumStorageMax: $("#MinimumStorageFilterMax").val(),
			securityLevel: $("#SecurityLevelFilter").val(),
			updateFrequency: $("#UpdateFrequencyFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			licenseType: $("#LicenseTypeFilter").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalOperatingSystems.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.TerminalOperatingSystems.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalOperatingSystemService.delete(data.record.id)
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
			{ data: "version" },
			{ data: "vendor" },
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
                data: "supportEndDate",
                
                render: function (supportEndDate) {
                    if (!supportEndDate) {
                        return "";
                    }
                    
					var date = Date.parse(supportEndDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
			{ data: "architecture" },
			{ data: "minimumRam" },
			{ data: "minimumStorage" },
			{ data: "securityLevel" },
			{ data: "updateFrequency" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "licenseType" }        
    ];
    
    
    
    

    var dataTable = $("#TerminalOperatingSystemsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(terminalOperatingSystemService.getList, getFilter),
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

    $("#NewTerminalOperatingSystemButton").click(function (e) {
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
