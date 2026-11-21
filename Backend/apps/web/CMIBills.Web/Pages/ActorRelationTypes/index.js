$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var actorRelationTypeService = window.cMIBills.merchantConfiguration.actorRelationTypes.actorRelationTypes;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorRelationTypes/CreateModal",
        scriptUrl: abp.appPath + "Pages/ActorRelationTypes/createModal.js",
        modalClass: "actorRelationTypeCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorRelationTypes/EditModal",
        scriptUrl: abp.appPath + "Pages/ActorRelationTypes/editModal.js",
        modalClass: "actorRelationTypeEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            code: $("#CodeFilter").val(),
			label: $("#LabelFilter").val(),
			description: $("#DescriptionFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
            isBidirectional: (function () {
                var value = $("#IsBidirectionalFilter").val();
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
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorRelationTypes.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorRelationTypes.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    actorRelationTypeService.delete(data.record.id)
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
			{ data: "code" },
			{ data: "label" },
			{ data: "description" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            {
                data: "isBidirectional",
                
                render: function (isBidirectional) {
                    return isBidirectional ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#ActorRelationTypesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(actorRelationTypeService.getList, getFilter),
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

    $("#NewActorRelationTypeButton").click(function (e) {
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
