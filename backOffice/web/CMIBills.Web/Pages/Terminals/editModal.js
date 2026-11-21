var abp = abp || {};

//<suite-custom-code-block-1>
//</suite-custom-code-block-1>

abp.modals.terminalEdit = function () {
    var initModal = function (publicApi, args) {
        var modalEl = publicApi.getModal && publicApi.getModal();
        var $form = $(modalEl).closest('form');
        if ($form.length === 0) { $form = $('form[data-ajaxForm="true"]').first(); }

        var currentStep = 1;
        function showStep(step) {
            currentStep = step;
            $(modalEl).find('.wizard-step').addClass('d-none');
            $(modalEl).find('.wizard-step[data-step="' + step + '"]').removeClass('d-none');
            if (step === 1) { $(modalEl).find('#wizardPrev').addClass('d-none'); } else { $(modalEl).find('#wizardPrev').removeClass('d-none'); }
            // 3 steps total
            if (step >= 3) { $(modalEl).find('#wizardNext').addClass('d-none'); $(modalEl).find('#wizardSubmit').removeClass('d-none'); }
            else { $(modalEl).find('#wizardNext').removeClass('d-none'); $(modalEl).find('#wizardSubmit').addClass('d-none'); }
            console.log('[terminalEdit] showStep', step);
        }

        $(modalEl).find('#wizardPrev').off('click.terminalEdit').on('click.terminalEdit', function () { if (currentStep > 1) showStep(currentStep - 1); });
        $(modalEl).find('#wizardNext').off('click.terminalEdit').on('click.terminalEdit', function () {
            console.log('[terminalEdit] Next button clicked, currentStep=', currentStep);
            if (currentStep < 3) {
                console.log('[terminalEdit] Moving to step', currentStep + 1);
                showStep(currentStep + 1);
            }
        });

        $(modalEl).find('#wizardSubmit').off('click.terminalEdit').on('click.terminalEdit', function () { console.log('[terminalEdit] Save clicked'); });
        $form.off('submit.terminalEdit').on('submit.terminalEdit', function () { console.log('[terminalEdit] form submit'); });

       

        $(modalEl).find('#TerminalBrandSelect').on('change', function () {
            var brandId = $(this).val();
            console.log("[terminalEdit] BrandId selected:", brandId);
            var $terminalModel = $(modalEl).find('#TerminalModelSelect');

            $terminalModel.empty();
            $terminalModel.append(new Option("Choisir...", ""));

            if (brandId) {
                console.log("[terminalEdit] Fetch Models by brand", brandId);
                abp.ajax({
                    url: '/Terminals/EditModal?handler=ModelsByBrand&brandId=' + brandId,
                    type: 'GET'
                }).done(function (data) {
                    console.log("[terminalEdit] Models fetched:", data);
                    data.forEach(function (item) {
                        $terminalModel.append(new Option(item.name, item.id));
                    });
                }).fail(function (xhr) {
                    console.error('[terminalEdit] Models fetch failed', xhr);
                });
            }
        });

        showStep(1);
    };
    
    //<suite-custom-code-block-2>
    //</suite-custom-code-block-2>

    return {
        initModal: initModal
    };
};

//<suite-custom-code-block-3>
//</suite-custom-code-block-3>