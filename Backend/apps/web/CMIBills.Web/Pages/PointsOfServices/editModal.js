(function () {
    var l = abp.localization.getResource('MerchantConfiguration');
    var publicApi = abp.ModalManager.get('PointsOfServiceEditModal');

    $(function () {
        // Initialize modal
        publicApi.onResult(function () {
            location.reload();
        });

        // Save & Continue (AJAX) to keep modal open and enable Tab 2
        $(document).off('click.pdvEdit', '#btnSaveContinueEdit').on('click.pdvEdit', '#btnSaveContinueEdit', function (e) {
            e.preventDefault(); // Prevent normal form submission
            
            var $form = $(publicApi.getModal()).find('form');
            var url = $form.attr('action');
            var data = $form.serialize();
            
            console.log('[pdvEdit] Save & Continue clicked');
            console.log('[pdvEdit] URL:', url);
            console.log('[pdvEdit] Data:', data);
            
            // Use jQuery AJAX directly with proper form submission
            $.ajax({
                url: url,
                type: 'POST',
                data: data,
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                },
                success: function (result) {
                    console.log('[pdvEdit] AJAX success response:', result);
                    // Check if the response indicates success
                    if (result && result.success !== false) {
                        abp.notify.success(l('Saved') || 'Mis à jour avec succès');
                    } else {
                        abp.notify.error(l('SaveError') || 'Erreur lors de la mise à jour');
                    }
                },
                error: function (xhr, status, error) {
                    console.error('[pdvEdit] save-continue error', xhr, status, error);
                    console.error('[pdvEdit] Response text:', xhr.responseText);
                    console.error('[pdvEdit] Status:', xhr.status);
                    abp.notify.error(l('SaveError') || 'Erreur lors de la mise à jour: ' + error);
                }
            });
        });

        // Update selected payment methods (Tab 2)
        $(document).off('click.updateMethods', '#btnUpdatePaymentMethods').on('click.updateMethods', '#btnUpdatePaymentMethods', function () {
            var actorId = $('#PointsOfService_ParentActorId').val();
            if (!actorId) { 
                abp.notify.warn('ActorId manquant'); 
                return; 
            }

            var selectedMethods = [];
            $('#payment-methods-edit input[name="SelectedPaymentMethods"]:checked').each(function () {
                selectedMethods.push($(this).val());
            });

            if (selectedMethods.length === 0) {
                abp.notify.warn('Veuillez sélectionner au moins une méthode de paiement');
                return;
            }

            console.log('[pdvEdit] Updating payment methods for actor:', actorId, 'methods:', selectedMethods);

            // Use the Payment service to create/update ActorPaymentMethods
            var promises = selectedMethods.map(function (methodId) {
                return window.cMIBills.payment.actorPaymentMethods.actorPaymentMethods.createAsync({
                    actorId: actorId,
                    paymentMethodId: methodId,
                    isEnabled: true
                });
            });

            Promise.all(promises)
                .then(function () {
                    abp.notify.success('Méthodes de paiement mises à jour avec succès');
                })
                .catch(function (error) {
                    console.error('[pdvEdit] Error updating payment methods:', error);
                    abp.notify.error('Erreur lors de la mise à jour des méthodes de paiement: ' + error.message);
                });
        });
    });
})();