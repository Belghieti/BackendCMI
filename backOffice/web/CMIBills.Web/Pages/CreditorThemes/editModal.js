$(function () {
    var l = abp.localization.getResource("ThemeManagement");
    
    var editModal = new abp.ModalManager(abp.appPath + "CreditorThemes/EditModal");
    
    editModal.onOpen(function () {
        // Ajouter des événements pour la prévisualisation des couleurs
        setupColorPreview();
        
        // Désactiver le champ CreditorId (non modifiable)
        $('#CreditorTheme_CreditorId').prop('readonly', true).addClass('form-control-plaintext');
    });
    
    function setupColorPreview() {
        // Ajouter des prévisualiseurs de couleur
        $('input[type="color"]').each(function() {
            var input = $(this);
            var preview = $('<div class="color-preview" style="width: 20px; height: 20px; border: 1px solid #ccc; display: inline-block; margin-left: 10px; border-radius: 3px;"></div>');
            input.after(preview);
            
            function updatePreview() {
                preview.css('background-color', input.val());
            }
            
            input.on('input change', updatePreview);
            updatePreview();
        });
    }
    
    // Validation personnalisée
    $('form').on('submit', function(e) {
        var creditorName = $('#CreditorTheme_CreditorName').val();
        
        if (!creditorName) {
            abp.notify.error(l("CreditorNameRequired"));
            e.preventDefault();
            return false;
        }
        
        // Valider les couleurs
        var colorInputs = $('input[type="color"]');
        var hasInvalidColor = false;
        
        colorInputs.each(function() {
            var color = $(this).val();
            if (!isValidColor(color)) {
                hasInvalidColor = true;
                $(this).addClass('is-invalid');
            } else {
                $(this).removeClass('is-invalid');
            }
        });
        
        if (hasInvalidColor) {
            abp.notify.error(l("InvalidColorFormat"));
            e.preventDefault();
            return false;
        }
        
        // Valider les champs numériques
        var numberInputs = $('input[type="number"]');
        var hasInvalidNumber = false;
        
        numberInputs.each(function() {
            var input = $(this);
            var value = parseInt(input.val());
            var min = parseInt(input.attr('min')) || 0;
            var max = parseInt(input.attr('max')) || 100;
            
            if (isNaN(value) || value < min || value > max) {
                hasInvalidNumber = true;
                input.addClass('is-invalid');
            } else {
                input.removeClass('is-invalid');
            }
        });
        
        if (hasInvalidNumber) {
            abp.notify.error(l("InvalidNumberRange"));
            e.preventDefault();
            return false;
        }
        
        return true;
    });
    
    function isValidColor(color) {
        // Vérifier le format hexadécimal
        return /^#[0-9A-F]{6}$/i.test(color);
    }
    
    // Gestion des changements de couleur en temps réel
    $('input[type="color"]').on('input', function() {
        var input = $(this);
        var color = input.val();
        
        // Mettre à jour la prévisualisation
        var preview = input.siblings('.color-preview');
        if (preview.length) {
            preview.css('background-color', color);
        }
        
        // Valider la couleur
        if (isValidColor(color)) {
            input.removeClass('is-invalid');
        } else {
            input.addClass('is-invalid');
        }
    });
    
    // Gestion des changements de valeurs numériques
    $('input[type="number"]').on('input', function() {
        var input = $(this);
        var value = parseInt(input.val());
        var min = parseInt(input.attr('min')) || 0;
        var max = parseInt(input.attr('max')) || 100;
        
        if (isNaN(value) || value < min || value > max) {
            input.addClass('is-invalid');
        } else {
            input.removeClass('is-invalid');
        }
    });
    
    // Gestion des changements de texte
    $('input[type="text"], textarea').on('input', function() {
        var input = $(this);
        if (input.val().trim()) {
            input.removeClass('is-invalid');
        }
    });
    
    // Bouton pour réinitialiser aux valeurs par défaut
    if ($('#ResetToDefaultsButton').length === 0) {
        var resetButton = $('<button type="button" id="ResetToDefaultsButton" class="btn btn-outline-secondary btn-sm mt-2"><i class="fa fa-refresh"></i> ' + l("ResetToDefaults") + '</button>');
        $('#CreditorThemeEditModal .modal-footer').prepend(resetButton);
        
        resetButton.on('click', function() {
            abp.message.confirm(l("ResetToDefaultsConfirm"), function(result) {
                if (result) {
                    resetToDefaultValues();
                }
            });
        });
    }
    
    function resetToDefaultValues() {
        // Réinitialiser les couleurs par défaut
        var defaultColors = {
            '#CreditorTheme_BrandColors_PrimaryColor': '#1E40AF',
            '#CreditorTheme_BrandColors_SecondaryColor': '#3B82F6',
            '#CreditorTheme_BrandColors_AccentColor': '#EF4444',
            '#CreditorTheme_BrandColors_BackgroundColor': '#FFFFFF',
            '#CreditorTheme_BrandColors_SurfaceColor': '#F9FAFB',
            '#CreditorTheme_BrandColors_TextColor': '#1F2937',
            '#CreditorTheme_BrandColors_TextSecondaryColor': '#6B7280',
            '#CreditorTheme_BrandColors_BorderColor': '#E5E7EB',
            '#CreditorTheme_UiElements_FocusRingColor': '#3B82F6'
        };
        
        Object.keys(defaultColors).forEach(function(selector) {
            var input = $(selector);
            if (input.length) {
                input.val(defaultColors[selector]);
                input.trigger('input'); // Déclencher la mise à jour de la prévisualisation
            }
        });
        
        // Réinitialiser les valeurs numériques par défaut
        $('#CreditorTheme_Typography_FontSizeTitle').val('24');
        $('#CreditorTheme_Typography_FontSizeSubtitle').val('18');
        $('#CreditorTheme_Typography_FontSizeBody').val('14');
        $('#CreditorTheme_Typography_FontSizeCaption').val('12');
        $('#CreditorTheme_UiElements_ButtonRadius').val('8');
        $('#CreditorTheme_UiElements_CardRadius').val('12');
        $('#CreditorTheme_UiElements_BorderWidth').val('1');
        $('#CreditorTheme_UiElements_AnimationDuration').val('300');
        
        // Réinitialiser les sélecteurs
        $('#CreditorTheme_DisplayPreferences_LogoPosition').val('top_center');
        $('#CreditorTheme_DisplayPreferences_LogoSize').val('medium');
        $('#CreditorTheme_DisplayPreferences_ThemeMode').val('light');
        
        // Réinitialiser les cases à cocher
        $('#CreditorTheme_DisplayPreferences_ShowLogoOnScreen').prop('checked', true);
        $('#CreditorTheme_DisplayPreferences_ShowLogoOnTicket').prop('checked', true);
        $('#CreditorTheme_DisplayPreferences_ShowCreditorName').prop('checked', true);
        $('#CreditorTheme_DisplayPreferences_ShowAmountHighlight').prop('checked', true);
        $('#CreditorTheme_DisplayPreferences_EnableAnimations').prop('checked', true);
        $('#CreditorTheme_DisplayPreferences_CompactLayout').prop('checked', false);
        
        abp.notify.success(l("ResetToDefaultsSuccess"));
    }
});
