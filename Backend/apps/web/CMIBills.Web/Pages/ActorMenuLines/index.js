$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");

    var actorMenuLineService = window.cMIBills.merchantConfiguration.actorMenuLines.actorMenuLines;

    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorMenuLines/CreateModal",
        scriptUrl: abp.appPath + "Pages/ActorMenuLines/createModal.js",
        modalClass: "actorMenuLineCreate"
    });

    var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorMenuLines/EditModal",
        scriptUrl: abp.appPath + "Pages/ActorMenuLines/editModal.js",
        modalClass: "actorMenuLineEdit"
    });

    var getFilter = function () {
        return {
            filterText: $("#FilterText").val(),
            actorId: $("#ActorIdFilter").val(),
            menuLineId: $("#MenuLineIdFilter").val(),
            isEnabled: (function () {
                var value = $("#IsEnabledFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
            actorType: $("#ActorTypeFilter").val(),
            actorTypeId: $("#ActorTypeIdFilter").val()
        };
    };

    var dataTable = $("#ActorMenuLinesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[1, "asc"]],
        ajax: abp.libs.datatables.createAjax(actorMenuLineService.getList, getFilter),
        columnDefs: [
            {
                rowAction: {
                    items:
                        [
                            {
                                text: l("Edit"),
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorMenuLines.Edit'),
                                action: function (data) {
                                    editModal.open({ id: data.record.id });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorMenuLines.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    actorMenuLineService.delete(data.record.id)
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
            { data: "actorId" },
            { data: "menuLineId" },
            {
                data: "isEnabled",
                render: function (isEnabled) {
                    return isEnabled ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            { data: "actorType" },
            { data: "actorTypeId" }
        ]
    }));

    createModal.onResult(function () {
        dataTable.ajax.reloadEx();
    });

    editModal.onResult(function () {
        dataTable.ajax.reloadEx();
    });

    $("#NewActorMenuLineButton").click(function (e) {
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

    $('#AdvancedFilterSection select').change(function () {
        dataTable.ajax.reloadEx();
    });
});
