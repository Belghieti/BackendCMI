$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var actorPaymentMethodService = window.cMIBills.merchantConfiguration.actorPaymentMethods.actorPaymentMethods;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorPaymentMethods/CreateModal",
        scriptUrl: abp.appPath + "Pages/ActorPaymentMethods/createModal.js",
        modalClass: "actorPaymentMethodCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "ActorPaymentMethods/EditModal",
        scriptUrl: abp.appPath + "Pages/ActorPaymentMethods/editModal.js",
        modalClass: "actorPaymentMethodEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            actorId: $("#ActorIdFilter").val(),
			paymentMethodId: $("#PaymentMethodIdFilter").val(),
            isEnabled: (function () {
                var value = $("#IsEnabledFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			configuration: $("#ConfigurationFilter").val(),
			feesOverrideMin: $("#FeesOverrideFilterMin").val(),
			feesOverrideMax: $("#FeesOverrideFilterMax").val(),
			limitsOverride: $("#LimitsOverrideFilter").val(),
			supportedFlows: $("#SupportedFlowsFilter").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorPaymentMethods.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.ActorPaymentMethods.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    actorPaymentMethodService.delete(data.record.id)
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
			{ data: "actorId" },
			{ data: "paymentMethodId" },
            {
                data: "isEnabled",
                
                render: function (isEnabled) {
                    return isEnabled ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "configuration" },
			{ data: "feesOverride" },
			{ data: "limitsOverride" },
            {
                data: "supportedFlows",
                
                render: function (supportedFlows) {
                    if (supportedFlows === undefined ||
                        supportedFlows === null) {
                        return "";
                    }

                    var localizationKey = "Enum:PaymentFlowType." + supportedFlows;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#ActorPaymentMethodsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(actorPaymentMethodService.getList, getFilter),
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

    $("#NewActorPaymentMethodButton").click(function (e) {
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
