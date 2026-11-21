$(function () {
    var l = abp.localization.getResource("POSAuthentication");
    
    var importModal = new abp.ModalManager({
        viewUrl: abp.appPath + "Terminals/ImportModal",
        scriptUrl: abp.appPath + "Pages/Terminals/importModal.js",
        modalClass: "terminalImport"
    });

    console.log("[terminalImport] ModalManager initialized", { appPath: abp.appPath });

    // Alternative approach: Direct DOM event binding
    $(document).on('click', '#ImportButton', function(e) {
        e.preventDefault();
        
        // Prevent multiple clicks
        var $button = $(this);
        if ($button.prop('disabled')) {
            console.log("[terminalImport] Button already processing, ignoring click");
            return;
        }
        
        console.log("[terminalImport] Direct click handler triggered");
        
        var $modal = $('#TerminalImportModal');
        var $form = $modal.find('form');
        if ($form.length === 0) {
            // Try alternative selectors
            $form = $modal.find('form[data-ajaxForm="true"]');
            if ($form.length === 0) {
                $form = $modal.closest('form');
            }
        }
        var $fileInput = $modal.find('#ExcelFile');
        
        console.log("[terminalImport] Modal found:", $modal.length);
        console.log("[terminalImport] Form found:", $form.length);
        console.log("[terminalImport] File input found:", $fileInput.length);
        
        if ($fileInput.length === 0) {
            console.error("[terminalImport] File input not found!");
            return;
        }
        
        if (!$fileInput[0].files || $fileInput[0].files.length === 0) {
            console.log("[terminalImport] No file selected");
            abp.notify.warn("Veuillez sélectionner un fichier");
            return;
        }
        
        console.log("[terminalImport] File selected:", $fileInput[0].files[0].name);
        
        // Always use direct AJAX approach to avoid double submission
        console.log("[terminalImport] Using direct AJAX approach");
        
        // Disable button to prevent multiple clicks
        $button.prop('disabled', true);
        $button.text('Import en cours...');
        
        processImportDirectly($fileInput[0].files[0], $button);
    });

    // Form submission handler removed to prevent double submission
    // All import logic is now handled by the click handler above

    // Direct import processing function
    function processImportDirectly(file, $button) {
        console.log("[terminalImport] Processing file directly:", file.name);
        
        var formData = new FormData();
        formData.append('ExcelFile', file);
        
        var ajaxUrl = '/Terminals/ImportModal';
        console.log("[terminalImport] AJAX URL:", ajaxUrl);
        
        // Show progress
        var $progress = $('#ImportProgress');
        $progress.removeClass('d-none');
        $progress.find('.progress-bar').css('width', '0%');
        $progress.find('#ProgressText').text('Téléchargement du fichier...');
        
        $.ajax({
            url: ajaxUrl,
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            beforeSend: function() {
                console.log("[terminalImport] AJAX request starting...");
            },
            success: function(response) {
                console.log("[terminalImport] AJAX success response:", response);
                $progress.find('.progress-bar').css('width', '100%');
                $progress.find('#ProgressText').text('Terminé');
                
                setTimeout(function() {
                    if (response.success) {
                        abp.notify.success(response.message);
                        // Close modal
                        $('#TerminalImportModal').modal('hide');
                        // Refresh page
                        location.reload();
                    } else {
                        abp.notify.error(response.message);
                        // Re-enable button on error
                        if ($button) {
                            $button.prop('disabled', false);
                            $button.text('Importer');
                        }
                    }
                }, 500);
            },
            error: function(xhr, status, error) {
                console.log("[terminalImport] AJAX error:", { xhr: xhr, status: status, error: error });
                console.log("[terminalImport] Response text:", xhr.responseText);
                abp.notify.error("Erreur lors de l'import: " + error);
                
                // Re-enable button on error
                if ($button) {
                    $button.prop('disabled', false);
                    $button.text('Importer');
                }
            },
            complete: function() {
                console.log("[terminalImport] AJAX request completed");
            }
        });
    }

    abp.modals.terminalImport = function () {
        var initModal = function (publicApi, args) {
            console.log("[terminalImport] initModal", { args: args });
            
            var modalEl = publicApi.getModal && publicApi.getModal();
            console.log("[terminalImport] Modal element:", modalEl);
            
            if (!modalEl) {
                console.error("[terminalImport] Modal element not found!");
                return;
            }
            
            var $form = $(modalEl).closest('form');
            console.log("[terminalImport] Form element:", $form);
            
            // Reset form and UI state
            function resetForm() {
                $form[0].reset();
                $(modalEl).find('#ImportProgress').addClass('d-none');
                $(modalEl).find('#ImportResults').addClass('d-none');
                $(modalEl).find('#WarningMessage').addClass('d-none');
                $(modalEl).find('#ImportButton').prop('disabled', false);
            }

            // Show progress
            function showProgress(percent, text) {
                $(modalEl).find('#ImportProgress').removeClass('d-none');
                $(modalEl).find('.progress-bar').css('width', percent + '%').attr('aria-valuenow', percent);
                $(modalEl).find('#ProgressText').text(text);
            }

            // Show results
            function showResults(success, message, warnings) {
                $(modalEl).find('#ImportProgress').addClass('d-none');
                $(modalEl).find('#ImportResults').removeClass('d-none');
                
                if (success) {
                    $(modalEl).find('#SuccessMessage').text(message);
                    if (warnings && warnings.length > 0) {
                        $(modalEl).find('#WarningMessage').removeClass('d-none');
                        var warningList = $(modalEl).find('#WarningList');
                        warningList.empty();
                        warnings.forEach(function(warning) {
                            warningList.append('<li>' + warning + '</li>');
                        });
                    }
                } else {
                    $(modalEl).find('#ImportResults .alert-success').removeClass('alert-success').addClass('alert-danger');
                    $(modalEl).find('#SuccessMessage').text(message);
                }
            }

                    // Handle file selection
                    $(modalEl).find('#ExcelFile').on('change', function() {
                        var file = this.files[0];
                        if (file) {
                            var fileSize = file.size / 1024 / 1024; // MB
                            if (fileSize > 10) {
                                abp.notify.warn("La taille du fichier ne doit pas dépasser 10MB");
                                this.value = '';
                                return;
                            }
                            
                            var fileName = file.name.toLowerCase();
                            if (!fileName.endsWith('.xlsx') && !fileName.endsWith('.xls') && !fileName.endsWith('.csv')) {
                                abp.notify.warn("Format de fichier invalide. Seuls les fichiers .xlsx, .xls et .csv sont acceptés.");
                                this.value = '';
                                return;
                            }
                            
                            // Enable import for both Excel and CSV files
                            $(modalEl).find('#ImportButton').prop('disabled', false).text('Importer');
                        }
                    });

            // Handle import button click
            var $importButton = $(modalEl).find('#ImportButton');
            console.log("[terminalImport] Import button found:", $importButton.length, $importButton);
            
            $importButton.off('click.terminalImport').on('click.terminalImport', function (e) {
                e.preventDefault();
                console.log("[terminalImport] Import button clicked - event triggered");
                console.log("[terminalImport] Form element:", $form);
                console.log("[terminalImport] Form action:", $form.attr('action'));
                $form.trigger('submit');
            });

            // Handle form submission
            $form.off('submit.terminalImport').on('submit.terminalImport', function (e) {
                e.preventDefault();
                console.log("[terminalImport] Form submit event triggered");
                
                var fileInput = $(modalEl).find('#ExcelFile')[0];
                console.log("[terminalImport] File input found:", fileInput);
                console.log("[terminalImport] Files count:", fileInput ? fileInput.files.length : 'no input');
                
                if (!fileInput.files || fileInput.files.length === 0) {
                    console.log("[terminalImport] No file selected");
                    abp.notify.warn("Veuillez sélectionner un fichier");
                    return false;
                }

                var formData = new FormData();
                formData.append('ExcelFile', fileInput.files[0]);
                console.log("[terminalImport] FormData created with file:", fileInput.files[0].name);

                $(modalEl).find('#ImportButton').prop('disabled', true);
                showProgress(0, "Téléchargement du fichier...");

                // Simulate progress
                var progress = 0;
                var progressInterval = setInterval(function() {
                    progress += Math.random() * 30;
                    if (progress > 90) progress = 90;
                    showProgress(progress, "Traitement en cours...");
                }, 200);

                var ajaxUrl = $form.attr('action');
                console.log("[terminalImport] AJAX URL:", ajaxUrl);
                
                $.ajax({
                    url: ajaxUrl,
                    type: 'POST',
                    data: formData,
                    processData: false,
                    contentType: false,
                    beforeSend: function() {
                        console.log("[terminalImport] AJAX request starting...");
                    },
                    success: function(response) {
                        console.log("[terminalImport] AJAX success response:", response);
                        clearInterval(progressInterval);
                        showProgress(100, "Terminé");
                        
                        setTimeout(function() {
                            if (response.success) {
                                showResults(true, response.message, response.warnings);
                                abp.notify.success(response.message);
                                
                                // Close modal after delay
                                setTimeout(function() {
                                    importModal.close();
                                    // Trigger table refresh if parent page has dataTable
                                    if (window.dataTable) {
                                        window.dataTable.ajax.reloadEx();
                                    }
                                }, 2000);
                            } else {
                                showResults(false, response.message);
                                abp.notify.error(response.message);
                            }
                        }, 500);
                    },
                    error: function(xhr, status, error) {
                        console.log("[terminalImport] AJAX error:", { xhr: xhr, status: status, error: error });
                        console.log("[terminalImport] Response text:", xhr.responseText);
                        clearInterval(progressInterval);
                        var message = "Échec de l'import";
                        try {
                            var response = JSON.parse(xhr.responseText);
                            if (response.error && response.error.message) {
                                message = response.error.message;
                            }
                        } catch (e) {
                            console.log("[terminalImport] Could not parse error response:", e);
                        }
                        showResults(false, message);
                        abp.notify.error(message);
                    },
                    complete: function() {
                        console.log("[terminalImport] AJAX request completed");
                        $(modalEl).find('#ImportButton').prop('disabled', false);
                    }
                });

                return false;
            });

            // Reset form when modal opens
            resetForm();
        };

        return {
            initModal: initModal
        };
    };
});
