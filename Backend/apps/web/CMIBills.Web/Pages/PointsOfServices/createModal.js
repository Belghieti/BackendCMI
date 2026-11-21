var abp = abp || {};

abp.modals.pointsOfServiceCreate = function () {
    var initModal = function (publicApi, args) {
        var l = abp.localization.getResource("MerchantConfiguration");
        // NOTE: Use abp.ajax instead of abp.services.app to avoid 'abp.app' undefined
        
        // Actor -> PdvType dynamique (utilise l'id généré par asp-for : PointsOfService_ActorId)
        $(document).on('change', '#PointsOfService_ActorId', function () {
            var actorId = $(this).val();
            var $pdv = $('#PointsOfService_PdvTypeId');

            $pdv.prop('disabled', true).empty().append('<option value="">...</option>');
            if (!actorId) {
                $pdv.prop('disabled', false);
                return;
            }

            abp.ui.setBusy($pdv.get(0));
            abp.ajax({
                url: '/PointsOfServices/CreateModal?handler=PdvTypesByActor&actorId=' + actorId,
                type: 'GET'
            }).done(function (res) {
                $pdv.empty().append('<option value="">--</option>');
                (res || []).forEach(function (it) {
                    $pdv.append('<option value="' + it.id + '">' + (it.name || it.displayName || it.title) + '</option>');
                });
            }).always(function () {
                abp.ui.clearBusy();
                $pdv.prop('disabled', false);
            });
        });

        // Prevent opening Tab 2 before save
        $(document).on('click', '#methods-tab', function (e) {
            if ($(this).hasClass('disabled')) {
                e.preventDefault();
                abp.notify.info(l('PleaseSaveFirst') || "Veuillez d'abord enregistrer le point de service");
                return false;
            }
        });

        // Save & Continue (AJAX) to keep modal open and enable Tab 2
        $(document).off('click.pdvCreate', '#btnSaveContinue').on('click.pdvCreate', '#btnSaveContinue', function (e) {
            e.preventDefault(); // Prevent normal form submission
            
            var $form = $(publicApi.getModal()).find('form');
            var url = $form.attr('action');
            var data = $form.serialize();
            
            console.log('[pdvCreate] Save & Continue clicked');
            console.log('[pdvCreate] URL:', url);
            console.log('[pdvCreate] Data:', data);
            
            // Use jQuery AJAX directly with proper form submission
            $.ajax({
                url: url,
                type: 'POST',
                data: data,
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                },
                success: function (result) {
                    console.log('[pdvCreate] AJAX success response:', result);
                    // Check if the response indicates success
                    if (result && result.success !== false) {
                        $('#methods-tab').removeClass('disabled').attr('aria-disabled', 'false');
                        $('#methodsInfo').hide();
                        abp.notify.success(l('Saved') || 'Enregistré avec succès');
                    } else {
                        abp.notify.error(l('SaveError') || 'Erreur lors de l\'enregistrement');
                    }
                },
                error: function (xhr, status, error) {
                    console.error('[pdvCreate] save-continue error', xhr, status, error);
                    console.error('[pdvCreate] Response text:', xhr.responseText);
                    console.error('[pdvCreate] Status:', xhr.status);
                    console.error('[pdvCreate] Response headers:', xhr.getAllResponseHeaders());
                    abp.notify.error(l('SaveError') || 'Erreur lors de l\'enregistrement: ' + error);
                }
            });
        });

        // Assign selected payment methods (Tab 2)
        $(document).off('click.assignMethods', '#btnAssignMethods').on('click.assignMethods', '#btnAssignMethods', function () {
            var actorId = $('#PointsOfService_ParentActorId').val();
            if (!actorId) { abp.notify.warn('ActorId manquant'); return; }
            var ids = $('#methodsTabPane input[type="checkbox"]:checked').map(function(){return $(this).val();}).get();
            if (!ids.length) { abp.notify.info('Aucune méthode sélectionnée'); return; }
            var svc = window.cMIBills.payment.actorPaymentMethods.actorPaymentMethods;
            abp.ui.setBusy();
            var chain = Promise.resolve();
            ids.forEach(function(pm){
                chain = chain.then(function(){
                    return svc.create({ actorId: actorId, paymentMethodId: pm, isEnabled: true, feesOverride: 0 });
                });
            });
            chain.then(function(){
                abp.notify.success('Méthodes affectées');
            }).finally(function(){ abp.ui.clearBusy(); });
        });

    };

    return {
        initModal: initModal
    };
};
