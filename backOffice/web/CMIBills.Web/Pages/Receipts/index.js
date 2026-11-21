$(function () {
    var l = abp.localization.getResource("Payment");
	
	var receiptService = window.cMIBills.payment.receipts.receipts;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Receipts/CreateModal",
        scriptUrl: abp.appPath + "Pages/Receipts/createModal.js",
        modalClass: "receiptCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Receipts/EditModal",
        scriptUrl: abp.appPath + "Pages/Receipts/editModal.js",
        modalClass: "receiptEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            transactionId: $("#TransactionIdFilter").val(),
			receiptNumber: $("#ReceiptNumberFilter").val(),
			template: $("#TemplateFilter").val(),
			data: $("#DataFilter").val(),
			format: $("#FormatFilter").val(),
			printedAtMin: $("#PrintedAtFilterMin").val(),
			printedAtMax: $("#PrintedAtFilterMax").val(),
			reprintedAtMin: $("#ReprintedAtFilterMin").val(),
			reprintedAtMax: $("#ReprintedAtFilterMax").val(),
            isPrinted: (function () {
                var value = $("#IsPrintedFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			reprintCountMin: $("#ReprintCountFilterMin").val(),
			reprintCountMax: $("#ReprintCountFilterMax").val(),
			qrCode: $("#QrCodeFilter").val(),
			digitalCopy: $("#DigitalCopyFilter").val(),
            emailSent: (function () {
                var value = $("#EmailSentFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
            smsSent: (function () {
                var value = $("#SmsSentFilter").val();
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
                                visible: abp.auth.isGranted('Payment.Receipts.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('Payment.Receipts.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    receiptService.delete(data.record.id)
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
			{ data: "transactionId" },
			{ data: "receiptNumber" },
			{ data: "template" },
			{ data: "data" },
			{ data: "format" },
            {
                data: "printedAt",
                
                render: function (printedAt) {
                    if (!printedAt) {
                        return "";
                    }
                    
					var date = Date.parse(printedAt);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "reprintedAt",
                
                render: function (reprintedAt) {
                    if (!reprintedAt) {
                        return "";
                    }
                    
					var date = Date.parse(reprintedAt);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            },
            {
                data: "isPrinted",
                
                render: function (isPrinted) {
                    return isPrinted ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "reprintCount" },
			{ data: "qrCode" },
			{ data: "digitalCopy" },
            {
                data: "emailSent",
                
                render: function (emailSent) {
                    return emailSent ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            {
                data: "smsSent",
                
                render: function (smsSent) {
                    return smsSent ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#ReceiptsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(receiptService.getList, getFilter),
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

    $("#NewReceiptButton").click(function (e) {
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
