$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var pointsOfServiceService = window.cMIBills.merchantConfiguration.pointsOfServices.pointsOfServices;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PointsOfServices/CreateModal",
        scriptUrl: abp.appPath + "Pages/PointsOfServices/createModal.js?v=" + new Date().getTime(),
        modalClass: "pointsOfServiceCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PointsOfServices/EditModal",
        scriptUrl: abp.appPath + "Pages/PointsOfServices/editModal.js",
        modalClass: "pointsOfServiceEdit"
    });

    var importModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PointsOfServices/ImportModal",
        scriptUrl: abp.appPath + "Pages/PointsOfServices/importModal.js",
        modalClass: "pointsOfServiceImport"
    });

    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PointsOfServices/DetailModal",
        scriptUrl: abp.appPath + "Pages/PointsOfServices/DetailModal.js",
        modalClass: "pointsOfServiceEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
			pdvTypeId: $("#PdvTypeIdFilter").val(),
			operatingHours: $("#OperatingHoursFilter").val(),
			timezone: $("#TimezoneFilter").val(),
			maxDailyLimitMin: $("#MaxDailyLimitFilterMin").val(),
			maxDailyLimitMax: $("#MaxDailyLimitFilterMax").val(),
			maxMonthlyLimitMin: $("#MaxMonthlyLimitFilterMin").val(),
			maxMonthlyLimitMax: $("#MaxMonthlyLimitFilterMax").val(),
			currentDailyVolumeMin: $("#CurrentDailyVolumeFilterMin").val(),
			currentDailyVolumeMax: $("#CurrentDailyVolumeFilterMax").val(),
			currentMonthlyVolumeMin: $("#CurrentMonthlyVolumeFilterMin").val(),
			currentMonthlyVolumeMax: $("#CurrentMonthlyVolumeFilterMax").val(),
			latitudeMin: $("#LatitudeFilterMin").val(),
			latitudeMax: $("#LatitudeFilterMax").val(),
			longitudeMin: $("#LongitudeFilterMin").val(),
			longitudeMax: $("#LongitudeFilterMax").val(),
			geofenceRadiusMin: $("#GeofenceRadiusFilterMin").val(),
			geofenceRadiusMax: $("#GeofenceRadiusFilterMax").val(),
			maintenanceSchedule: $("#MaintenanceScheduleFilter").val(),
			lastMaintenanceDateMin: $("#LastMaintenanceDateFilterMin").val(),
			lastMaintenanceDateMax: $("#LastMaintenanceDateFilterMax").val(),
			nextMaintenanceDateMin: $("#NextMaintenanceDateFilterMin").val(),
			nextMaintenanceDateMax: $("#NextMaintenanceDateFilterMax").val(),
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
                                visible: abp.auth.isGranted('MerchantConfiguration.PointsOfServices.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.PointsOfServices.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    pointsOfServiceService.delete(data.record.id)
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
                title: l("PdvType"),
                data: "pdvTypeId",
                render: function (data) {
                    return window.pdvTypeDictionary[data] ?? data;
                }
            }, {
                title: l("ParentActorId"),
                data: "parentActorId",
                render: function (data) {
                    return window.pdvTypeDictionary[data] ?? data;
                }
            },
			{ data: "operatingHours" },
			{ data: "timezone" },
			{ data: "maxDailyLimit" },
			{ data: "maxMonthlyLimit" },
			{ data: "currentDailyVolume" },
			{ data: "currentMonthlyVolume" },
			{ data: "latitude" },
			{ data: "longitude" },
			{ data: "geofenceRadius" },
			{ data: "maintenanceSchedule" },
            {
                data: "lastMaintenanceDate",
                
                render: function (lastMaintenanceDate) {
                    if (!lastMaintenanceDate) {
                        return "";
                    }
                    
					var date = Date.parse(lastMaintenanceDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "nextMaintenanceDate",
                
                render: function (nextMaintenanceDate) {
                    if (!nextMaintenanceDate) {
                        return "";
                    }
                    
					var date = Date.parse(nextMaintenanceDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },      
    ];
    
    
    
    

    var dataTable = $("#PointsOfServicesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(pointsOfServiceService.getList, getFilter),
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

    // Listen for import completion event
    abp.event.on('pointsOfService.imported', function () {
        dataTable.ajax.reloadEx();
    });

    $("#NewPointsOfServiceButton").click(function (e) {
        e.preventDefault();
        createModal.open();
    });

    // Import button handler
    $("#ImportPointsOfServiceButton").click(function (e) {
        e.preventDefault();
        importModal.open();
    });

    // Export button handler
    $("#ExportPointsOfServiceButton").click(function (e) {
        e.preventDefault();
        exportToExcel();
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
    
    
    
    
    
    
    // Export to Excel function
    function exportToExcel() {
        abp.ui.setBusy();
        
        $.ajax({
            url: abp.appPath + "PointsOfServices?handler=Export",
            type: 'GET',
            xhrFields: {
                responseType: 'blob'
            },
            success: function(data) {
                var blob = new Blob([data], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' });
                var url = window.URL.createObjectURL(blob);
                var a = document.createElement('a');
                a.href = url;
                a.download = 'PointsOfServices_' + new Date().toISOString().slice(0, 10) + '.xlsx';
                document.body.appendChild(a);
                a.click();
                document.body.removeChild(a);
                window.URL.revokeObjectURL(url);
                abp.notify.success("Export réussi");
            },
            error: function(xhr, status, error) {
                abp.notify.error("Erreur lors de l'export: " + error);
            },
            complete: function() {
                abp.ui.clearBusy();
            }
        });
    }
});
