$(function () {
    var l = abp.localization.getResource("ThemeManagement");
    
    var createModal = new abp.ModalManager(abp.appPath + "CreditorThemes/CreateModal");
    
    createModal.onOpen(function () {
        // Initialiser les valeurs par défaut des couleurs
        initializeDefaultColors();
        
        // Ajouter des événements pour la prévisualisation des couleurs
        setupColorPreview();
    });
    
    function initializeDefaultColors() {
        // Couleurs par défaut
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
        
        // Appliquer les valeurs par défaut si les champs sont vides
        Object.keys(defaultColors).forEach(function(selector) {
            var input = $(selector);
            if (input.length && !input.val()) {
                input.val(defaultColors[selector]);
            }
        });
        
        // Valeurs par défaut pour les autres champs
        if (!$('#CreditorTheme_BrandColors_PrimaryColor').val()) {
            $('#CreditorTheme_BrandColors_PrimaryColor').val('#1E40AF');
        }
        if (!$('#CreditorTheme_BrandColors_SecondaryColor').val()) {
            $('#CreditorTheme_BrandColors_SecondaryColor').val('#3B82F6');
        }
    }
    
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
        var creditorId = $('#CreditorTheme_CreditorId').val();
        var creditorName = $('#CreditorTheme_CreditorName').val();
        
        if (!creditorId || !creditorName) {
            abp.notify.error(l("CreditorIdAndNameRequired"));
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
        
        return true;
    });
    
    function isValidColor(color) {
        // Vérifier le format hexadécimal
        return /^#[0-9A-F]{6}$/i.test(color);
    }
    
    // Gestion des valeurs par défaut pour les champs numériques
    $('input[type="number"]').each(function() {
        var input = $(this);
        var min = parseInt(input.attr('min')) || 0;
        var max = parseInt(input.attr('max')) || 100;
        var defaultValue = Math.floor((min + max) / 2);
        
        if (!input.val()) {
            input.val(defaultValue);
        }
    });
    
    // Gestion des valeurs par défaut pour les sélecteurs
    $('select').each(function() {
        var select = $(this);
        if (!select.val() && select.find('option').length > 0) {
            select.val(select.find('option:first').val());
        }
    });
    
    // Gestion des cases à cocher
    $('input[type="checkbox"]').each(function() {
        var checkbox = $(this);
        if (checkbox.attr('checked') === undefined) {
            checkbox.prop('checked', true); // Par défaut activé
        }
    });
});
