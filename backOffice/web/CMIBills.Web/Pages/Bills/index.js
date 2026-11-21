$(function () {
    var l = abp.localization.getResource("Creances");
	
	var billService = window.cMIBills.creances.bills.bills;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Bills/CreateModal",
        scriptUrl: abp.appPath + "Pages/Bills/createModal.js",
        modalClass: "billCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Bills/EditModal",
        scriptUrl: abp.appPath + "Pages/Bills/editModal.js",
        modalClass: "billEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            billerId: $("#BillerIdFilter").val(),
			reference: $("#ReferenceFilter").val(),
			externalReference: $("#ExternalReferenceFilter").val(),
			name: $("#NameFilter").val(),
			description: $("#DescriptionFilter").val(),
			category: $("#CategoryFilter").val(),
			currency: $("#CurrencyFilter").val(),
			priority: $("#PriorityFilter").val(),
			status: $("#StatusFilter").val(),
			ftouratiId: $("#FtouratiIdFilter").val(),
			syncDateMin: $("#SyncDateFilterMin").val(),
			syncDateMax: $("#SyncDateFilterMax").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			notes: $("#NotesFilter").val()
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
                                visible: abp.auth.isGranted('Creances.Bills.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('Creances.Bills.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    billService.delete(data.record.id)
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
			{ data: "billerId" },
			{ data: "reference" },
			{ data: "externalReference" },
			{ data: "name" },
			{ data: "description" },
			{ data: "category" },
			{ data: "currency" },
			{ data: "priority" },
			{ data: "status" },
			{ data: "ftouratiId" },
            {
                data: "syncDate",
                
                render: function (syncDate) {
                    if (!syncDate) {
                        return "";
                    }
                    
					var date = Date.parse(syncDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "notes" }        
    ];
    
    
    
    

    var dataTable = $("#BillsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(billService.getList, getFilter),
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

    $("#NewBillButton").click(function (e) {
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
