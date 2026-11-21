$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var actorRelationService = window?.cMIBills?.merchantConfiguration?.actorRelations?.actorRelations;
	if (!actorRelationService) {
		console.error('ActorRelations JS proxy is not loaded. Ensure MerchantConfiguration service proxy script is included.');
		return;
	}
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorRelations/CreateModal",
        scriptUrl: abp.appPath + "Pages/ActorRelations/createModal.js",
        modalClass: "actorRelationCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorRelations/EditModal",
        scriptUrl: abp.appPath + "Pages/ActorRelations/editModal.js",
        modalClass: "actorRelationEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            fromActorId: $("#FromActorIdFilter").val(),
			toActorId: $("#ToActorIdFilter").val(),
			relationTypeId: $("#RelationTypeIdFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			validFromMin: $("#ValidFromFilterMin").val(),
			validFromMax: $("#ValidFromFilterMax").val(),
			validUntilMin: $("#ValidUntilFilterMin").val(),
			validUntilMax: $("#ValidUntilFilterMax").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorRelations.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorRelations.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    actorRelationService.delete(data.record.id)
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
			{ data: "fromActorId" },
			{ data: "toActorId" },
			{ data: "relationTypeId" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            {
                data: "validFrom",
                
                render: function (validFrom) {
                    if (!validFrom) {
                        return "";
                    }
                    
					var date = Date.parse(validFrom);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "validUntil",
                
                render: function (validUntil) {
                    if (!validUntil) {
                        return "";
                    }
                    
					var date = Date.parse(validUntil);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#ActorRelationsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(actorRelationService.getList, getFilter),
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

    $("#NewActorRelationButton").click(function (e) {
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
