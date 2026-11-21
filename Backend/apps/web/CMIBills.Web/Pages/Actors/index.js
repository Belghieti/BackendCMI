$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var actorService = window.cMIBills.merchantConfiguration.actors.actors;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Actors/CreateModal",
        scriptUrl: abp.appPath + "Pages/Actors/createModal.js",
        modalClass: "actorCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Actors/EditModal",
        scriptUrl: abp.appPath + "Pages/Actors/editModal.js",
        modalClass: "actorEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			code: $("#CodeFilter").val(),
			description: $("#DescriptionFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			actorTypeId: $("#ActorTypeIdFilter").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.Actors.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Actors.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    actorService.delete(data.record.id)
                                        .then(function () {
                                            abp.notify.success(l("SuccessfullyDeleted"));
                                            dataTable.ajax.reloadEx();;
                                        });
                                }
                            },
                            {
                                text: l("Detail"),
                                visible: true, // ou selon une permission spécifique
                                action: function (data) {
                                    var detailModal = new abp.ModalManager({
                                        viewUrl: abp.appPath + "Actors/DetailModal",
                                        scriptUrl: abp.appPath + "Pages/Actors/detailModal.js",
                                        modalClass: "actorDetails"
                                    });
                                    detailModal.open({ id: data.record.id });
                                }
                            }
                        ]
                },
                width: "1rem"
            },
			{ data: "name" },
			{ data: "code" },
            { data: "description" },
            {
                title: l("ActorType"),
                data: "actorTypeId",
                render: function (data) {
                    return window.actorTypeDictionary[data] ?? data;
                }
            },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }       
    ];
    
    
    
    

    var dataTable = $("#ActorsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(actorService.getList, getFilter),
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

    $("#NewActorButton").click(function (e) {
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
