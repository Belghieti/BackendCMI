//var abp = abp || {};

////<suite-custom-code-block-1>
////</suite-custom-code-block-1>

//abp.modals.terminalCreate = function () {
//    var initModal = function (publicApi, args) {
//        var l = abp.localization.getResource("POSAuthentication");
        
        
//        //// Initialiser le step-form
//        //var $stepForm = publicApi.getModal().find("abp-step-form");
//        //if ($stepForm.length) {
//        //    // ABP fournit d�j� les boutons via <abp-step-form-buttons />
//        //    // Mais si tu veux custom, tu peux ajouter ici
//        //    $stepForm.abpStepForm();
//        //}
        
        
        
//    };
    
//    //<suite-custom-code-block-2>
//    //</suite-custom-code-block-2>

//    return {
//        initModal: initModal
//    };
//};

//<suite-custom-code-block-3>
//</suite-custom-code-block-3>
var abp = abp || {};

abp.modals.terminalCreate = function () {
    var initModal = function (publicApi, args) {
        console.log("[terminalCreate] initModal", { args: args });
        try {
            var modalEl = publicApi.getModal && publicApi.getModal();
            console.log("[terminalCreate] modal element:", modalEl && modalEl[0]);
            var currentStep = 1;
            var $form = $(modalEl).closest('form');
            if ($form.length === 0) { $form = $('form[data-ajaxForm="true"]').first(); }
            $(modalEl).find('#wizardSubmit').off('click.terminalCreate').on('click.terminalCreate', function (e) {
                console.log('[terminalCreate] Save clicked');
            });
            $form.off('submit.terminalCreate').on('submit.terminalCreate', function (e) {
                console.log('[terminalCreate] form submit triggered', { step: currentStep });
            });
            function showStep(step) {
                currentStep = step;
                $(modalEl).find('.wizard-step').addClass('d-none');
                $(modalEl).find('.wizard-step[data-step="' + step + '"]').removeClass('d-none');
                if (step === 1) { $('#wizardPrev').addClass('d-none'); } else { $('#wizardPrev').removeClass('d-none'); }
                // 3 steps total
                if (step >= 3) {
                    $('#wizardNext').addClass('d-none');
                    $('#wizardSubmit').removeClass('d-none');
                } else {
                    $('#wizardNext').removeClass('d-none');
                    $('#wizardSubmit').addClass('d-none');
                }
                console.log('[terminalCreate] showStep', step);
            }
            var billGroupService = window.cMIBills.merchantConfiguration.billGroups.billGroups;

            function getSelectedBillIds() {
                var $sel = $('#TerminalCreateModal select[name="Terminal.Bills"]');
                return $sel.find('option:selected').map(function () { return $(this).val(); }).get();
            }

            $(modalEl).find('#wizardPrev').off('click.terminalCreate').on('click.terminalCreate', function () { if (currentStep > 1) showStep(currentStep - 1); });
            $(modalEl).find('#wizardNext').off('click.terminalCreate').on('click.terminalCreate', function () {
                $(modalEl).find('#ActorSelect').removeClass('is-invalid');

                if (currentStep === 1) {
                    var billIds = getSelectedBillIds();
                    if (billIds.length) {
                        $('#wizardNext').prop('disabled', true);
                        billGroupService.createBillGroupSimple({ billIds: billIds })
                            .then(function (res) {
                                var code = res && (res.groupCode || res.GroupCode);
                                if (code) {
                                    $('#TerminalCreateModal input[name="Terminal.BillGroupId"]').val(code);
                                    console.log('[terminalCreate] BillGroup created, groupCode=', code);
                                } else {
                                    console.warn('[terminalCreate] No groupCode in response', res);
                                }
                                if (currentStep < 3) showStep(currentStep + 1);
                            })
                            .catch(function (e) {
                                console.error('[terminalCreate] createBillGroupSimple error', e);
                                abp.notify.error('Création du BillGroup échouée');
                            })
                            .always(function () {
                                $('#wizardNext').prop('disabled', false);
                            });
                        return;
                    } else {
                        // Aucun bill sélectionné
                        $('#TerminalCreateModal input[name="Terminal.BillGroupId"]').val('');
                    }
                }

                if (currentStep < 3) showStep(currentStep + 1);
            });
            showStep(1);
        } catch (e) {
            console.warn("[terminalCreate] modal access error", e);
        }

        function renderSelectedBills() {
            try {
                var $sel = $('#TerminalCreateModal select[name="Terminal.Bills"]');
                var names = $sel.find('option:selected').map(function () { return $(this).text(); }).get();
                var html = names.length
                    ? names.map(function (n) { return '<span class="badge bg-primary me-1 mb-1">' + n + '</span>'; }).join('')
                    : '<span class="text-muted">Aucune créance sélectionnée</span>';
                $('#selectedBills').html(html);
            } catch (err) {
                console.warn('[terminalCreate] renderSelectedBills error', err);
            }
        }

        // initial render and on change
        $(document).off('change.terminalCreate', '#TerminalCreateModal select[name="Terminal.Bills"]').on('change.terminalCreate', '#TerminalCreateModal select[name="Terminal.Bills"]', renderSelectedBills);
        renderSelectedBills();

        $('#TerminalBrandSelect').on('change', function () {
            var brandId = $(this).val();
            console.log("[terminalCreate] BrandId selected:", brandId);
            var $terminalModel = $('#TerminalModelSelect');

            $terminalModel.empty();
            $terminalModel.append(new Option("Choisir...", ""));

            if (brandId) {
                console.log("[terminalCreate] Fetch Models by brand", brandId);
                abp.ajax({
                    url: '/Terminals/CreateModal?handler=ModelsByBrand&brandId=' + brandId,
                    type: 'GET'
                }).done(function (data) {
                    console.log("[terminalCreate] Models fetched:", data);
                    data.forEach(function (item) {
                        $terminalModel.append(new Option(item.name, item.id));
                    });
                }).fail(function (xhr) {
                    console.error('[terminalCreate] Models fetch failed', xhr);
                });
            }
        });

    };

    return {
        initModal: initModal
    };
};
