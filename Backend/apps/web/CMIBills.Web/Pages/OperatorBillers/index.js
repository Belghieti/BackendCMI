$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var operatorBillerService = window.cMIBills.merchantConfiguration.operatorBillers.operatorBillers;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "OperatorBillers/CreateModal",
        scriptUrl: abp.appPath + "Pages/OperatorBillers/createModal.js",
        modalClass: "operatorBillerCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "OperatorBillers/EditModal",
        scriptUrl: abp.appPath + "Pages/OperatorBillers/editModal.js",
        modalClass: "operatorBillerEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            operatorId: $("#OperatorIdFilter").val(),
			billerId: $("#BillerIdFilter").val(),
			relationshipType: $("#RelationshipTypeFilter").val(),
			startDateMin: $("#StartDateFilterMin").val(),
			startDateMax: $("#StartDateFilterMax").val(),
			endDateMin: $("#EndDateFilterMin").val(),
			endDateMax: $("#EndDateFilterMax").val(),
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
                                visible: abp.auth.isGranted('MerchantConfiguration.OperatorBillers.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.OperatorBillers.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    operatorBillerService.delete(data.record.id)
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
			{ data: "operatorId" },
			{ data: "billerId" },
			{ data: "relationshipType" },
            {
                data: "startDate",
                
                render: function (startDate) {
                    if (!startDate) {
                        return "";
                    }
                    
					var date = Date.parse(startDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "endDate",
                
                render: function (endDate) {
                    if (!endDate) {
                        return "";
                    }
                    
					var date = Date.parse(endDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#OperatorBillersTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(operatorBillerService.getList, getFilter),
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

    $("#NewOperatorBillerButton").click(function (e) {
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
