$(function () {
    var l = abp.localization.getResource("Payment");
	
	var refundService = window.cMIBills.payment.refunds.refunds;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Refunds/CreateModal",
        scriptUrl: abp.appPath + "Pages/Refunds/createModal.js",
        modalClass: "refundCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Refunds/EditModal",
        scriptUrl: abp.appPath + "Pages/Refunds/editModal.js",
        modalClass: "refundEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            refundReference: $("#RefundReferenceFilter").val(),
			fatouratiTransactionRef: $("#FatouratiTransactionRefFilter").val(),
			paymentRef: $("#PaymentRefFilter").val(),
			paymentSystemTransactionRef: $("#PaymentSystemTransactionRefFilter").val(),
			orderId: $("#OrderIdFilter").val(),
			channelCode: $("#ChannelCodeFilter").val(),
			operatorCode: $("#OperatorCodeFilter").val(),
			sourceId: $("#SourceIdFilter").val(),
			tokenRef: $("#TokenRefFilter").val(),
			refundedAmountMin: $("#RefundedAmountFilterMin").val(),
			refundedAmountMax: $("#RefundedAmountFilterMax").val(),
			currency: $("#CurrencyFilter").val(),
			status: $("#StatusFilter").val(),
			transactionDateMin: $("#TransactionDateFilterMin").val(),
			transactionDateMax: $("#TransactionDateFilterMax").val(),
            isIntegrityVerified: (function () {
                var value = $("#IsIntegrityVerifiedFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			refundSplit: $("#RefundSplitFilter").val(),
			metadata: $("#MetadataFilter").val()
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
                                visible: abp.auth.isGranted('Payment.Refunds.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('Payment.Refunds.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    refundService.delete(data.record.id)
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
			{ data: "refundReference" },
			{ data: "fatouratiTransactionRef" },
			{ data: "paymentRef" },
			{ data: "paymentSystemTransactionRef" },
			{ data: "orderId" },
			{ data: "channelCode" },
			{ data: "operatorCode" },
			{ data: "sourceId" },
			{ data: "tokenRef" },
			{ data: "refundedAmount" },
			{ data: "currency" },
            {
                data: "status",
                
                render: function (status) {
                    if (status === undefined ||
                        status === null) {
                        return "";
                    }

                    var localizationKey = "Enum:RefundStatus." + status;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            },
            {
                data: "transactionDate",
                
                render: function (transactionDate) {
                    if (!transactionDate) {
                        return "";
                    }
                    
					var date = Date.parse(transactionDate);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isIntegrityVerified",
                
                render: function (isIntegrityVerified) {
                    return isIntegrityVerified ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "refundSplit" },
			{ data: "metadata" }        
    ];
    
    
    
    
    if(abp.auth.isGranted('Payment.Refunds.Delete')) {
        dataTableColumns.unshift({
                targets: 0,
                data: null,
                orderable: false,
                className: 'select-checkbox',
                width: "0.5rem",
                render: function (data) {
                    return '<input type="checkbox" class="form-check-input select-row-checkbox" data-id="' + data.id + '"/>'
            }
        });
    }
    else {
        $("#BulkDeleteCheckboxTheader").remove();
    }

    var dataTable = $("#RefundsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[1, "desc"]],
        ajax: abp.libs.datatables.createAjax(refundService.getList, getFilter),
        columnDefs: dataTableColumns
    }));
    
    
    dataTable.on("xhr", function () {
       selectOrUnselectAllCheckboxes(false);
       showOrHideContextMenu();
        $("#select_all").prop("indeterminate", false);
        $("#select_all").prop("checked", false);
    });    
    
    function selectOrUnselectAllCheckboxes(selectAll) {
        $(".select-row-checkbox").each(function () {
            $(this).prop("checked", selectAll);
        });
    }


    $("#select_all").click(function () {
        if($(this).is(":checked")) {
            selectOrUnselectAllCheckboxes(true);
        }
        else {
            $(".select-row-checkbox").each(function () {
                selectOrUnselectAllCheckboxes(false);
            });
        }

        showOrHideContextMenu();
    });
    
    dataTable.on("change", "input[type='checkbox'].select-row-checkbox", function () {
       var unSelectedCheckboxes = $("input[type='checkbox'].select-row-checkbox:not(:checked)");
       
       if(unSelectedCheckboxes.length >= 1) {
           var dataRecordTotal = dataTable.context[0].json.data.length;
           if(unSelectedCheckboxes.length === dataRecordTotal) {
               $("#select_all").prop("indeterminate", false);
               $("#select_all").prop("checked", false);
           }
           else {
               $("#select_all").prop("indeterminate", true);
           }   
       }
       else {
           $("#select_all").prop("indeterminate", false);
           $("#select_all").prop("checked", true);
       }

        showOrHideContextMenu();
    });
    
    var showOrHideContextMenu = function () {
        var selectedCheckboxes = $("input[type='checkbox'].select-row-checkbox:is(:checked)");
        var selectedCheckboxCount = selectedCheckboxes.length;
        var dataRecordTotal = dataTable.context[0].json.data.length;
        var recordsTotal = dataTable.context[0].json.recordsTotal;
        
        if(selectedCheckboxCount >= 1) {
            $("#bulk-delete-context-menu").removeClass("d-none");
            
            $("#items-selected-info-message").html(
                selectedCheckboxCount === 1
                ? l("OneItemOnThisPageIsSelected")
                : l("NumberOfItemsOnThisPageAreSelected", selectedCheckboxCount));
            
            $("#items-selected-info-message").removeClass("d-none");
            
            if(selectedCheckboxCount === dataRecordTotal && recordsTotal > dataRecordTotal) {
                $("#select-all-items-btn").html(l("SelectAllItems", recordsTotal));
                $("#select-all-items-btn").removeClass("d-none");

                $("#select-all-items-btn").off("click");
                $("#select-all-items-btn").click(function () {
                    $(this).data("selected", true);
                    $(this).addClass("d-none");
                    $("#items-selected-info-message").html(l("AllItemsAreSelected", recordsTotal));
                    $("#clear-selection-btn").removeClass("d-none");
                });
                
                $("#clear-selection-btn").off("click");
                $("#clear-selection-btn").click(function () {
                    $("#select-all-items-btn").data("selected", false);
                    $("#select_all").prop("checked", false);
                    selectOrUnselectAllCheckboxes(false);
                    showOrHideContextMenu();
                });
                
            }
            else {
                $("#select-all-items-btn").addClass("d-none");
                $("#select-all-items-btn").data("selected", false);
                $("#clear-selection-btn").addClass("d-none");
            }
            
            $("#delete-selected-items").off("click");
            $("#delete-selected-items").click(function () {
                if($("#select-all-items-btn").data("selected") === true) {
                    abp.message.confirm(l("DeleteAllRecords"), function (confirmed) {
                       if(!confirmed) {
                           return;
                       } 
                       
                       refundService.deleteAll(getFilter())
                           .then(function () {
                               dataTable.ajax.reloadEx();
                               selectOrUnselectAllCheckboxes(false);
                               showOrHideContextMenu();
                           });
                    });
                }
                else {
                    var selectedCheckboxes = $("input[type='checkbox'].select-row-checkbox:is(:checked)");
                    var selectedRecordsIds = [];

                    for(var i = 0; i < selectedCheckboxes.length; i++)
                    {
                        selectedRecordsIds.push($(selectedCheckboxes[i]).data("id"));
                    }

                    abp.message.confirm(l("DeleteSelectedRecords", selectedCheckboxes.length), function (confirmed) {
                        if(!confirmed) {
                            return;
                        }

                        refundService.deleteByIds(selectedRecordsIds)
                            .then(function () {
                                dataTable.ajax.reloadEx();
                                selectOrUnselectAllCheckboxes(false);
                                showOrHideContextMenu();
                            });
                    });
                }
            });
        }
        else {
            $("#bulk-delete-context-menu").addClass("d-none");
            $("#select-all-items-btn").addClass("d-none");
            $("#items-selected-info-message").addClass("d-none");
            $("#clear-selection-btn").addClass("d-none");
        }
    };

    
    //<suite-custom-code-block-2>
    //</suite-custom-code-block-2>

    createModal.onResult(function () {
        dataTable.ajax.reloadEx();;
        selectOrUnselectAllCheckboxes(false);
        showOrHideContextMenu();
    });

    editModal.onResult(function () {
        dataTable.ajax.reloadEx();;
        selectOrUnselectAllCheckboxes(false);
        showOrHideContextMenu();        
    });

    $("#NewRefundButton").click(function (e) {
        e.preventDefault();
        createModal.open();
    });

	$("#SearchForm").submit(function (e) {
        e.preventDefault();
        dataTable.ajax.reloadEx();;
        selectOrUnselectAllCheckboxes(false);
        showOrHideContextMenu();
    });

    $("#ExportToExcelButton").click(function (e) {
        e.preventDefault();

        refundService.getDownloadToken().then(
            function(result){
                    var input = getFilter();
                    var url =  abp.appPath + 'api/payment/refunds/as-excel-file' + 
                        abp.utils.buildQueryString([
                            { name: 'downloadToken', value: result.token },
                            { name: 'filterText', value: input.filterText }, 
                            { name: 'refundReference', value: input.refundReference }, 
                            { name: 'fatouratiTransactionRef', value: input.fatouratiTransactionRef }, 
                            { name: 'paymentRef', value: input.paymentRef }, 
                            { name: 'paymentSystemTransactionRef', value: input.paymentSystemTransactionRef }, 
                            { name: 'orderId', value: input.orderId }, 
                            { name: 'channelCode', value: input.channelCode }, 
                            { name: 'operatorCode', value: input.operatorCode }, 
                            { name: 'sourceId', value: input.sourceId }, 
                            { name: 'tokenRef', value: input.tokenRef },
                            { name: 'refundedAmountMin', value: input.refundedAmountMin },
                            { name: 'refundedAmountMax', value: input.refundedAmountMax }, 
                            { name: 'currency', value: input.currency }, 
                            { name: 'status', value: input.status },
                            { name: 'transactionDateMin', value: input.transactionDateMin },
                            { name: 'transactionDateMax', value: input.transactionDateMax }, 
                            { name: 'isIntegrityVerified', value: input.isIntegrityVerified }, 
                            { name: 'refundSplit', value: input.refundSplit }, 
                            { name: 'metadata', value: input.metadata }
                            ]);
                            
                    var downloadWindow = window.open(url, '_blank');
                    downloadWindow.focus();
            }
        )
    });

    $('#AdvancedFilterSectionToggler').on('click', function (e) {
        $('#AdvancedFilterSection').toggle();
        var iconCss = $("#AdvancedFilterSection").is(":visible") ? "fa ms-1 fa-angle-up" : "fa ms-1 fa-angle-down";
        $(this).find("i").attr("class", iconCss);
    });

    $('#AdvancedFilterSection').on('keypress', function (e) {
        if (e.which === 13) {
            dataTable.ajax.reloadEx();
            selectOrUnselectAllCheckboxes(false);
            showOrHideContextMenu();
        }
    });

    $('#AdvancedFilterSection select').change(function() {
        dataTable.ajax.reloadEx();
        selectOrUnselectAllCheckboxes(false);
        showOrHideContextMenu();
    });
    
    //<suite-custom-code-block-3>
    //</suite-custom-code-block-3>
    
    
    
    
    
    
    
    
});
