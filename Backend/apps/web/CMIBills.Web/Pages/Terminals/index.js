$(function () {
    var l = abp.localization.getResource("POSAuthentication");
	
	var terminalService = window.cMIBills.pOSAuthentication.terminals.terminals;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Terminals/CreateModal",
        scriptUrl: abp.appPath + "Pages/Terminals/createModal.js?v=2",
        modalClass: "terminalCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Terminals/EditModal",
        scriptUrl: abp.appPath + "Pages/Terminals/editModal.js",
        modalClass: "terminalEdit"
    });

    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Terminals/DetailModal",
        scriptUrl: abp.appPath + "Pages/Terminals/detailModal.js",
        modalClass: "terminalDetails"
    });

    var importModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Terminals/ImportModal",
        scriptUrl: abp.appPath + "Pages/Terminals/importModal.js",
        modalClass: "terminalImport"
    });

    function normalize(v) { return v === undefined || v === null || v === "" ? null : v; }
    var getFilter = function() {
        return {
            filterText: normalize($("#FilterText").val()),
            pdvId: normalize($("#PdvIdFilter").val()),
            terminalBrandId: normalize($("#TerminalBrandIdFilter").val()),
            terminalModelId: normalize($("#TerminalModelIdFilter").val()),
            terminalOsId: normalize($("#TerminalOsIdFilter").val()),
            terminalTypeId: normalize($("#TerminalTypeIdFilter").val()),
            terminalCapacityId: normalize($("#TerminalCapacityIdFilter").val()),
            terminalStatusId: normalize($("#TerminalStatusIdFilter").val()),
            serialNumber: normalize($("#SerialNumberFilter").val()),
            macAddress: normalize($("#MacAddressFilter").val()),
            ipAddress: normalize($("#IpAddressFilter").val()),
            installationDateMin: normalize($("#InstallationDateFilterMin").val()),
            installationDateMax: normalize($("#InstallationDateFilterMax").val()),
            lastActivityMin: normalize($("#LastActivityFilterMin").val()),
            lastActivityMax: normalize($("#LastActivityFilterMax").val()),
            batteryLevelMin: normalize($("#BatteryLevelFilterMin").val()),
            batteryLevelMax: normalize($("#BatteryLevelFilterMax").val()),
            signalStrengthMin: normalize($("#SignalStrengthFilterMin").val()),
            signalStrengthMax: normalize($("#SignalStrengthFilterMax").val()),
            temperatureMin: normalize($("#TemperatureFilterMin").val()),
            temperatureMax: normalize($("#TemperatureFilterMax").val()),
            uptimeMin: normalize($("#UptimeFilterMin").val()),
            uptimeMax: normalize($("#UptimeFilterMax").val()),
            lastRebootTimeMin: normalize($("#LastRebootTimeFilterMin").val()),
            lastRebootTimeMax: normalize($("#LastRebootTimeFilterMax").val()),
            configurationHash: normalize($("#ConfigurationHashFilter").val()),
            imprint: normalize($("#ImprintFilter").val()),
            publicKey: normalize($("#PublicKeyFilter").val()),
            parentActorId: normalize($("#ParentActorIdFilter").val())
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
                                visible: abp.auth.isGranted('POSAuthentication.Terminals.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('POSAuthentication.Terminals.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    terminalService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();
                                        });
                                }
                            }
                        ]
                },
                width: "1rem"
            },
            {
                title: l("Pdv"),
                data: "actorName",
                render: function (data) { return data || ""; }
            },
            {
                title: l("TerminalBrand"),
                data: "terminalBrandId",
                render: function (data) { return  window.terminalBrandDictionary[data] ?? data; }
            },
            {
                title: l("TerminalModel"),
                data: "terminalModelId",
                render: function (data) { return  window.terminalModelDictionary[data] ?? data; }
            },
            {
                title: l("TerminalOs"),
                data: "terminalOsId",
                render: function (data) { return window.terminalOsDictionary[data] ?? data; }
            },
            {
                title: l("TerminalType"),
                data: "terminalTypeId",
                render: function (data) { return window.terminalTypeDictionary[data] ?? data; }
            },
            {
                title: l("TerminalCapacity"),
                data: "terminalCapacityId",
                render: function (data) { return window.terminalCapacityDictionary[data] ?? data; }
            },
            {
                title: l("TerminalStatus"),
                data: "terminalStatusId",
                render: function (data) { return window.terminalStatusDictionary[data] ?? data; }
            },
			{ data: "serialNumber" },
			{ data: "macAddress" },
			{ data: "ipAddress" },
            {
                data: "installationDate",
                
                render: function (installationDate) {
                    if (!installationDate) {
                        return "";
                    }
                    
					var date = Date.parse(installationDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "lastActivity",
                
                render: function (lastActivity) {
                    if (!lastActivity) {
                        return "";
                    }
                    
					var date = Date.parse(lastActivity);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
			{ data: "batteryLevel" },
			{ data: "signalStrength" },
			{ data: "temperature" },
			{ data: "uptime" },
            {
                data: "lastRebootTime",
                
                render: function (lastRebootTime) {
                    if (!lastRebootTime) {
                        return "";
                    }
                    
					var date = Date.parse(lastRebootTime);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
			{ data: "configurationHash" },
			{ data: "imprint" },
			{ data: "publicKey" },
            {
                title: l("ParentActor"),
                data: "parentActorId",
                render: function (data) { return window.actorDictionary[data] ?? data; }
            }        
    ];
    
    
    
    

    // Debug: surface datatable errors in console
    if ($.fn && $.fn.dataTable && $.fn.dataTable.ext) {
        $.fn.dataTable.ext.errMode = function (settings, helpPage, message) {
            console.error('[Terminals DT] DataTables error:', message, settings);
            abp.notify.error('Erreur de chargement de la liste des terminaux');
        };
    }

    var dataTable = $("#TerminalsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [],
        ajax: function (data, callback, settings) {
            var input = getFilter();
            console.log('[Terminals] Ajax request params:', input, data);
            terminalService.getTerminalsWithActors($.extend({}, input, {
                skipCount: data.start,
                maxResultCount: data.length,
                sorting: data.order && data.order.length ?
                    (settings.aoColumns[data.order[0].column].data + ' ' + (data.order[0].dir || 'asc')) : undefined
            })).then(function (result) {
                console.log('[Terminals] WithActors response count:', result.totalCount);
                console.log('[Terminals] WithActors response res:', result);
                var rows = (result.items || []).map(function (x) {
                    var t = x.terminal || {};
                    var a = x.actor || {};
                    return {
                        // terminal fields
                        id: t.id,
                        actorName: a.name,
                        terminalBrandId: t.terminalBrandId,
                        terminalModelId: t.terminalModelId,
                        terminalOsId: t.terminalOsId,
                        terminalTypeId: t.terminalTypeId,
                        terminalCapacityId: t.terminalCapacityId,
                        terminalStatusId: t.terminalStatusId,
                        serialNumber: t.serialNumber,
                        macAddress: t.macAddress,
                        ipAddress: t.ipAddress,
                        installationDate: t.installationDate,
                        lastActivity: t.lastActivity,
                        batteryLevel: t.batteryLevel,
                        signalStrength: t.signalStrength,
                        temperature: t.temperature,
                        uptime: t.uptime,
                        lastRebootTime: t.lastRebootTime,
                        configurationHash: t.configurationHash,
                        imprint: t.imprint,
                        publicKey: t.publicKey,
                        parentActorId: a.parentActorId || t.parentActorId
                    };
                });
                callback({
                    recordsTotal: result.totalCount || 0,
                    recordsFiltered: result.totalCount || 0,
                    data: rows
                });
            }).catch(function (e) {
                console.error('[Terminals] Ajax error:', e);
                callback({ recordsTotal: 0, recordsFiltered: 0, data: [] });
            });
        },
        columnDefs: dataTableColumns
    }));
    
    
    
    //<suite-custom-code-block-2>
    //</suite-custom-code-block-2>

    createModal.onResult(function () {
        dataTable.ajax.reloadEx();
        abp.notify.success("Terminal créé avec succès !");
    });

    editModal.onResult(function () {
        dataTable.ajax.reloadEx();
        abp.notify.success("Terminal modifié avec succès !");
    });

    importModal.onResult(function () {
        dataTable.ajax.reloadEx();
    });

    $("#NewTerminalButton").click(function (e) {
        e.preventDefault();
        createModal.open();
    });

    $("#ImportTerminalsButton").click(function (e) {
        e.preventDefault();
        importModal.open();
    });

    $("#ExportTerminalsButton").click(function (e) {
        e.preventDefault();
        window.location = abp.appPath + "Terminals?handler=Export";
    });

	$("#SearchForm").submit(function (e) {
        e.preventDefault();
        dataTable.ajax.reloadEx();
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
    
    // Forcer le rechargement quand les dictionnaires sont chargés
    $(document).ready(function() {
        // Attendre un peu que les dictionnaires soient chargés
        setTimeout(function() {
            if (window.actorDictionary && window.pdvDictionary) {
                dataTable.ajax.reloadEx();
            }
        }, 500);
    });
    
    //<suite-custom-code-block-3>
    //</suite-custom-code-block-3>
    
    
    
    
    
    
    
});
