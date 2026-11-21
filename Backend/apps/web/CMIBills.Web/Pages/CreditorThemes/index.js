$(function () {
    var l = abp.localization.getResource("ThemeManagement");
	
	var creditorThemeService = window.cMIBills.themeManagement.services.creditorThemes.creditorTheme;
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "CreditorThemes/CreateModal",
        scriptUrl: abp.appPath + "Pages/CreditorThemes/createModal.js",
        modalClass: "creditorThemeCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "CreditorThemes/EditModal",
        scriptUrl: abp.appPath + "Pages/CreditorThemes/editModal.js",
        modalClass: "creditorThemeEdit"
    });

    function normalize(v) { return v === undefined || v === null || v === "" ? null : v; }
    
    var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            creditorId: $("#CreditorIdFilter").val(),
			creditorName: $("#CreditorNameFilter").val(),
			creditorShortName: $("#CreditorShortNameFilter").val(),
			logoUrl: $("#LogoUrlFilter").val(),
			version: $("#VersionFilter").val(),
			creationTimeMin: $("#CreationTimeFilterMin").val(),
			creationTimeMax: $("#CreationTimeFilterMax").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })()
        };
    };
    
    var dataTableColumns = [
            {
                rowAction: {
                    items: [
                        {
                            text: l("Edit"),
                            visible: abp.auth.isGranted('ThemeManagement.CreditorThemes.Edit'),
                            action: function (data) {
                                editModal.open({
                                    id: data.creditorId
                                });
                            }
                        },
                        {
                            text: l("Delete"),
                            visible: abp.auth.isGranted('ThemeManagement.CreditorThemes.Delete'),
                            confirmMessage: function () {
                                return l("DeleteConfirmationMessage");
                            },
                            action: function (data) {
                                creditorThemeService.delete(data.creditorId)
                                    .then(function () {
                                        abp.notify.success(l("SuccessfullyDeleted"));
                                        dataTable.ajax.reloadEx();
                                    });
                            }
                        },
                        {
                            text: function(data) {
                                return data.isActive ? l("Deactivate") : l("Activate");
                            },
                            visible: abp.auth.isGranted('ThemeManagement.CreditorThemes.Edit'),
                            action: function (data) {
                                if (data.isActive) {
                                    creditorThemeService.deactivate(data.creditorId)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeactivated"));
                                            dataTable.ajax.reloadEx();
                                        });
                                } else {
                                    creditorThemeService.activate(data.creditorId)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyActivated"));
                                            dataTable.ajax.reloadEx();
                                        });
                                }
                            }
                        }
                    ]
                },
                width: "1rem"
            },
			{ data: "creditorId" },
			{ data: "creditorName" },
			{ data: "creditorShortName" },
			{ 
                data: "logoUrl",
                render: function (logoUrl) {
                    if (!logoUrl) {
                        return "";
                    }
                    return `<img src="${logoUrl}" alt="Logo" style="width: 30px; height: 30px; object-fit: contain;" />`;
                }
            },
			{ data: "version" },
            {
                data: "creationTime",
                render: function (creationTime) {
                    if (!creationTime) {
                        return "";
                    }
                    var date = Date.parse(creationTime);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isActive",
                render: function (isActive) {
                    return isActive ? 
                        '<span class="badge bg-success"><i class="fa fa-check"></i> ' + l("Active") + '</span>' : 
                        '<span class="badge bg-danger"><i class="fa fa-times"></i> ' + l("Inactive") + '</span>';
                }
            }
    ];

    var dataTable = $("#CreditorThemesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[6, "desc"]], // Trier par date de création
        ajax: abp.libs.datatables.createAjax(creditorThemeService.getList, getFilter),
        columnDefs: dataTableColumns
    }));

    createModal.onResult(function () {
        dataTable.ajax.reloadEx();
    });

    editModal.onResult(function () {
        dataTable.ajax.reloadEx();
    });

    $("#NewCreditorThemeButton").click(function (e) {
        e.preventDefault();
        createModal.open();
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
});
