$(function () {
    var l = abp.localization.getResource("Payment");
	
	var paymentMethodService = window.cMIBills.payment.paymentMethods.paymentMethods;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PaymentMethods/CreateModal",
        scriptUrl: abp.appPath + "Pages/PaymentMethods/createModal.js",
        modalClass: "paymentMethodCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PaymentMethods/EditModal",
        scriptUrl: abp.appPath + "Pages/PaymentMethods/editModal.js",
        modalClass: "paymentMethodEdit"
    });

    var detailModal = new abp.ModalManager({
        viewUrl: abp.appPath + "PaymentMethods/DetailModal",
        scriptUrl: abp.appPath + "Pages/PaymentMethods/detailModal.js",
        modalClass: "PaymentMethodDetail"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			code: $("#CodeFilter").val(),
			description: $("#DescriptionFilter").val(),
			provider: $("#ProviderFilter").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			minAmountMin: $("#MinAmountFilterMin").val(),
			minAmountMax: $("#MinAmountFilterMax").val(),
			maxAmountMin: $("#MaxAmountFilterMin").val(),
			maxAmountMax: $("#MaxAmountFilterMax").val(),
			transactionFeeMin: $("#TransactionFeeFilterMin").val(),
			transactionFeeMax: $("#TransactionFeeFilterMax").val(),
			supportedCurrencies: $("#SupportedCurrenciesFilter").val(),
			requiredFields: $("#RequiredFieldsFilter").val(),
			configuration: $("#ConfigurationFilter").val(),
			apiEndpoint: $("#ApiEndpointFilter").val(),
            testMode: (function () {
                var value = $("#TestModeFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			priorityMin: $("#PriorityFilterMin").val(),
			priorityMax: $("#PriorityFilterMax").val(),
			iconUrl: $("#IconUrlFilter").val()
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
                                visible: abp.auth.isGranted('Payment.PaymentMethods.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('Payment.PaymentMethods.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    paymentMethodService.delete(data.record.id)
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
			{ data: "name" },
			{ data: "code" },
			{ data: "description" },
			{ data: "provider" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "minAmount" },
			{ data: "maxAmount" },
			{ data: "transactionFee" },
			{ data: "supportedCurrencies" },
			{ data: "requiredFields" },
			{ data: "configuration" },
			{ data: "apiEndpoint" },
            {
                data: "testMode",
                
                render: function (testMode) {
                    return testMode ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "priority" },
			{ data: "iconUrl" }        
    ];
    
    
    
    

    var dataTable = $("#PaymentMethodsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(paymentMethodService.getList, getFilter),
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

    $("#NewPaymentMethodButton").click(function (e) {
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
