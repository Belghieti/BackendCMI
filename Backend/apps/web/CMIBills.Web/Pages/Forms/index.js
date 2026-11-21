$(function () {
    var l = abp.localization.getResource("MerchantConfiguration");
	
	var formService = window.cMIBills.merchantConfiguration.forms.forms;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Forms/CreateModal",
        scriptUrl: abp.appPath + "Pages/Forms/createModal.js",
        modalClass: "formCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Forms/EditModal",
        scriptUrl: abp.appPath + "Pages/Forms/editModal.js",
        modalClass: "formEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            name: $("#NameFilter").val(),
			code: $("#CodeFilter").val(),
			title: $("#TitleFilter").val(),
			description: $("#DescriptionFilter").val(),
			billId: $("#BillIdFilter").val(),
			formType: $("#FormTypeFilter").val(),
			versionMin: $("#VersionFilterMin").val(),
			versionMax: $("#VersionFilterMax").val(),
            isActive: (function () {
                var value = $("#IsActiveFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			layout: $("#LayoutFilter").val(),
			submitButtonText: $("#SubmitButtonTextFilter").val(),
			cancelButtonText: $("#CancelButtonTextFilter").val(),
            showProgressBar: (function () {
                var value = $("#ShowProgressBarFilter").val();
                if (value === undefined || value === null || value === '') {
                    return '';
                }
                return value === 'true';
            })(),
			submissionLimit: $("#SubmissionLimitFilter").val()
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
                                visible: abp.auth.isGranted('MerchantConfiguration.Forms.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('MerchantConfiguration.Forms.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    formService.delete(data.record.id)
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
			{ data: "title" },
			{ data: "description" },
			{ data: "billId" },
            {
                data: "formType",
                
                render: function (formType) {
                    if (formType === undefined ||
                        formType === null) {
                        return "";
                    }

                    var localizationKey = "Enum:FormType." + formType;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            },
			{ data: "version" },
            {
                data: "isActive",
                
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            {
                data: "layout",
                
                render: function (layout) {
                    if (layout === undefined ||
                        layout === null) {
                        return "";
                    }

                    var localizationKey = "Enum:Layout." + layout;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            },
			{ data: "submitButtonText" },
			{ data: "cancelButtonText" },
            {
                data: "showProgressBar",
                
                render: function (showProgressBar) {
                    return showProgressBar ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "submissionLimit" }        
    ];
    
    
        var showDetailRows = abp.auth.isGranted('MerchantConfiguration.FormLines') ;
    if(showDetailRows) {
        dataTableColumns.unshift({
            class: "details-control text-center",
            orderable: false,
            data: null,
            defaultContent: '<i class="fa fa-chevron-down"></i>',
            width: "0.1rem"
        });
    }
    else {
        $("#DetailRowTHeader").remove();
    }
    
    if(abp.auth.isGranted('MerchantConfiguration.Forms.Delete')) {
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

    var dataTable = $("#FormsTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[2, "desc"]],
        ajax: abp.libs.datatables.createAjax(formService.getList, getFilter),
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
                       
                       formService.deleteAll(getFilter())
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

                        formService.deleteByIds(selectedRecordsIds)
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

    $("#NewFormButton").click(function (e) {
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

        formService.getDownloadToken().then(
            function(result){
                    var input = getFilter();
                    var url =  abp.appPath + 'api/merchantconfiguration/forms/as-excel-file' + 
                        abp.utils.buildQueryString([
                            { name: 'downloadToken', value: result.token },
                            { name: 'filterText', value: input.filterText }, 
                            { name: 'name', value: input.name }, 
                            { name: 'code', value: input.code }, 
                            { name: 'title', value: input.title }, 
                            { name: 'description', value: input.description }, 
                            { name: 'billId', value: input.billId }, 
                            { name: 'formType', value: input.formType },
                            { name: 'versionMin', value: input.versionMin },
                            { name: 'versionMax', value: input.versionMax }, 
                            { name: 'isActive', value: input.isActive }, 
                            { name: 'layout', value: input.layout }, 
                            { name: 'submitButtonText', value: input.submitButtonText }, 
                            { name: 'cancelButtonText', value: input.cancelButtonText }, 
                            { name: 'showProgressBar', value: input.showProgressBar }, 
                            { name: 'submissionLimit', value: input.submissionLimit }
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
    
    
    
        $('#FormsTable').on('click', 'td.details-control', function () {
        $(this).find("i").toggleClass("fa-chevron-down").toggleClass("fa-chevron-up");
        
        var tr = $(this).parents('tr');
        var row = dataTable.row(tr);

        if (row.child.isShown()) {
            row.child.hide();
            tr.removeClass('shown');
        }
        else {
            var data = row.data();
            
            detailRows(data)
                .done(function (result) {
                    row.child(result).show();
                    initDataGrids(data);
                });

            tr.addClass('shown');
        }
    } );

    function detailRows (data) {
        return $.ajax(abp.appPath + "Forms/ChildDataGrid?formId=" + data.id)
            .done(function (result) {
                return result;
            });
    }
    
    function initDataGrids(data) {
        initFormLineGrid(data)
    }
    
        function initFormLineGrid(data) {
        if(!abp.auth.isGranted("MerchantConfiguration.FormLines")) {
            return;
        }
        
        var formId = data.id;

        
        var formLineService = window.cMIBills.merchantConfiguration.formLines.formLines;

        var formLineCreateModal = new abp.ModalManager({
            viewUrl: abp.appPath + "FormLines/CreateModal",
            scriptUrl: abp.appPath + "Pages/FormLines/createModal.js",
            modalClass: "formLineCreate"
        });

        var formLineEditModal = new abp.ModalManager({
            viewUrl: abp.appPath + "FormLines/EditModal",
            scriptUrl: abp.appPath + "Pages/FormLines/editModal.js",
            modalClass: "formLineEdit"
        });

        var formLineDataTable = $("#FormLinesTable-" + formId).DataTable(abp.libs.datatables.normalizeConfiguration({
            processing: true,
            serverSide: true,
            paging: true,
            searching: false,
            responsive: true,
            scrollX: true,
            autoWidth: true,
            scrollCollapse: true,
            order: [[1, "asc"]],
            ajax: abp.libs.datatables.createAjax(formLineService.getListByFormId, {
                formId: formId,
                maxResultCount: 5
            }),
            columnDefs: [
                {
                    rowAction: {
                        items:
                            [
                                {
                                    text: l("Edit"),
                                    visible: abp.auth.isGranted('MerchantConfiguration.FormLines.Edit'),
                                    action: function (data) {
                                        formLineEditModal.open({
                                            id: data.record.id
                                        });
                                    }
                                },
                                {
                                    text: l("Delete"),
                                    visible: abp.auth.isGranted('MerchantConfiguration.FormLines.Delete'),
                                    confirmMessage: function () {
                                        return l("DeleteConfirmationMessage");
                                    },
                                    action: function (data) {
                                        formLineService.delete(data.record.id)
                                            .then(function () {
                                                abp.notify.success(l("SuccessfullyDeleted"));
                                                formLineDataTable.ajax.reloadEx();
                                            });
                                    }
                                }
                            ]
                    },
                    width: "1rem"
                },
                { data: "label", width: "0.1rem" },
			{ data: "name", width: "0.1rem" },
            {
                data: "fieldType",
                width: "0.1rem",
                render: function (fieldType) {
                    if (fieldType === undefined ||
                        fieldType === null) {
                        return "";
                    }

                    var localizationKey = "Enum:FieldType." + fieldType;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            },
            {
                data: "isRequired",
                width: "0.1rem",
                render: function (isRequired) {
                    return isRequired ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "placeholder", width: "0.1rem" },
			{ data: "order", width: "0.1rem" },
			{ data: "defaultValue", width: "0.1rem" },
			{ data: "helpText", width: "0.1rem" },
            {
                data: "isVisible",
                width: "0.1rem",
                render: function (isVisible) {
                    return isVisible ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
            {
                data: "isActive",
                width: "0.1rem",
                render: function (isActive) {
                    return isActive ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "icon", width: "0.1rem" },
            {
                data: "isReadOnly",
                width: "0.1rem",
                render: function (isReadOnly) {
                    return isReadOnly ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            },
			{ data: "maxLength", width: "0.1rem" },
			{ data: "minLength", width: "0.1rem" },
			{ data: "maxValue", width: "0.1rem" },
			{ data: "minValue", width: "0.1rem" },
			{ data: "step", width: "0.1rem" },
			{ data: "regex", width: "0.1rem" },
			{ data: "optionsJson", width: "0.1rem" },
			{ data: "optionsUrl", width: "0.1rem" },
            {
                data: "storageType",
                width: "0.1rem",
                render: function (storageType) {
                    if (storageType === undefined ||
                        storageType === null) {
                        return "";
                    }

                    var localizationKey = "Enum:StorageType." + storageType;
                    var localized = l(localizationKey);

                    if (localized === localizationKey) {
                        abp.log.warn("No localization found for " + localizationKey);
                        return "";
                    }

                    return localized;
                }
            },
			{ data: "systemKey", width: "0.1rem" },
            {
                data: "isInfoToShow",
                width: "0.1rem",
                render: function (isInfoToShow) {
                    return isInfoToShow ? '<i class="fa fa-check"></i>' : '<i class="fa fa-times"></i>';
                }
            }
            ]
        }));

        formLineCreateModal.onResult(function () {
            formLineDataTable.ajax.reloadEx();
        });

        formLineEditModal.onResult(function () {
            formLineDataTable.ajax.reloadEx();
        });

        $("button.NewFormLineButton").off("click").on("click", function (e) {
            formLineCreateModal.open({
                formId: $(this).data("form-id")
            });
        });
    }
    
    
});
