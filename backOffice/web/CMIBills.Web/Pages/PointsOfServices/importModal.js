$(function () {
    console.log("[posImport] modal script loaded");

    // Direct click handler (like terminals)
    $(document).on('click', '#ImportButton', function (e) {
        e.preventDefault();
        var $button = $(this);
        if ($button.prop('disabled')) return;

        var $modal = $('#PointsOfServiceImportModal');
        var $fileInput = $modal.find('#ExcelFile');
        if ($fileInput.length === 0 || !$fileInput[0].files || $fileInput[0].files.length === 0) {
            abp.notify.warn('Veuillez sélectionner un fichier');
            return;
        }

        var file = $fileInput[0].files[0];
        var formData = new FormData();
        formData.append('ExcelFile', file);

        $('#ImportProgress').removeClass('d-none');
        $('#ImportProgress .progress-bar').css('width', '0%');
        $('#ProgressText').text('Téléchargement du fichier...');

        $button.prop('disabled', true).text('Import en cours...');

        $.ajax({
            url: '/PointsOfServices/ImportModal',
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (response) {
                $('#ImportProgress .progress-bar').css('width', '100%');
                $('#ProgressText').text('Terminé');

                setTimeout(function () {
                    if (response && response.success) {
                        abp.notify.success(response.message || 'Import réussi');
                        $('#PointsOfServiceImportModal').modal('hide');
                        // Trigger event to refresh the list
                        abp.event.trigger('pointsOfService.imported');
                    } else {
                        abp.notify.error((response && response.message) || "Échec de l'import");
                    }
                }, 300);
            },
            error: function (xhr, status, error) {
                abp.notify.error("Erreur lors de l'import: " + error);
            },
            complete: function () {
                $button.prop('disabled', false).text('Importer');
            }
        });
    });
});


