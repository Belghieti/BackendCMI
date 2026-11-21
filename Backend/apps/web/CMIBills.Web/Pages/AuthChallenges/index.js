$(function () {
    var l = abp.localization.getResource("POSAuthentication");
	
	var authChallengeService = window.cMIBills.pOSAuthentication.authChallenges.authChallenges;
	
	
    var createModal = new abp.ModalManager({
        viewUrl: abp.appPath + "AuthChallenges/CreateModal",
        scriptUrl: abp.appPath + "Pages/AuthChallenges/createModal.js",
        modalClass: "authChallengeCreate"
    });

	var editModal = new abp.ModalManager({
        viewUrl: abp.appPath + "AuthChallenges/EditModal",
        scriptUrl: abp.appPath + "Pages/AuthChallenges/editModal.js",
        modalClass: "authChallengeEdit"
    });

	var getFilter = function() {
        return {
            filterText: $("#FilterText").val(),
            terminalId: $("#TerminalIdFilter").val(),
			challengeType: $("#ChallengeTypeFilter").val(),
			challengeData: $("#ChallengeDataFilter").val(),
			responseData: $("#ResponseDataFilter").val(),
			status: $("#StatusFilter").val(),
			expiresAtMin: $("#ExpiresAtFilterMin").val(),
			expiresAtMax: $("#ExpiresAtFilterMax").val()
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
                                visible: abp.auth.isGranted('POSAuthentication.AuthChallenges.Edit'),
                                action: function (data) {
                                    editModal.open({
                                     id: data.record.id
                                     });
                                }
                            },
                            {
                                text: l("Delete"),
                                visible: abp.auth.isGranted('POSAuthentication.AuthChallenges.Delete'),
                                confirmMessage: function () {
                                    return l("DeleteConfirmationMessage");
                                },
                                action: function (data) {
                                    authChallengeService.delete(data.record.id)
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
			{ data: "terminalId" },
			{ data: "challengeType" },
			{ data: "challengeData" },
			{ data: "responseData" },
			{ data: "status" },
            {
                data: "expiresAt",
                
                render: function (expiresAt) {
                    if (!expiresAt) {
                        return "";
                    }
                    
					var date = Date.parse(expiresAt);
                    return (new Date(date)).toLocaleDateString(abp.localization.currentCulture.name);
                }
            }        
    ];
    
    
    
    

    var dataTable = $("#AuthChallengesTable").DataTable(abp.libs.datatables.normalizeConfiguration({
        processing: true,
        serverSide: true,
        paging: true,
        searching: false,
        scrollX: true,
        autoWidth: true,
        scrollCollapse: true,
        order: [[0, "desc"]],
        ajax: abp.libs.datatables.createAjax(authChallengeService.getList, getFilter),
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

    $("#NewAuthChallengeButton").click(function (e) {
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
